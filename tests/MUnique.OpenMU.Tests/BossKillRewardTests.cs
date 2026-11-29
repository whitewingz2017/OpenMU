// <copyright file="BossKillRewardTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.BossKillRewards;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Interfaces;
using MonsterDefinition = MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition;

/// <summary>Tests the private reward message sent after a boss kill.</summary>
[TestFixture]
public class BossKillRewardTests
{
    /// <summary>Only amounts actually credited appear in the system chat, including kills by a summon.</summary>
    /// <param name="useSummon">Whether a summoned monster lands the killing blow.</param>
    /// <param name="initialBalance">The killer's initial WCoinC balance.</param>
    /// <param name="saveFails">Whether the reward could not be saved.</param>
    /// <param name="expectedCredit">The amount credited and shown to the killer.</param>
    [TestCase(false, 0, false, 5)]
    [TestCase(true, 0, false, 5)]
    [TestCase(false, int.MaxValue - 2, false, 2)]
    [TestCase(false, int.MaxValue, false, 0)]
    [TestCase(false, 0, true, 0)]
    public async Task ShowsOnlySavedCurrencyAsync(bool useSummon, int initialBalance, bool saveFails, int expectedCredit)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var account = player.PersistenceContext.CreateNew<Account>();
        player.Account = account;
        account.WCoinC = initialBalance;
        if (saveFails)
        {
            CashShopActionsTest.SaveFailingContext.Install(player, () => true);
        }

        var game = player.GameContext;
        const short kundun = 275;
        game.PlugInManager.RegisterPlugInAtPlugInPoint<IAttackableGotKilledPlugIn>(new BossKillRewardPlugIn
        {
            Configuration = new() { AnnounceKills = false, Rewards = [new() { MonsterNumber = kundun, WCoinC = 5 }] },
        });
        var map = (await game.GetMapAsync(0).ConfigureAwait(false))!;
        var definition = new MonsterDefinition { Id = Guid.NewGuid(), Number = kundun, Designation = "Kundun", ObjectKind = NpcObjectKind.Monster };
        var spawn = new MonsterSpawnArea
        {
            GameMap = map.Definition,
            MonsterDefinition = definition,
            MaximumHealthOverride = 100,
            SpawnTrigger = SpawnTrigger.OnceAtEventStart,
            X1 = 100,
            Y1 = 100,
            X2 = 100,
            Y2 = 100,
        };
        using var boss = new Monster(spawn, definition, map, NullDropGenerator.Instance, Mock.Of<INpcIntelligence>(), game.PlugInManager, game.PathFinderPool);
        using var summon = useSummon
            ? new Monster(spawn, definition, map, NullDropGenerator.Instance, new SummonedMonsterIntelligence(player), game.PlugInManager, game.PathFinderPool)
            : null;
        boss.Initialize();
        await boss.ReflectDamageAsync((IAttacker?)summon ?? player, 100).ConfigureAwait(false);

        Assert.That(account.WCoinC, Is.EqualTo(initialBalance + expectedCredit));
        var view = Mock.Get(player.ViewPlugIns.GetPlugIn<IShowMessagePlugIn>()!);
        if (expectedCredit > 0)
        {
            view.Verify(v => v.ShowMessageAsync($"Obtained {expectedCredit} WCoinC for defeating Kundun.", MessageType.BlueNormal), Times.Once);
        }

        view.VerifyNoOtherCalls();
    }
}
