// <copyright file="DailyRewardDay.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DailyRewards;

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using MUnique.OpenMU.DataModel.Composition;
using MUnique.OpenMU.DataModel.Configuration;

/// <summary>The daily login reward of one day of the month.</summary>
public sealed class DailyRewardDay : DailyRewardItem
{
    /// <summary>The maximum number of visible choices or items in a regular bundle.</summary>
    public const int MaximumItems = 8;

    /// <summary>The maximum number of items in a named package.</summary>
    public const int MaximumPackageItems = 15;

    /// <summary>Limits the total number of entries in the calendar editor.</summary>
    public const int MaximumConfiguredItems = 56;

    /// <summary>Gets or sets the day of the month, from 1 to 31.</summary>
    [Display(Name = nameof(DailyRewardResources.Day), ResourceType = typeof(DailyRewardResources))]
    [Range(1, DailyRewardCalendar.MaximumDays)]
    public int Day { get; set; } = 1;

    /// <summary>Gets or sets the zen which is added to the character's inventory.</summary>
    [Display(Name = nameof(DailyRewardResources.Zen), ResourceType = typeof(DailyRewardResources))]
    [Range(0, int.MaxValue)]
    public int Zen { get; set; }

    /// <summary>Gets or sets the WCoinC which is added to the account.</summary>
    [Display(Name = nameof(DailyRewardResources.WCoinC), ResourceType = typeof(DailyRewardResources))]
    [Range(0, int.MaxValue)]
    public int WCoinC { get; set; }

    /// <summary>Gets or sets the WCoinP which is added to the account.</summary>
    [Display(Name = nameof(DailyRewardResources.WCoinP), ResourceType = typeof(DailyRewardResources))]
    [Range(0, int.MaxValue)]
    public int WCoinP { get; set; }

    /// <summary>Gets or sets the Goblin Points which are added to the account.</summary>
    [Display(Name = nameof(DailyRewardResources.GoblinPoints), ResourceType = typeof(DailyRewardResources))]
    [Range(0, int.MaxValue)]
    public int GoblinPoints { get; set; }

    /// <summary>Gets or sets the additional items offered by this day.</summary>
    [MemberOfAggregate]
    public List<DailyRewardItem> Items { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether the player selects one item or package.</summary>
    public bool ChooseOneItem { get; set; }

    /// <summary>Gets a value indicating whether anything is granted on this day.</summary>
    public bool HasReward => this.HasCurrency || this.ItemCount > 0;

    /// <summary>Gets the number of items, including the item from an older calendar configuration.</summary>
    public int ItemCount => (this.Item is null ? 0 : 1) + this.Items.Count;

    /// <summary>Gets a value indicating whether a claim must identify the displayed item list.</summary>
    public bool RequiresOffer => this.ChooseOneItem || this.ItemCount > 1;

    /// <summary>Gets a value indicating whether the values are within their limits.</summary>
    internal bool IsValid => this is { Day: >= 1 and <= DailyRewardCalendar.MaximumDays, Zen: >= 0, WCoinC: >= 0, WCoinP: >= 0, GoblinPoints: >= 0, Items: not null }
        && this.ItemCount <= MaximumConfiguredItems && (!this.ChooseOneItem || this.ItemCount > 0)
        && this.HasValidOptions && this.Items.All(item => item is { Item: not null, HasValidOptions: true })
        && (!this.ChooseOneItem || this.ItemCount <= MaximumPackageItems || this.GetChoices().All(choice => choice.Length <= MaximumPackageItems));

    private bool HasCurrency => this.Zen > 0 || this.WCoinC > 0 || this.WCoinP > 0 || this.GoblinPoints > 0;

    /// <summary>Gets all offered items in the order displayed by the client.</summary>
    /// <returns>The configured items.</returns>
    public IEnumerable<DailyRewardItem> GetItems() => this.Item is null ? this.Items : this.Items.Prepend(this);

    /// <summary>Gets the selectable item lists in order of their first appearance.</summary>
    /// <returns>One array per standalone item or named package.</returns>
    public DailyRewardItem[][] GetChoices() => GroupChoices(this.GetItems());

    /// <summary>Projects this day into the offer the current character is able to claim.</summary>
    /// <param name="family">The base class of the selected character.</param>
    /// <returns>The projected day, or null if there is no eligible reward.</returns>
    public DailyRewardDay? ForClass(CharacterClass? family)
    {
        if (this.ItemCount == 0)
        {
            return this.HasCurrency ? this : null;
        }

        var items = this.GetAvailableItems(family);
        if (!FitsOffer(items, this.ChooseOneItem) || (items.Count == 0 && !this.HasCurrency))
        {
            return null;
        }

        var chooseOne = this.ChooseOneItem && GroupChoices(items).Length > 1;
        return items.Count == this.ItemCount && chooseOne == this.ChooseOneItem ? this : new DailyRewardDay
        {
            Day = this.Day,
            Zen = this.Zen,
            WCoinC = this.WCoinC,
            WCoinP = this.WCoinP,
            GoblinPoints = this.GoblinPoints,
            ChooseOneItem = chooseOne,
            Items = items,
        };
    }

    /// <summary>Identifies the terms displayed for this day, so an admin edit cannot change a pending choice.</summary>
    /// <param name="month">The calendar month, including the year.</param>
    /// <returns>The offer identifier.</returns>
    public uint GetOfferKey(int month)
    {
        var data = JsonSerializer.SerializeToUtf8Bytes(new
        {
            month,
            this.Day,
            this.Zen,
            this.WCoinC,
            this.WCoinP,
            this.GoblinPoints,
            this.ChooseOneItem,
            Items = this.GetItems().Select(entry => new
            {
                entry.Item!.Group,
                entry.Item!.Number,
                entry.ItemLevel,
                entry.ItemQuantity,
                entry.ItemDurationHours,
                entry.ItemSkill,
                entry.ItemLuck,
                entry.ItemOption,
                entry.ItemExcellentOptions,
                Package = entry.PackageName?.Trim(),
            }),
        });
        var key = BinaryPrimitives.ReadUInt32LittleEndian(SHA256.HashData(data));
        return key == 0 ? 1 : key;
    }

    /// <inheritdoc />
    public override string ToString() => FormattableString.Invariant($"{this.Day}: {this.Item?.Name.ValueInNeutralLanguage ?? string.Empty} {this.Zen}");

    internal bool FitsOfferForClass(CharacterClass? family) => FitsOffer(this.GetAvailableItems(family), this.ChooseOneItem);

    private static DailyRewardItem[][] GroupChoices(IEnumerable<DailyRewardItem> items) => items
        .Select((entry, index) => (entry, index))
        .GroupBy(value => string.IsNullOrWhiteSpace(value.entry.PackageName)
            ? (Name: string.Empty, Index: value.index)
            : (Name: value.entry.PackageName.Trim().ToUpperInvariant(), Index: -1))
        .Select(group => group.Select(value => value.entry).ToArray())
        .ToArray();

    private static bool FitsOffer(List<DailyRewardItem> items, bool chooseOne)
    {
        if (items.Count <= MaximumItems)
        {
            return true;
        }

        if (!chooseOne)
        {
            return false;
        }

        var choices = GroupChoices(items);
        return choices.Length <= MaximumItems && choices.All(choice => choice.Length <= MaximumPackageItems);
    }

    private List<DailyRewardItem> GetAvailableItems(CharacterClass? family) => this.ChooseOneItem
        ? this.GetChoices().Where(choice => choice.All(item => item.IsAvailableTo(family))).SelectMany(choice => choice).ToList()
        : this.GetItems().Where(item => item.IsAvailableTo(family)).ToList();
}
