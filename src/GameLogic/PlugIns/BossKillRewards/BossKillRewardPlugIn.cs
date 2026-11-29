// <copyright file="BossKillRewardPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.BossKillRewards;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.CashShop;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives the killer of a configured boss WCoinC, WCoinP and Goblin Points, and tells all players who killed it.
/// </summary>
/// <remarks>
/// Only the player who killed the boss gets the points, not the party. The points are saved before the
/// player is told about them, so a failed save gives nothing.
/// </remarks>
[PlugIn]
[Display(Name = nameof(BossKillRewardResources.Name), Description = nameof(BossKillRewardResources.Description), ResourceType = typeof(BossKillRewardResources))]
[Guid("30d1940d-36af-49b6-ae9c-b07574b771fb")]
public sealed class BossKillRewardPlugIn : IAttackableGotKilledPlugIn, ISupportCustomConfiguration<BossKillRewardConfiguration>, ISupportDefaultCustomConfiguration, IDisabledByDefault
{
    /// <summary>The key of the announcement in the player messages.</summary>
    internal const string AnnouncementKey = "BossKillReward_Announcement";

    /// <inheritdoc />
    public BossKillRewardConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new BossKillRewardConfiguration();

    /// <inheritdoc />
    public async ValueTask AttackableGotKilledAsync(IAttackable killed, IAttacker? killer)
    {
        if (killed is not AttackableNpcBase monster
            || killed.IsSummonedMonster
            || this.Configuration is not { } configuration
            || killer.GetControllingPlayer() is not { } player
            || configuration.Rewards.FirstOrDefault(r => r.Enabled && r.MonsterNumber == monster.Definition.Number) is not { } reward)
        {
            return;
        }

        if (configuration.AnnounceKills)
        {
            await player.GameContext.ShowGlobalLocalizedMessageAsync(MessageType.GoldenCenter, AnnouncementKey, player.Name, monster.Definition.Designation.ValueInNeutralLanguage).ConfigureAwait(false);
        }

        if (reward is { WCoinC: <= 0, WCoinP: <= 0, GoblinPoints: <= 0 })
        {
            return;
        }

        var (wCoinC, wCoinP, goblinPoints) = await player.RunPersistenceExclusiveAsync(() => GrantAsync(player, reward)).ConfigureAwait(false);
        var bossName = monster.Definition.Designation.GetTranslation(player.Culture);
        if (wCoinC > 0)
        {
            await player.ShowLocalizedBlueMessageAsync("BossKillReward_WCoinCReceived", wCoinC, bossName).ConfigureAwait(false);
        }

        if (wCoinP > 0)
        {
            await player.ShowLocalizedBlueMessageAsync("BossKillReward_WCoinPReceived", wCoinP, bossName).ConfigureAwait(false);
        }

        if (goblinPoints > 0)
        {
            await player.ShowLocalizedBlueMessageAsync("BossKillReward_GoblinPointsReceived", goblinPoints, bossName).ConfigureAwait(false);
        }
    }

    private static async ValueTask<(int WCoinC, int WCoinP, int GoblinPoints)> GrantAsync(Player player, BossKillReward reward)
    {
        if (player.Account is not { } account)
        {
            return default;
        }

        await player.ApplyPendingCashShopCoinGrantsAsync().ConfigureAwait(false);
        var (oldWCoinC, oldWCoinP, oldGoblinPoints) = (account.WCoinC, account.WCoinP, account.GoblinPoints);
        var committed = false;
        try
        {
            account.WCoinC = Add(oldWCoinC, reward.WCoinC);
            account.WCoinP = Add(oldWCoinP, reward.WCoinP);
            account.GoblinPoints = Add(oldGoblinPoints, reward.GoblinPoints);
            var granted = (account.WCoinC - oldWCoinC, account.WCoinP - oldWCoinP, account.GoblinPoints - oldGoblinPoints);
            if (granted == default)
            {
                return default;
            }

            committed = await player.SaveProgressAsync().ConfigureAwait(false);
            return committed ? granted : default;
        }
        catch (Exception exception)
        {
            player.Logger.LogError(exception, "Granting the boss kill reward failed for {Player}.", player);
            return default;
        }
        finally
        {
            if (!committed)
            {
                (account.WCoinC, account.WCoinP, account.GoblinPoints) = (oldWCoinC, oldWCoinP, oldGoblinPoints);
            }
        }
    }

    private static int Add(int balance, int amount) => (int)Math.Min(int.MaxValue, (long)balance + Math.Max(0, amount));
}
