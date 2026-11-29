// <copyright file="DuelBettingActions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DuelBetting;

using System.Text.Json;
using MUnique.OpenMU.GameLogic.PlayerActions.Duel;
using MUnique.OpenMU.GameLogic.Views.Duel;
using MUnique.OpenMU.Persistence;

/// <summary>Handles challenge opt-in, the public board, stakes, and account payout claims.</summary>
public sealed class DuelBettingActions
{
    private static readonly DuelActions Duels = new();

    /// <summary>Executes the player's requested operation and sends a refreshed board.</summary>
    /// <param name="player">The player who sent the request.</param>
    /// <param name="requestId">The request identifier echoed in the answer.</param>
    /// <param name="operation">The requested operation.</param>
    /// <param name="data">The UTF-8 JSON for challenge and place operations.</param>
    /// <returns>The asynchronous completion.</returns>
    public async ValueTask ExecuteAsync(Player player, uint requestId, byte operation, ReadOnlyMemory<byte> data)
    {
        if (player.Account is not { } account || player.SelectedCharacter is null || player.IsTemplatePlayer
            || player.PlayerState.CurrentState != PlayerState.EnteredWorld)
        {
            return;
        }

        var accountId = account.GetId();
        var settings = DuelBettingFeaturePlugIn.GetSettings(player.GameContext);
        var enabled = settings is not null;
        var status = await RunAsync(player, accountId, (DuelBetOperation)operation, data, settings).ConfigureAwait(false);
        if ((DuelBetOperation)operation is DuelBetOperation.Challenge or DuelBetOperation.RespondToWager && status.Length > 0)
        {
            await player.ShowBlueMessageAsync(status).ConfigureAwait(false);
        }

        var matches = await player.GameContext.DuelRoomManager.GetBoardMatchesAsync(player).ConfigureAwait(false);
        var firstTo = player.GameContext.Configuration.DuelConfiguration?.MaximumScore ?? 0;
        var setupStatus = enabled ? string.Empty : player.GetLocalizedMessage(
            player.GameContext.FeaturePlugIns.GetPlugIn<DuelBettingFeaturePlugIn>() is null
                ? "DuelBetting_DisabledInAdmin" : "DuelBetting_ConfigInvalid");
        await player.InvokeViewPlugInAsync<IDuelBettingView>(view => view.ShowAsync(
            requestId,
            enabled,
            status,
            matches,
            settings?.BettingSeconds ?? 0,
            DuelRoom.CombatCountdownSeconds,
            firstTo,
            settings?.WCoinLimit.Minimum ?? 0,
            settings?.WCoinLimit.Maximum ?? 0,
            setupStatus,
            settings?.Limits)).ConfigureAwait(false);
    }

    private static async ValueTask<string> RunAsync(Player player, Guid accountId, DuelBetOperation operation, ReadOnlyMemory<byte> data, DuelBettingSettings? settings)
    {
        try
        {
            switch (operation)
            {
                case DuelBetOperation.Load:
                    return string.Empty;
                case DuelBetOperation.Claim:
                    return await ClaimAsync(player).ConfigureAwait(false);
                case DuelBetOperation.Spectate:
                    return await SpectateAsync(player, JsonSerializer.Deserialize<DuelBetRequest>(data.Span)).ConfigureAwait(false);
                case DuelBetOperation.Place:
                    return await PlaceAsync(player, accountId, JsonSerializer.Deserialize<DuelBetRequest>(data.Span)).ConfigureAwait(false);
                case DuelBetOperation.Challenge:
                    return await ChallengeAsync(player, JsonSerializer.Deserialize<DuelBetRequest>(data.Span), settings).ConfigureAwait(false);
                case DuelBetOperation.RespondToWager:
                    return await RespondToWagerAsync(player, JsonSerializer.Deserialize<DuelBetRequest>(data.Span)).ConfigureAwait(false);
                default:
                    return player.GetLocalizedMessage("DuelBetting_Invalid");
            }
        }
        catch (JsonException)
        {
            return player.GetLocalizedMessage("DuelBetting_Invalid");
        }
        catch (Exception ex)
        {
            player.Logger.LogWarning(ex, "Duel betting operation {Operation} failed for {Player}", operation, player.Name);
            return player.GetLocalizedMessage("DuelBetting_TryAgain");
        }
    }

