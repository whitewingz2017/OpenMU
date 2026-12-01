// <copyright file="ShowCharacterListPlugInTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.Character;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameServer.RemoteView;
using MUnique.OpenMU.GameServer.RemoteView.Character;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Network.Packets;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;
using BasicAccount = MUnique.OpenMU.Persistence.BasicModel.Account;
using BasicCharacter = MUnique.OpenMU.Persistence.BasicModel.Character;
using BasicCharacterClass = MUnique.OpenMU.Persistence.BasicModel.CharacterClass;
using BasicGameConfiguration = MUnique.OpenMU.Persistence.BasicModel.GameConfiguration;
using BasicGameMapDefinition = MUnique.OpenMU.Persistence.BasicModel.GameMapDefinition;
using BasicStatAttribute = MUnique.OpenMU.Persistence.BasicModel.StatAttribute;

/// <summary>
/// Tests the character lists of <see cref="ShowCharacterListPlugIn"/> and
/// <see cref="ShowCharacterListExtendedPlugIn"/>.
/// </summary>
[TestFixture]
public class ShowCharacterListPlugInTests
{
    /// <summary>
    /// The characters in the order the account holds them, which is not their slot order, as an account
    /// loaded from the database can have them.
    /// </summary>
    private static readonly (string Name, byte Slot, GuildPosition Position, GuildMemberRole ExpectedRole)[] StoredCharacters =
    [
        ("SlotThree", 3, GuildPosition.Undefined, GuildMemberRole.Undefined),
        ("SlotOne", 1, GuildPosition.BattleMaster, GuildMemberRole.BattleMaster),
        ("SlotFour", 4, GuildPosition.Undefined, GuildMemberRole.Undefined),
        ("SlotTwo", 2, GuildPosition.NormalMember, GuildMemberRole.NormalMember),
        ("SlotZero", 0, GuildPosition.GuildMaster, GuildMemberRole.GuildMaster),
    ];

    /// <summary>
    /// Each character in the character list has its own guild position.
    /// </summary>
    [Test]
    public async ValueTask CharacterListHasEachCharactersGuildPositionAsync()
    {
        var (player, output) = CreatePlayerWithCharacters(new ClientVersion(6, 3, ClientLanguage.Invariant));

        await new ShowCharacterListPlugIn(player).ShowCharacterListAsync().ConfigureAwait(false);

        var packet = new CharacterList(output.ToArray());
        Assert.That(packet.CharacterCount, Is.EqualTo(StoredCharacters.Length));
        for (var i = 0; i < StoredCharacters.Length; i++)
        {
            var character = packet[i];
            var expected = StoredCharacters.Single(c => c.Name == character.Name);
            Assert.That(character.SlotIndex, Is.EqualTo(i), "the list is in slot order");
            Assert.That(character.GuildPosition, Is.EqualTo(expected.ExpectedRole), character.Name);
        }
    }

    /// <summary>
    /// Each character in the extended character list has its own guild position.
    /// </summary>
    [Test]
    public async ValueTask ExtendedCharacterListHasEachCharactersGuildPositionAsync()
    {
        var (player, output) = CreatePlayerWithCharacters(new ClientVersion(106, 3, ClientLanguage.Invariant));

        await new ShowCharacterListExtendedPlugIn(player).ShowCharacterListAsync().ConfigureAwait(false);

        var packet = new CharacterListExtended(output.ToArray());
        Assert.That(packet.CharacterCount, Is.EqualTo(StoredCharacters.Length));
        for (var i = 0; i < StoredCharacters.Length; i++)
        {
            var character = packet[i];
            var expected = StoredCharacters.Single(c => c.Name == character.Name);
            Assert.That(character.SlotIndex, Is.EqualTo(i), "the list is in slot order");
            Assert.That(character.GuildPosition, Is.EqualTo(expected.ExpectedRole), character.Name);
        }
    }

