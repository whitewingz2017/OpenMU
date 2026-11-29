// <copyright file="DailyRewardView.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Inventory;

using System.Runtime.InteropServices;
using System.Text.Json;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.DailyRewards;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>Sends the daily login rewards of the current month and the days the account claimed.</summary>
[PlugIn]
[Display(Name = nameof(DailyRewardResources.Name), Description = nameof(DailyRewardResources.Description), ResourceType = typeof(DailyRewardResources))]
[Guid("9325d675-5d89-4004-8540-0a4df2259b89")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public sealed class DailyRewardView : IDailyRewardView
{
    private readonly RemotePlayer _player;

    /// <summary>Initializes a new instance of the <see cref="DailyRewardView"/> class.</summary>
    /// <param name="player">The receiving player.</param>
    public DailyRewardView(RemotePlayer player) => this._player = player;

    /// <inheritdoc />
    public async ValueTask ShowAsync(uint requestId, string? messageKey)
    {
        if (this._player.Connection is not { } connection)
        {
            return;
        }

        var settings = DailyRewardFeaturePlugIn.Settings(this._player.GameContext);
        var calendar = DailyRewardCalendar.Today(DateTime.UtcNow);
        var data = this.SerializeCalendar(requestId, messageKey, settings, calendar, includePreviewItems: true);
        if (DailyRewardResponseExtendedRef.GetRequiredSize(data.Length) > ushort.MaxValue)
        {
            data = this.SerializeCalendar(requestId, messageKey, settings, calendar, includePreviewItems: false);
        }

        await connection.SendAsync(() =>
        {
            var size = DailyRewardResponseExtendedRef.GetRequiredSize(data.Length);
            var packet = new DailyRewardResponseExtendedRef(connection.Output.GetSpan(size)[..size]);
            data.CopyTo(packet.Data);
            return size;
        }).ConfigureAwait(false);
    }

    private byte[] SerializeCalendar(uint requestId, string? messageKey, DailyRewardSettings? settings,
        (int Month, int Day, int DaysInMonth) calendar, bool includePreviewItems)
    {
        var (month, today, daysInMonth) = calendar;
        var family = CharacterClassFamily.Of(this._player);
        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            RequestId = requestId,
            Status = messageKey is null ? "Ready" : this._player.GetLocalizedMessage(messageKey),
            Enabled = settings is not null,
            Month = month,
            Today = today,
            DaysInMonth = daysInMonth,
            ClaimedMask = this._player.Account is { } account ? DailyRewardCalendar.ClaimedDays(account, month) : 0,
            Days = (settings?.Days ?? []).Where(day => day.HasReward && day.Day <= daysInMonth)
                .Select(day => day.ForClass(family)).OfType<DailyRewardDay>().OrderBy(day => day.Day)
                .Select(day => ProjectDay(day, month, today, includePreviewItems)),
        });
    }

    private static object ProjectDay(DailyRewardDay day, int month, int today, bool includePreviewItems)
    {
        // The sole eligible package is directly claimable. Keep it grouped if its pieces would exceed the bundle limit.
        var showPackages = day.ChooseOneItem || day.ItemCount > DailyRewardDay.MaximumItems;
        var rows = showPackages ? day.GetChoices() : day.GetItems().Select(item => new[] { item }).ToArray();
        var firstRow = rows.FirstOrDefault();
        var includeContents = includePreviewItems || day.Day == today;
        var includeRows = includeContents && rows.Length > 1;
        return new
        {
            day.Day,
            day.Zen,
            day.WCoinC,
            day.WCoinP,
            day.GoblinPoints,
            ItemCount = rows.Length,
            day.ChooseOneItem,
            Item = firstRow is null ? null : ProjectItem(firstRow[0], showPackages ? firstRow[0].PackageName : null,
                rows.Length == 1 && includeContents ? firstRow : null),
            Items = includeRows ? rows.Select(row => ProjectItem(row[0], showPackages ? row[0].PackageName : null, row)).ToArray() : null,
            OfferKey = day.Day == today && day.RequiresOffer ? day.GetOfferKey(month) : 0,
        };
    }

    private static object ProjectItem(DailyRewardItem entry, string? packageName, DailyRewardItem[]? contents = null)
    {
        var item = entry.Item!;
        var isStackable = item.Durability > 1 && item.ItemSlot is null;
        var durability = isStackable && entry.ItemQuantity > 0 ? Math.Min(entry.ItemQuantity, item.Durability) : item.Durability;
        return new
        {
            ItemType = (item.Group * 512) + item.Number,
            Name = item.Name.ValueInNeutralLanguage,
            Level = Math.Min(entry.ItemLevel, item.MaximumItemLevel),
            Durability = durability,
            Quantity = isStackable ? durability : 1,
            Luck = entry.ItemLuck,
            Skill = entry.ItemSkill,
            Option = entry.ItemOption,
            Excellent = entry.ItemExcellentOptions,
            DurationHours = entry.ItemDurationHours,
            PackageName = string.IsNullOrWhiteSpace(packageName) ? null : packageName.Trim(),
            PackageContents = string.IsNullOrWhiteSpace(packageName) ? null : contents?.Select(part => part.Item!.Name.ValueInNeutralLanguage).ToArray(),
        };
    }
}
