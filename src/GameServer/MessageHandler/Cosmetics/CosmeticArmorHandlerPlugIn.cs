// <copyright file="CosmeticArmorHandlerPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.MessageHandler.Cosmetics;

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Cosmetics;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.PlugIns;

/// <summary>Handles opt-in cosmetic armor requests from custom clients.</summary>
[PlugIn]
[Display(Name = "Cosmetic Armor", Description = "Equips persistent skins and handles WCoinC skin shop requests.")]
[Guid("ad3f89d8-120a-4142-ac35-e6a833d04377")]
internal sealed class CosmeticArmorHandlerPlugIn : IPacketHandlerPlugIn
{
    private readonly CosmeticArmorActions _actions = new();
    private readonly GameLogic.Muun.MuunActions _muun = new();
    private readonly SkinShopActions _shop = new();
    private readonly GameLogic.RankTitles.RankTitleActions _rankTitles = new();
    private readonly GameLogic.DailyRewards.DailyRewardActions _dailyRewards = new();
    private readonly GameLogic.PlayerActions.Items.ExcellentCombinationActions _combination = new();
    private readonly GameLogic.GuideBook.GuideBookActions _guideBook = new();
    private readonly GameLogic.PartySearch.PartySearchActions _partySearch = new();
    private readonly GameLogic.Market.MarketActions _market = new();
    private readonly GameLogic.Offline.OfflineLevelingActions _offlineLeveling = new();
    private readonly GameLogic.ItemBonuses.ItemBonusActions _itemBonuses = new();
    private readonly GameLogic.Features.FeatureListActions _features = new();
    private readonly GameLogic.DuelBetting.DuelBettingActions _duelBetting = new();
    public byte Key => CosmeticArmorRequestExtended.Code;
    public bool IsEncryptionExpected => false;