    /// <summary>
    /// The Summoner button and game creation request both use the configured normal level.
    /// </summary>
    /// <param name="normalLevel">The account's highest normal level, or zero for an empty account.</param>
    /// <param name="hasSavedUnlock">Whether the account already has a Summoner unlock.</param>
    /// <param name="canCreate">Whether Summoner creation is allowed.</param>
    [TestCase(0, false, false)]
    [TestCase(399, true, false)]
    [TestCase(400, false, true)]
    public async ValueTask SummonerFlagAndCreationFollowConfiguredLevelAsync(int normalLevel, bool hasSavedUnlock, bool canCreate)
    {
        var (player, output) = CreatePlayerWithCharacters(new ClientVersion(106, 3, ClientLanguage.Invariant));
        using var packetOutput = output;
        var account = player.Account!;
        var existingCharacter = account.Characters.First();
        account.Characters.Clear();
        if (normalLevel > 0)
        {
            existingCharacter.Attributes.Add(new BasicStatAttribute(Stats.Level, normalLevel));
            existingCharacter.Attributes.Add(new BasicStatAttribute(Stats.MasterLevel, 400));
            account.Characters.Add(existingCharacter);
        }

        var summoner = ConfigureSummoner(player);
        if (hasSavedUnlock)
        {
            account.UnlockedCharacterClasses.Add(summoner);
        }

        await new ShowCharacterListExtendedPlugIn(player).ShowCharacterListAsync().ConfigureAwait(false);

        var bytes = output.ToArray();
        var expectedFlags = canCreate ? CharacterCreationUnlockFlags.Summoner : CharacterCreationUnlockFlags.None;
        Assert.That(new CharacterListExtended(bytes).UnlockFlags, Is.EqualTo(expectedFlags));
        var listSize = CharacterListExtended.GetRequiredSize(account.Characters.Count);
        Assert.That(new CharacterClassCreationUnlock(bytes.AsMemory(listSize)).UnlockFlags, Is.EqualTo(expectedFlags));

        await player.PlayerState.TryAdvanceToAsync(PlayerState.LoginScreen).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.Authenticated).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.CharacterSelection).ConfigureAwait(false);
        await new CreateCharacterAction().CreateCharacterAsync(player, "TestSummon", summoner.Number).ConfigureAwait(false);

        Assert.That(account.Characters.Any(c => c.Name == "TestSummon"), Is.EqualTo(canCreate));
    }

    /// <summary>
    /// Removing the last qualifying character clears the Summoner button in the same session.
    /// </summary>
    [Test]
    public async ValueTask DeletingLastQualifiedCharacterRefreshesSummonerFlagAsync()
    {
        var (player, output) = CreatePlayerWithCharacters(new ClientVersion(106, 3, ClientLanguage.Invariant));
        using var packetOutput = output;
        var account = player.Account!;
        var existingCharacter = account.Characters.First();
        existingCharacter.Attributes.Add(new BasicStatAttribute(Stats.Level, 400));
        account.SecurityCode = "1234567";
        account.UnlockedCharacterClasses.Add(ConfigureSummoner(player));
        Assert.That(ShowCharacterListPlugIn.CreateUnlockFlags(player, account), Is.EqualTo(CharacterCreationUnlockFlags.Summoner));

        await player.PlayerState.TryAdvanceToAsync(PlayerState.LoginScreen).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.Authenticated).ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.CharacterSelection).ConfigureAwait(false);
        await new DeleteCharacterAction().DeleteCharacterAsync(player, existingCharacter.Name, account.SecurityCode).ConfigureAwait(false);

        Assert.That(account.Characters, Does.Not.Contain(existingCharacter));
        var bytes = output.ToArray();
        Assert.That(new CharacterClassCreationUnlock(bytes.AsMemory(CharacterDeleteResponse.Length)).UnlockFlags, Is.EqualTo(CharacterCreationUnlockFlags.None));
    }

    private static BasicCharacterClass ConfigureSummoner(RemotePlayer player)
    {
        var summoner = new BasicCharacterClass
        {
            Number = (byte)CharacterClassNumber.Summoner,
            CreationAllowedFlag = (byte)CharacterCreationUnlockFlags.Summoner,
            CanGetCreated = true,
            HomeMap = new BasicGameMapDefinition(),
            LevelRequirementByCreation = 400,
        };
        player.GameContext.Configuration.CharacterClasses.Add(summoner);
        return summoner;
    }

    private static (RemotePlayer Player, System.IO.MemoryStream Output) CreatePlayerWithCharacters(ClientVersion clientVersion)
    {
        var account = new BasicAccount { LoginName = "test" };
        var positions = new Dictionary<Guid, GuildPosition>();
        foreach (var (name, slot, position, _) in StoredCharacters)
        {
            var character = new BasicCharacter
            {
                Id = Guid.NewGuid(),
                Name = name,
                CharacterSlot = slot,
                CharacterClass = new BasicCharacterClass(),
            };
            account.Characters.Add(character);
            positions[character.Id] = position;
        }

        var guildServer = new Mock<IGuildServer>();
        guildServer.Setup(g => g.GetGuildPositionAsync(It.IsAny<Guid>()))
            .Returns<Guid>(id => ValueTask.FromResult(positions[id]));

        var manager = new PlugInManager(null, new NullLoggerFactory(), null, null);
        manager.DiscoverAndRegisterPlugInsOf<IViewPlugIn>();
        var gameContext = new Mock<IGameServerContext>();
        gameContext.Setup(c => c.PersistenceContextProvider).Returns(new InMemoryPersistenceContextProvider());
        gameContext.Setup(c => c.Configuration).Returns(new BasicGameConfiguration { MaximumCharactersPerAccount = 5 });
        gameContext.Setup(c => c.PlugInManager).Returns(manager);
        gameContext.Setup(c => c.FeaturePlugIns).Returns(new FeaturePlugInContainer(manager));
        gameContext.Setup(c => c.LoggerFactory).Returns(new NullLoggerFactory());
        gameContext.Setup(c => c.GuildServer).Returns(guildServer.Object);

        var (player, output) = CastleSiegeRemoteViewTestHelper.CreatePlayer(gameContext.Object);
        player.ClientVersion = clientVersion;
        player.Account = account;
        return (player, output);
    }
}