    private static async ValueTask<string> ChallengeAsync(Player player, DuelBetRequest? request, DuelBettingSettings? settings)
    {
        if (request?.TargetName is not { Length: > 0 } name
            || await player.GetObservingPlayerWithIdAsync(request.TargetId).ConfigureAwait(false) is not { } target
            || !string.Equals(name, target.Name, StringComparison.Ordinal))
        {
            return player.GetLocalizedMessage("DuelBetting_Invalid");
        }

        var publicDuel = request.Public ?? true;
        var terms = new DuelChallengeTerms(request.FirstTo, request.Seconds, request.Amount, request.Currency ?? DuelBetCurrency.WCoinC);
        if (!terms.HasValidRules || (!publicDuel && terms.Amount != 0))
        {
            return player.GetLocalizedMessage("DuelBetting_Invalid");
        }

        if (publicDuel && settings is null)
        {
            return player.GetLocalizedMessage("DuelBetting_Disabled");
        }

        if (terms.Amount != 0 && settings?.AllowsWager(terms.Currency, terms.Amount) != true)
        {
            return player.GetLocalizedMessage("DuelBetting_InvalidAmount");
        }

        if (terms.Amount > 0 && !DuelBetWallet.HasBalance(player.Account!, terms.Currency, terms.Amount))
        {
            var reason = terms.Currency == DuelBetCurrency.WCoinC ? DuelBetRejection.NotEnoughWCoins : DuelBetRejection.NotEnoughJewels;
            return player.GetLocalizedMessage($"DuelBetting_{reason}");
        }

        await Duels.HandleDuelRequestAsync(player, target, allowBetting: publicDuel, terms: terms).ConfigureAwait(false);
        return string.Empty;
    }

    private static async ValueTask<string> RespondToWagerAsync(Player player, DuelBetRequest? request)
    {
        if (request is not { Accepted: { } accepted } || request.OfferId == Guid.Empty
            || player.DuelRoom is not { Wager: { } wager } room || wager.OfferId != request.OfferId)
        {
            return player.GetLocalizedMessage("DuelBetting_OfferExpired");
        }

        await Duels.HandleDuelResponseAsync(player, room.Requester.Id, room.Requester.Name, accepted, request.OfferId).ConfigureAwait(false);
        return string.Empty;
    }

    private static async ValueTask<string> PlaceAsync(Player player, Guid accountId, DuelBetRequest? request)
    {
        if (request is not { Side: { } side, Currency: { } currency } || request.Ticket == Guid.Empty)
        {
            return player.GetLocalizedMessage("DuelBetting_Invalid");
        }

        var match = player.GameContext.DuelRoomManager.GetMatch(request.Duel)?.Betting;
        if (match is null)
        {
            return player.GetLocalizedMessage("DuelBetting_Closed");
        }

        var ticket = new DuelBetTicket(request.Ticket, accountId, currency, side, request.Amount);
        var result = await player.RunPersistenceExclusiveAsync(() => match.PlaceAsync(player, ticket)).ConfigureAwait(false);
        if (result == DuelBetRejection.None && currency == DuelBetCurrency.WCoinC)
        {
            return player.GetLocalizedMessage("DuelBetting_WCoinBetAccepted");
        }

        return player.GetLocalizedMessage($"DuelBetting_{result}");
    }

    private static async ValueTask<string> ClaimAsync(Player player)
    {
        var claimed = await player.RunPersistenceExclusiveAsync(() => DuelBetWallet.ClaimAsync(player)).ConfigureAwait(false);
        return claimed switch
        {
            < 0 => player.GetLocalizedMessage("DuelBetting_TryAgain"),
            0 => player.GetLocalizedMessage("DuelBetting_NothingToClaim"),
            _ => player.GetLocalizedMessage("DuelBetting_ClaimedBalances", claimed),
        };
    }

    private static async ValueTask<string> SpectateAsync(Player player, DuelBetRequest? request)
    {
        if (request is not null && player.GameContext.DuelRoomManager.GetMatch(request.Duel) is { } match
            && match.CanSpectate(player) && await match.TryAddSpectatorAsync(player).ConfigureAwait(false))
        {
            return player.GetLocalizedMessage("DuelBetting_Spectating");
        }

        return player.GetLocalizedMessage("DuelBetting_CannotSpectate");
    }
}