    public async ValueTask HandlePacketAsync(Player player, Memory<byte> packet)
    {
        var duelBettingHeaderSize = DuelBettingRequestExtended.GetRequiredSize(0);
        if (packet.Length >= duelBettingHeaderSize && packet.Span[0] == DuelBettingRequestExtended.HeaderType
            && packet.Span[4] == DuelBettingRequestExtended.SubCode)
        {
            DuelBettingRequestExtended duelBettingRequest = packet;
            await this._duelBetting.ExecuteAsync(player, duelBettingRequest.RequestId, duelBettingRequest.Operation, packet[duelBettingHeaderSize..]).ConfigureAwait(false);
            return;
        }

        // The C2 requests of this code: the Guide Book carries a whole draft, the Party Search, the Marketplace, the offline leveling, the item attributes and the feature list their JSON.
        var guideBookHeaderSize = GuideBookRequestExtended.GetRequiredSize(0);
        if (packet.Length >= guideBookHeaderSize && packet.Span[0] == GuideBookRequestExtended.HeaderType
            && packet.Span[4] == GuideBookRequestExtended.SubCode)
        {
            GuideBookRequestExtended guideBookRequest = packet;
            await this._guideBook.ExecuteAsync(player, guideBookRequest.RequestId, guideBookRequest.Operation, packet[guideBookHeaderSize..]).ConfigureAwait(false);
            return;
        }

        var marketHeaderSize = MarketRequestExtended.GetRequiredSize(0);
        if (packet.Length >= marketHeaderSize && packet.Span[0] == MarketRequestExtended.HeaderType
            && packet.Span[4] == MarketRequestExtended.SubCode && player is RemoteView.RemotePlayer remotePlayer)
        {
            MarketRequestExtended marketRequest = packet;
            await this._market.ExecuteAsync(
                player,
                marketRequest.RequestId,
                marketRequest.Operation,
                packet[marketHeaderSize..],
                item => RemoteView.MarketView.SerializeItem(remotePlayer, item)).ConfigureAwait(false);
            return;
        }

        var featuresHeaderSize = FeaturesRequestExtended.GetRequiredSize(0);
        if (packet.Length >= featuresHeaderSize && packet.Span[0] == FeaturesRequestExtended.HeaderType
            && packet.Span[4] == FeaturesRequestExtended.SubCode)
        {
            FeaturesRequestExtended featuresRequest = packet;
            var data = packet.Span[featuresHeaderSize..];
            int? itemNameStart = data.Length == sizeof(ushort) ? BinaryPrimitives.ReadUInt16LittleEndian(data) : null;
            await this._features.ExecuteAsync(player, featuresRequest.RequestId, itemNameStart).ConfigureAwait(false);
            return;
        }

        var itemBonusesHeaderSize = ItemBonusesRequestExtended.GetRequiredSize(0);
        if (packet.Length >= itemBonusesHeaderSize && packet.Span[0] == ItemBonusesRequestExtended.HeaderType
            && packet.Span[4] == ItemBonusesRequestExtended.SubCode)
        {
            ItemBonusesRequestExtended itemBonusesRequest = packet;
            await this._itemBonuses.ExecuteAsync(player, itemBonusesRequest.RequestId).ConfigureAwait(false);
            return;
        }

        var offlineLevelingHeaderSize = OfflineLevelingRequestExtended.GetRequiredSize(0);
        if (packet.Length >= offlineLevelingHeaderSize && packet.Span[0] == OfflineLevelingRequestExtended.HeaderType
            && packet.Span[4] == OfflineLevelingRequestExtended.SubCode)
        {
            OfflineLevelingRequestExtended offlineLevelingRequest = packet;
            await this._offlineLeveling.ExecuteAsync(player, offlineLevelingRequest.RequestId, offlineLevelingRequest.Operation, packet[offlineLevelingHeaderSize..]).ConfigureAwait(false);
            return;
        }

        var partySearchHeaderSize = PartySearchRequestExtended.GetRequiredSize(0);
        if (packet.Length >= partySearchHeaderSize && packet.Span[0] == PartySearchRequestExtended.HeaderType
            && packet.Span[4] == PartySearchRequestExtended.SubCode)
        {
            PartySearchRequestExtended partySearchRequest = packet;
            await this._partySearch.ExecuteAsync(player, partySearchRequest.RequestId, partySearchRequest.Operation, packet[partySearchHeaderSize..]).ConfigureAwait(false);
            return;
        }

        if (packet.Length == RankTitleRequestExtended.Length && packet.Span[0] == RankTitleRequestExtended.HeaderType
            && packet.Span[1] == packet.Length && packet.Span[3] == RankTitleRequestExtended.SubCode)
        {
            RankTitleRequestExtended rankRequest = packet;
            if (rankRequest.QuotedPrice <= int.MaxValue)
            {
                await this._rankTitles.ExecuteAsync(player, rankRequest.RequestId, rankRequest.Operation, rankRequest.Rank, (int)rankRequest.QuotedPrice).ConfigureAwait(false);
            }

            return;
        }

        if (packet.Length == DailyRewardOfferClaimExtended.Length && packet.Span[0] == DailyRewardOfferClaimExtended.HeaderType
            && packet.Span[1] == packet.Length && packet.Span[3] == DailyRewardOfferClaimExtended.SubCode)
        {
            DailyRewardOfferClaimExtended claim = packet;
            await this._dailyRewards.ExecuteAsync(player, claim.RequestId, GameLogic.DailyRewards.DailyRewardActions.ClaimOperation,
                claim.Day, offerKey: claim.OfferKey, choice: claim.Choice).ConfigureAwait(false);
            return;
        }

        if (packet.Length == DailyRewardRequestExtended.Length && packet.Span[0] == DailyRewardRequestExtended.HeaderType
            && packet.Span[1] == packet.Length && packet.Span[3] == DailyRewardRequestExtended.SubCode)
        {
            DailyRewardRequestExtended dailyRewardRequest = packet;
            await this._dailyRewards.ExecuteAsync(player, dailyRewardRequest.RequestId, dailyRewardRequest.Operation, dailyRewardRequest.Day).ConfigureAwait(false);
            return;
        }

        if (packet.Length == MuunRequestExtended.Length && packet.Span[0] == 0xC1
            && packet.Span[1] == packet.Length && packet.Span[3] == MuunRequestExtended.SubCode)
        {
            MuunRequestExtended muun = packet;
            await this._muun.ExecuteAsync(player, muun.RequestId, muun.Operation, muun.SourceSlot, muun.TargetSlot).ConfigureAwait(false);
            return;
        }

        if (packet.Length == ExcellentCombinationRequestExtended.Length && packet.Span[0] == 0xC1 && packet.Span[1] == packet.Length && packet.Span[3] == ExcellentCombinationRequestExtended.SubCode)
        {
            ExcellentCombinationRequestExtended combination = packet;
            await this._combination.ExecuteAsync(player, combination.RequestId, combination.Operation, combination.PrimarySlot, combination.SecondarySlot, combination.CoreCount).ConfigureAwait(false);
            return;
        }

        // The current client appends the previewed item level (one byte) to the request; an older one doesn't.
        if ((packet.Length == SkinShopRequestExtended.Length || packet.Length == SkinShopRequestExtended.Length + 1)
            && packet.Span[0] == 0xC1 && packet.Span[3] == SkinShopRequestExtended.SubCode)
        {
            SkinShopRequestExtended shop = packet;
            if (shop.QuotedPrice > int.MaxValue)
            {
                return;
            }

            var level = packet.Length > SkinShopRequestExtended.Length ? packet.Span[SkinShopRequestExtended.Length] : (byte)0;
            await this._shop.ExecuteAsync(player, shop.RequestId, shop.Operation, shop.ItemType, shop.Bonus, (int)shop.QuotedPrice, level).ConfigureAwait(false);
            return;
        }

        if (packet.Length != CosmeticArmorRequestExtended.Length || packet.Span[0] != 0xC1
            || packet.Span[3] != CosmeticArmorRequestExtended.SubCode)
        {
            return;
        }

        CosmeticArmorRequestExtended request = packet;
        await this._actions.ExecuteAsync(player, request.RequestId, request.Operation, request.InventorySlot, request.Part).ConfigureAwait(false);
    }
}
