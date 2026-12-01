// <copyright file="RageFighterCreationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.UnlockCharacterClass;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the level check shared by character creation and the character list.
/// </summary>
[TestFixture]
public class RageFighterCreationTest
{
    /// <summary>
    /// An account unlock cannot substitute for a character reaching the required normal level.
    /// </summary>
    /// <param name="level">The level of the test character, or zero for an empty account.</param>
    /// <param name="configuredLevel">An override for the minimum level, if any.</param>
    /// <param name="canCreate">Whether the account may create a Rage Fighter.</param>
    [TestCase(0, null, false)]
    [TestCase(399, null, false)]
    [TestCase(400, null, true)]
    [TestCase(399, 399, true)]
    public void RequiresAnExistingCharacterAtTheConfiguredLevel(int level, int? configuredLevel, bool canCreate)
    {
        using var context = new InMemoryPersistenceContextProvider().CreateNewContext();
        var account = context.CreateNew<Account>();
        if (level > 0)
        {
            var character = context.CreateNew<Character>();
            character.Attributes.Add(context.CreateNew<StatAttribute>(Stats.Level, (float)level));
            character.Attributes.Add(context.CreateNew<StatAttribute>(Stats.MasterLevel, 400f));
            account.Characters.Add(character);
        }

        if (!canCreate && level > 0)
        {
            var rageFighter = context.CreateNew<CharacterClass>();
            rageFighter.Number = UnlockRageFighterAtLevel150.RageFighterNumber;
            account.UnlockedCharacterClasses.Add(rageFighter);
        }

        var gameContext = new Mock<IGameContext>();
        var manager = new PlugInManager(null, NullLoggerFactory.Instance, null, null);
        var plugIn = new UnlockRageFighterAtLevel150();
        if (configuredLevel is { } minimumLevel)
        {
            plugIn.Configuration = new RageFighterUnlockConfiguration { MinimumLevel = minimumLevel };
        }

        manager.RegisterPlugInAtPlugInPoint<ICharacterLevelUpPlugIn>(plugIn);
        gameContext.SetupGet(c => c.PlugInManager).Returns(manager);

        Assert.That(UnlockRageFighterAtLevel150.CanCreateRageFighter(gameContext.Object, account), Is.EqualTo(canCreate));
    }
}
