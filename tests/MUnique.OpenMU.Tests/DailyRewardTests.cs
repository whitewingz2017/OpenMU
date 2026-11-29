// <copyright file="DailyRewardTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text.Json;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.DailyRewards;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameServer.RemoteView.Inventory;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>Tests the calendar month daily login rewards.</summary>
[TestFixture]
public class DailyRewardTests
{
    private static readonly DateTime Now = new(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Only entering from character selection sends the automatic calendar.</summary>
    [Test]
    public async Task CalendarAutoOpensOnlyOnCharacterLoginAsync()
    {
        var (player, _, _) = await CreateAsync().ConfigureAwait(false);
        var plugin = new DailyRewardFeaturePlugIn();
        var view = Mock.Get(player.ViewPlugIns.GetPlugIn<IDailyRewardView>()!);

        await plugin.PlayerStateChangedAsync(player, PlayerState.CharacterSelection, PlayerState.EnteredWorld).ConfigureAwait(false);
        foreach (var state in new[] { PlayerState.Dead, PlayerState.ChangingMap, PlayerState.NpcDialogOpened, PlayerState.TradeOpened })
        {
            await plugin.PlayerStateChangedAsync(player, state, PlayerState.EnteredWorld).ConfigureAwait(false);
        }

        view.Verify(v => v.ShowAsync(0, null), Times.Once);

        await plugin.PlayerStateChangedAsync(player, PlayerState.CharacterSelection, PlayerState.EnteredWorld).ConfigureAwait(false);
        view.Verify(v => v.ShowAsync(0, null), Times.Exactly(2));
    }

    /// <summary>Includes every preview item while issuing a claim offer for today's reward only.</summary>
    /// <param name="package">Whether two items share the first preview row.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async Task CalendarIncludesItemsForOtherDaysWithoutAnOfferAsync(bool package)
    {
        var (player, output) = CastleSiegeRemoteViewTestHelper.CreatePlayer();
        using (output)
        {
            var (_, today, _) = DailyRewardCalendar.Today(DateTime.UtcNow);
            var previewDay = today == 1 ? 2 : 1;
            var item = new BasicModel.ItemDefinition { Group = 14, Number = 0, Name = "Reward item" };
            var restricted = new DailyRewardItem { Item = item, ClassFamily = new BasicModel.CharacterClass { Number = 8 } };
            var settings = new DailyRewardSettings
            {
                Days = new[] { today, previewDay }.Select(day => new DailyRewardDay
                {
                    Day = day,
                    ChooseOneItem = true,
                    Items = package
                        ? [new DailyRewardItem { Item = item, PackageName = "Knight kit" }, restricted, new DailyRewardItem { Item = item }, new DailyRewardItem { Item = item, PackageName = "Knight kit" }]
                        : [new DailyRewardItem { Item = item }, restricted, new DailyRewardItem { Item = item }],
                }).ToList(),
            };
            player.GameContext.FeaturePlugIns.AddPlugIn(new DailyRewardFeaturePlugIn { Configuration = settings }, true);
            await new DailyRewardView(player).ShowAsync(1, null).ConfigureAwait(false);

            using var json = JsonDocument.Parse(output.ToArray().AsMemory(5));
            var days = json.RootElement.GetProperty("Days").EnumerateArray().ToArray();
            var preview = days.Single(day => day.GetProperty("Day").GetInt32() == previewDay);
            var current = days.Single(day => day.GetProperty("Day").GetInt32() == today);
            Assert.That(preview.GetProperty("Items").GetArrayLength(), Is.EqualTo(2));
            Assert.That(current.GetProperty("ItemCount").GetInt32(), Is.EqualTo(2));
            if (package)
            {
                var first = preview.GetProperty("Items")[0];
                Assert.That(first.GetProperty("PackageName").GetString(), Is.EqualTo("Knight kit"));
                Assert.That(first.GetProperty("PackageContents").GetArrayLength(), Is.EqualTo(2));
            }

            Assert.That(preview.GetProperty("OfferKey").GetUInt32(), Is.Zero);
            Assert.That(current.GetProperty("OfferKey").GetUInt32(), Is.Not.Zero);
        }
    }

    /// <summary>A full package uses one calendar row, including when it is the only eligible reward.</summary>
    /// <param name="hasAlternative">Whether to include another choice.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async Task FullPackageFitsInOneCalendarRowAsync(bool hasAlternative)
    {
        var (player, output) = CastleSiegeRemoteViewTestHelper.CreatePlayer();
        using (output)
        {
            var (_, today, _) = DailyRewardCalendar.Today(DateTime.UtcNow);
            var day = new DailyRewardDay { Day = today, ChooseOneItem = true };
            for (var index = 0; index < 15; index++)
            {
                AddSkin(day, 0).PackageName = "Elf Equipment";
            }

            if (hasAlternative)
            {
                AddSkin(day, 0).PackageName = "Other equipment";
            }

            var settings = new DailyRewardSettings { Days = [day] };
            player.GameContext.FeaturePlugIns.AddPlugIn(new DailyRewardFeaturePlugIn { Configuration = settings }, true);
            await new DailyRewardView(player).ShowAsync(1, null).ConfigureAwait(false);

            using var json = JsonDocument.Parse(output.ToArray().AsMemory(5));
            var current = json.RootElement.GetProperty("Days")[0];
            var package = hasAlternative ? current.GetProperty("Items")[0] : current.GetProperty("Item");
            Assert.That(current.GetProperty("ItemCount").GetInt32(), Is.EqualTo(hasAlternative ? 2 : 1));
            Assert.That(current.GetProperty("ChooseOneItem").GetBoolean(), Is.EqualTo(hasAlternative));
            Assert.That(current.GetProperty("OfferKey").GetUInt32(), Is.Not.Zero);
            Assert.That(package.GetProperty("PackageName").GetString(), Is.EqualTo("Elf Equipment"));
            Assert.That(package.GetProperty("PackageContents").GetArrayLength(), Is.EqualTo(15));

            AddSkin(day, 0).PackageName = "Elf Equipment";
            Assert.That(settings.IsValid(player.GameContext.Configuration), Is.False);
        }
    }

    /// <summary>Today's reward grants every configured part once per account and day.</summary>
    [Test]
    public async Task ClaimGrantsTodaysRewardOnceAsync()
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        await actions.ExecuteAsync(player, 1, 1, today, Now).ConfigureAwait(false);

        Assert.That(player.Money, Is.EqualTo(1000));
        Assert.That(player.Account!.WCoinC, Is.EqualTo(10));
        Assert.That(player.Account.WCoinP, Is.EqualTo(20));
        Assert.That(player.Account.GoblinPoints, Is.EqualTo(30));
        var item = player.Inventory!.Items.Single();
        Assert.That(item.Level, Is.EqualTo(3));
        Assert.That(item.ExpiresAtUtc, Is.Null);
        Assert.That(DailyRewardCalendar.IsClaimed(DailyRewardCalendar.ClaimedDays(player.Account, DailyRewardCalendar.Today(Now).Month), today), Is.True);

        await actions.ExecuteAsync(player, 2, 1, today, Now).ConfigureAwait(false);
        Assert.That(player.Money, Is.EqualTo(1000));
        Assert.That(player.Account.WCoinC, Is.EqualTo(10));
        Assert.That(player.Inventory.Items.Count, Is.EqualTo(1));
    }

    /// <summary>Only the server's current day can be claimed; a replayed request is ignored.</summary>
    /// <param name="dayOffset">The offset of the claimed day to today.</param>
    /// <param name="requestId">The request identifier.</param>
    [TestCase(1, 1u)]
    [TestCase(-1, 1u)]
    [TestCase(0, 0u)]
    public async Task OtherDaysAndReplaysAreRejectedAsync(int dayOffset, uint requestId)
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        await actions.ExecuteAsync(player, requestId, 1, (byte)(today + dayOffset), Now).ConfigureAwait(false);
        Assert.That(player.Money, Is.Zero);
        Assert.That(player.Account!.WCoinC, Is.Zero);
        Assert.That(player.Inventory!.Items, Is.Empty);
        Assert.That(player.Account.DailyRewardClaimedDays, Is.Zero);
    }

    /// <summary>Days claimed in a previous month don't count in the current month.</summary>
    [Test]
    public async Task ClaimedDaysStartOverEachMonthAsync()
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var month = DailyRewardCalendar.Today(Now).Month;
        player.Account!.DailyRewardMonth = month - 1;
        player.Account.DailyRewardClaimedDays = DailyRewardCalendar.DayBit(today);
        await actions.ExecuteAsync(player, 1, 1, today, Now).ConfigureAwait(false);
        Assert.That(player.Account.DailyRewardMonth, Is.EqualTo(month));
        Assert.That(player.Account.DailyRewardClaimedDays, Is.EqualTo(DailyRewardCalendar.DayBit(today)));
        Assert.That(player.Money, Is.EqualTo(1000));
    }

    /// <summary>An item which doesn't fit leaves the whole reward unclaimed.</summary>
    [Test]
    public async Task FullInventoryClaimsNothingAsync()
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var settings = DailyRewardFeaturePlugIn.Settings(player.GameContext)!;
        settings.GetDay(today)!.Item!.Width = 9;
        settings.GetDay(today)!.ItemDurationHours = 24;
        player.GameContext.PlugInManager.RegisterPlugIn<IPeriodicTaskPlugIn, ItemExpirationPlugIn>();
        await actions.ExecuteAsync(player, 1, 1, today, Now).ConfigureAwait(false);
        Assert.That(player.Money, Is.Zero);
        Assert.That(player.Account!.WCoinC, Is.Zero);
        Assert.That(player.Account.DailyRewardClaimedDays, Is.Zero);
        Assert.That(player.Inventory!.Items, Is.Empty);
    }

    /// <summary>A day without a reward can't be claimed, and invalid settings disable the feature.</summary>
    [Test]
    public async Task EmptyDayAndInvalidSettingsClaimNothingAsync()
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var settings = DailyRewardFeaturePlugIn.Settings(player.GameContext)!;
        var reward = settings.Days.Single(day => day.Day == today);
        settings.Days.Remove(reward);
        await actions.ExecuteAsync(player, 1, 1, today, Now).ConfigureAwait(false);
        Assert.That(player.Account!.DailyRewardClaimedDays, Is.Zero);

        settings.Days.Add(reward);
        settings.Days.Add(new DailyRewardDay { Day = today, Zen = 1 });
        Assert.That(settings.IsValid(), Is.False);
        Assert.That(DailyRewardFeaturePlugIn.Settings(player.GameContext), Is.Null);
        await actions.ExecuteAsync(player, 2, 1, today, Now).ConfigureAwait(false);
        Assert.That(player.Money, Is.Zero);
    }

    /// <summary>The calendar uses the days of the current month.</summary>
    [Test]
    public void CalendarUsesTheLocalMonth()
    {
        var (month, day, daysInMonth) = DailyRewardCalendar.Today(new DateTime(2026, 2, 10, 12, 0, 0, DateTimeKind.Utc), TimeZoneInfo.Utc);
        Assert.That(month, Is.EqualTo(202602));
        Assert.That(day, Is.EqualTo(10));
        Assert.That(daysInMonth, Is.EqualTo(28));
    }

    /// <summary>Every item category receives the same deadline and is removed only when it expires.</summary>
    /// <param name="group">The reward item's group.</param>
    /// <param name="number">The reward item's number.</param>
    [TestCase(14, 13)]
    [TestCase(0, 0)]
    [TestCase(12, 320)]
    [TestCase(13, 300)]
    public async Task TimedRewardExpiresAfterOneDayAsync(byte group, short number)
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        player.GameContext.PlugInManager.RegisterPlugIn<IPeriodicTaskPlugIn, ItemExpirationPlugIn>();
        var reward = DailyRewardFeaturePlugIn.Settings(player.GameContext)!.GetDay(today)!;
        reward.Item!.Group = group;
        reward.Item.Number = number;
        if (group == 12)
        {
            reward.Item.ItemSlot = new BasicModel.ItemSlotType { ItemSlots = { 247 } };
        }
        else if (group == 13)
        {
            reward.Item.ItemSlot = new BasicModel.ItemSlotType { ItemSlots = { 8 } };
            reward.Item.Skill = new BasicModel.Skill { DamageType = DamageType.Fenrir };
        }

        reward.ItemDurationHours = 24;
        await actions.ExecuteAsync(player, 1, 1, today, Now).ConfigureAwait(false);
        var item = player.Inventory!.Items.Single();
        Assert.That(item.ExpiresAtUtc, Is.EqualTo(Now.AddDays(1)));
        if (group == 13)
        {
            Assert.That(item.HasSkill, Is.True);
        }

        await ItemExpiration.RemoveExpiredAsync(player, Now.AddDays(1).AddSeconds(-1)).ConfigureAwait(false);
        Assert.That(player.Inventory.Items.Count(), Is.EqualTo(1));
        await ItemExpiration.RemoveExpiredAsync(player, Now.AddDays(1)).ConfigureAwait(false);
        Assert.That(player.Inventory.Items, Is.Empty);
    }

    /// <summary>Disabled enforcement or an unrepresentable expiration refuses the entire reward.</summary>
    /// <param name="enforcement">Whether the expiration plugin is active.</param>
    /// <param name="hours">The configured duration.</param>
    [TestCase(false, 24)]
    [TestCase(true, 596523)]
    public async Task UnsupportedExpirationClaimsNothingAsync(bool enforcement, int hours)
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        if (enforcement)
        {
            player.GameContext.PlugInManager.RegisterPlugIn<IPeriodicTaskPlugIn, ItemExpirationPlugIn>();
        }

        DailyRewardFeaturePlugIn.Settings(player.GameContext)!.GetDay(today)!.ItemDurationHours = hours;
        await actions.ExecuteAsync(player, 1, 1, today, Now).ConfigureAwait(false);
        Assert.That(player.Inventory!.Items, Is.Empty);
        Assert.That(player.Account!.DailyRewardClaimedDays, Is.Zero);
        Assert.That(player.Account.WCoinC, Is.Zero);
        Assert.That(player.Money, Is.Zero);
    }

    /// <summary>Invalid durations are rejected by configuration validation.</summary>
    /// <param name="hours">The invalid duration.</param>
    [TestCase(-1)]
    [TestCase(int.MaxValue)]
    public void InvalidDurationDisablesCalendar(int hours)
    {
        var settings = new DailyRewardSettings();
        settings.Days.First().ItemDurationHours = hours;
        Assert.That(settings.IsValid(), Is.False);
    }

    /// <summary>All items in a bundle are granted with their own lifetime.</summary>
    [Test]
    public async Task BundleGrantsPermanentAndTimedItemsAsync()
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        player.GameContext.PlugInManager.RegisterPlugIn<IPeriodicTaskPlugIn, ItemExpirationPlugIn>();
        var reward = DailyRewardFeaturePlugIn.Settings(player.GameContext)!.GetDay(today)!;
        var timed = AddSkin(reward, 24);
        await actions.ExecuteAsync(player, 1, DailyRewardActions.ClaimOperation, today, Now, OfferKey(reward)).ConfigureAwait(false);

        Assert.That(player.Inventory!.Items.Count, Is.EqualTo(2));
        Assert.That(player.Inventory.Items.Single(item => item.Definition == reward.Item).ExpiresAtUtc, Is.Null);
        Assert.That(player.Inventory.Items.Single(item => item.Definition == timed.Item).ExpiresAtUtc, Is.EqualTo(Now.AddHours(24)));
        Assert.That(player.Account!.WCoinC, Is.EqualTo(10));
    }

    /// <summary>Invalid or stale selections leave the day available, then the selected item and currency are granted once.</summary>
    /// <param name="selection">The one-based index the player selects.</param>
    [TestCase((byte)1)]
    [TestCase((byte)2)]
    public async Task ChoiceGrantsOnlyTheSelectedItemAsync(byte selection)
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var reward = DailyRewardFeaturePlugIn.Settings(player.GameContext)!.GetDay(today)!;
        var choice = AddSkin(reward, 48);
        reward.ChooseOneItem = true;
        var stale = OfferKey(reward);
        choice.ItemDurationHours = 72;
        var current = OfferKey(reward);
        await actions.ExecuteAsync(player, 1, DailyRewardActions.ClaimOperation, today, Now).ConfigureAwait(false);
        await actions.ExecuteAsync(player, 2, DailyRewardActions.ClaimOperation, today, Now, stale, selection).ConfigureAwait(false);
        await actions.ExecuteAsync(player, 3, DailyRewardActions.ClaimOperation, today, Now, current, 3).ConfigureAwait(false);

        Assert.That(player.Inventory!.Items, Is.Empty);
        Assert.That(player.Account!.DailyRewardClaimedDays, Is.Zero);
        Assert.That(player.Account.WCoinC, Is.Zero);

        if (selection == 2)
        {
            player.GameContext.PlugInManager.RegisterPlugIn<IPeriodicTaskPlugIn, ItemExpirationPlugIn>();
        }

        await actions.ExecuteAsync(player, 4, DailyRewardActions.ClaimOperation, today, Now, current, selection).ConfigureAwait(false);
        await actions.ExecuteAsync(player, 5, DailyRewardActions.ClaimOperation, today, Now, current, 1).ConfigureAwait(false);
        var item = player.Inventory.Items.Single();
        Assert.That(item.Definition, Is.SameAs(selection == 1 ? reward.Item : choice.Item));
        Assert.That(item.ExpiresAtUtc, Is.EqualTo(selection == 1 ? (DateTime?)null : Now.AddHours(72)));
        Assert.That(player.Account.WCoinC, Is.EqualTo(10));
    }

    /// <summary>One selection grants the whole package, with an atomic retry if a piece cannot fit.</summary>
    /// <param name="hasAlternative">Whether the player has another package to choose from.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async Task PackageClaimGrantsOnlyTheSelectedBundleAsync(bool hasAlternative)
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var settings = DailyRewardFeaturePlugIn.Settings(player.GameContext)!;
        var day = settings.GetDay(today)!;
        day.ChooseOneItem = true;
        day.PackageName = "Armor kit";
        Assert.That(settings.IsValid(player.GameContext.Configuration), Is.True);
        var piece = AddSkin(day, 0);
        var family = CharacterClassFamily.Of(player);
        var staleKey = OfferKey(day.ForClass(family)!);
        piece.PackageName = "armor kit";
        for (var index = 2; index < 15; index++)
        {
            AddSkin(day, 0).PackageName = day.PackageName;
        }

        if (hasAlternative)
        {
            for (var index = 0; index < 7; index++)
            {
                AddSkin(day, 0).PackageName = "Pet kit";
            }
        }

        Assert.That(settings.IsValid(player.GameContext.Configuration), Is.True);
        Assert.That(day.GetChoices().Select(choice => choice.Length), Is.EqualTo(hasAlternative ? new[] { 15, 7 } : new[] { 15 }));
        var offer = day.ForClass(family)!;
        Assert.That(offer.ChooseOneItem, Is.EqualTo(hasAlternative));
        var key = OfferKey(offer);
        var selection = hasAlternative ? (byte)1 : (byte)0;
        await actions.ExecuteAsync(player, 1, DailyRewardActions.ClaimOperation, today, Now, staleKey, selection).ConfigureAwait(false);
        Assert.That(player.Inventory!.Items, Is.Empty);

        piece.Item!.Width = 9;
        await actions.ExecuteAsync(player, 2, DailyRewardActions.ClaimOperation, today, Now, key, selection).ConfigureAwait(false);
        Assert.That(player.Inventory.Items, Is.Empty);
        Assert.That(player.Account!.DailyRewardClaimedDays, Is.Zero);

        piece.Item.Width = 1;
        await actions.ExecuteAsync(player, 3, DailyRewardActions.ClaimOperation, today, Now, key, selection).ConfigureAwait(false);
        Assert.That(player.Inventory.Items.Select(item => item.Definition), Is.EquivalentTo(offer.GetChoices()[0].Select(entry => entry.Item)));
        Assert.That(player.Account.WCoinC, Is.EqualTo(10));
    }

    /// <summary>An Elf can select either build, and the account can claim only the selected package.</summary>
    /// <param name="selection">The chosen one-based package index.</param>
    [TestCase(1)]
    [TestCase(2)]
    public async Task ElfCanChooseBetweenFullBuildPackagesAsync(byte selection)
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var configuration = player.GameContext.Configuration;
        var elf = configuration.CharacterClasses.FirstOrDefault(characterClass => characterClass.Number == 8);
        if (elf is null)
        {
            elf = new BasicModel.CharacterClass { Number = 8 };
            configuration.CharacterClasses.Add(elf);
        }

        player.SelectedCharacter!.CharacterClass = elf;
        var settings = DailyRewardFeaturePlugIn.Settings(player.GameContext)!;
        var day = settings.GetDay(today)!;
        day.Item = null;
        day.ChooseOneItem = true;
        var set = Enumerable.Range(7, 5).Select(group => MakeEquipment((byte)group, "Elf set piece")).ToArray();
        var agi = set.Append(MakeEquipment(4, "Elf Bow")).ToArray();
        var energy = set.Append(MakeEquipment(2, "Elf Mace")).Append(MakeEquipment(6, "Elf Shield")).ToArray();
        day.Items.AddRange(agi.Select(item => new DailyRewardItem { Item = item, ClassFamily = elf, PackageName = "Agi Elf" }));
        day.Items.AddRange(energy.Select(item => new DailyRewardItem { Item = item, ClassFamily = elf, PackageName = "Energy Elf (Buffer)" }));

        Assert.That(settings.IsValid(configuration), Is.True);
        var offer = day.ForClass(CharacterClassFamily.Of(player))!;
        Assert.That(offer.GetChoices().Select(choice => choice.Length), Is.EqualTo(new[] { 6, 7 }));
        var key = OfferKey(offer);
        await actions.ExecuteAsync(player, 1, DailyRewardActions.ClaimOperation, today, Now, key, selection).ConfigureAwait(false);
        var other = (byte)(selection == 1 ? 2 : 1);
        await actions.ExecuteAsync(player, 2, DailyRewardActions.ClaimOperation, today, Now, key, other).ConfigureAwait(false);

        Assert.That(player.Inventory!.Items.Select(item => item.Definition), Is.EquivalentTo(selection == 1 ? agi : energy));
        Assert.That(player.Account!.DailyRewardClaimedDays, Is.EqualTo(DailyRewardCalendar.DayBit(today)));

        BasicModel.ItemDefinition MakeEquipment(byte group, string name) => new()
        {
            Group = group,
            Number = 100,
            Name = name,
            Width = 1,
            Height = 1,
            Durability = 1,
            QualifiedCharacters = { elf },
        };
    }

    /// <summary>Items already added during the attempt are removed if a later item cannot fit.</summary>
    [Test]
    public async Task PartialBundleDoesNotGrantAnythingAsync()
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var reward = DailyRewardFeaturePlugIn.Settings(player.GameContext)!.GetDay(today)!;
        var second = AddSkin(reward, 0);
        second.Item!.Width = 9;
        await actions.ExecuteAsync(player, 1, DailyRewardActions.ClaimOperation, today, Now, OfferKey(reward)).ConfigureAwait(false);

        Assert.That(player.Inventory!.Items, Is.Empty);
        Assert.That(player.Account!.DailyRewardClaimedDays, Is.Zero);
        Assert.That(player.Account.WCoinC, Is.Zero);
        Assert.That(player.Money, Is.Zero);

        second.Item.Width = 1;
        await actions.ExecuteAsync(player, 2, DailyRewardActions.ClaimOperation, today, Now, OfferKey(reward)).ConfigureAwait(false);
        Assert.That(player.Inventory.Items.Count, Is.EqualTo(2));
    }

    /// <summary>Saved offers preserve item references, order, durations and the choice setting.</summary>
    [Test]
    public void ConfiguredChoicesRoundTrip()
    {
        var primary = new BasicModel.ItemDefinition { Id = Guid.NewGuid(), Group = 12, Number = 319, Name = "Permanent skin" };
        var day = new DailyRewardDay { Day = 1, Item = primary, ChooseOneItem = true, PackageName = "Starter kit" };
        var timed = AddSkin(day, 24);
        timed.PackageName = day.PackageName;
        var skin = (BasicModel.ItemDefinition)timed.Item!;
        skin.Id = Guid.NewGuid();
        var family = new BasicModel.CharacterClass { Id = Guid.NewGuid(), Number = 4 };
        timed.ClassFamily = family;
        var source = new Mock<IDataSource<GameConfiguration>>();
        source.Setup(data => data.Get(primary.Id)).Returns(primary);
        source.Setup(data => data.Get(skin.Id)).Returns(skin);
        source.Setup(data => data.Get(family.Id)).Returns(family);
        var references = new ByDataSourceReferenceHandler(source.Object);
        var plugIn = new BasicModel.PlugInConfiguration();
        plugIn.SetConfiguration(new DailyRewardSettings { Days = [day] }, references);

        var reloaded = plugIn.GetConfiguration<DailyRewardSettings>(references);
        Assert.That(reloaded!.IsValid(), Is.True);
        var saved = reloaded.GetDay(1)!;
        Assert.That(saved.ChooseOneItem, Is.True);
        Assert.That(saved.GetItems().Select(item => item.Item), Is.EqualTo(new[] { primary, skin }));
        Assert.That(saved.GetItems().Select(item => item.ItemDurationHours), Is.EqualTo(new[] { 0, 24 }));
        Assert.That(saved.GetChoices().Single().Select(item => item.PackageName), Is.All.EqualTo("Starter kit"));
        Assert.That(saved.Items.Single().ClassFamily, Is.SameAs(family));
    }

    /// <summary>Complete sets for two class families fit on the same day and only the matching bundle can be claimed.</summary>
    [TestCase(4, 1)]
    [TestCase(6, 1)]
    [TestCase(7, 1)]
    [TestCase(8, 11)]
    [TestCase(10, 11)]
    [TestCase(11, 11)]
    public async Task ClaimProjectsBundlesAcrossPromotionsAsync(byte characterClass, short expectedItem)
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var classes = player.GameContext.Configuration.CharacterClasses;
        var knight = new BasicModel.CharacterClass { Number = 4, NextGenerationClass = new BasicModel.CharacterClass
            { Number = 6, NextGenerationClass = new BasicModel.CharacterClass { Number = 7 } } };
        var elf = new BasicModel.CharacterClass { Number = 8, NextGenerationClass = new BasicModel.CharacterClass
            { Number = 10, NextGenerationClass = new BasicModel.CharacterClass { Number = 11 } } };
        var gladiator = new BasicModel.CharacterClass { Number = 12 };
        foreach (var entry in new[] { knight, knight.NextGenerationClass!, knight.NextGenerationClass!.NextGenerationClass!,
                     elf, elf.NextGenerationClass!, elf.NextGenerationClass!.NextGenerationClass!, gladiator })
        {
            classes.Add(entry);
        }

        player.SelectedCharacter!.CharacterClass = classes.Single(entry => entry.Number == characterClass);
        var settings = DailyRewardFeaturePlugIn.Settings(player.GameContext)!;
        var day = settings.GetDay(today)!;
        day.Item = null;
        for (byte group = 7; group <= 11; group++)
        {
            var dragon = new BasicModel.ItemDefinition { Group = group, Number = 1, Width = 1, Height = 1, Durability = 1 };
            dragon.QualifiedCharacters.Add(knight.NextGenerationClass!);
            dragon.QualifiedCharacters.Add(gladiator);
            var silk = new BasicModel.ItemDefinition { Group = group, Number = 11, Width = 1, Height = 1, Durability = 1 };
            silk.QualifiedCharacters.Add(elf.NextGenerationClass!.NextGenerationClass!);
            day.Items.Add(new DailyRewardItem { Item = dragon, ClassFamily = knight });
            day.Items.Add(new DailyRewardItem { Item = silk });
        }

        Assert.That(settings.IsValid(player.GameContext.Configuration), Is.True);
        Assert.That(day.ForClass(gladiator)!.ItemCount, Is.Zero);
        var offer = day.ForClass(CharacterClassFamily.Of(player))!;
        Assert.That(offer.ItemCount, Is.EqualTo(5));

        await actions.ExecuteAsync(player, 1, DailyRewardActions.ClaimOperation, today, Now, OfferKey(day)).ConfigureAwait(false);
        Assert.That(player.Inventory!.Items, Is.Empty);
        await actions.ExecuteAsync(player, 2, DailyRewardActions.ClaimOperation, today, Now, OfferKey(offer)).ConfigureAwait(false);

        Assert.That(player.Inventory.Items.Select(item => item.Definition!.Number), Is.EqualTo(Enumerable.Repeat(expectedItem, 5)));
        Assert.That(player.Account!.WCoinC, Is.EqualTo(10));
    }

    /// <summary>An ineligible class cannot claim either alternative and a sole eligible choice claims as a single item.</summary>
    [Test]
    public async Task FilteredChoiceUsesTheVisibleOfferAsync()
    {
        var (player, actions, today) = await CreateAsync().ConfigureAwait(false);
        var day = DailyRewardFeaturePlugIn.Settings(player.GameContext)!.GetDay(today)!;
        var knight = new BasicModel.CharacterClass { Number = 4 };
        var elf = new BasicModel.CharacterClass { Number = 8 };
        day.Item!.QualifiedCharacters.Add(knight);
        AddSkin(day, 0).Item!.QualifiedCharacters.Add(elf);
        day.ChooseOneItem = true;
        day.Zen = day.WCoinC = day.WCoinP = day.GoblinPoints = 0;
        Assert.That(day.ForClass(CharacterClassFamily.Of(player)), Is.Null);
        await actions.ExecuteAsync(player, 1, DailyRewardActions.ClaimOperation, today, Now).ConfigureAwait(false);
        Assert.That(player.Account!.DailyRewardClaimedDays, Is.Zero);

        player.SelectedCharacter!.CharacterClass = knight;
        var offer = day.ForClass(knight)!;
        Assert.That(offer.ItemCount, Is.EqualTo(1));
        Assert.That(offer.ChooseOneItem, Is.False);
        await actions.ExecuteAsync(player, 2, DailyRewardActions.ClaimOperation, today, Now).ConfigureAwait(false);
        Assert.That(player.Inventory!.Items.Single().Definition, Is.SameAs(day.Item));
    }

    /// <summary>A package is available only when its entire contents match the selected class.</summary>
    [Test]
    public void InvalidClassHidesWholePackage()
    {
        var elf = new BasicModel.CharacterClass { Number = 8 };
        var knight = new BasicModel.CharacterClass { Number = 4 };
        var day = new DailyRewardDay { ChooseOneItem = true };
        var wings = AddSkin(day, 0);
        wings.ClassFamily = elf;
        wings.PackageName = "Elf kit";
        AddSkin(day, 0).PackageName = wings.PackageName;
        var standalone = AddSkin(day, 0);

        Assert.That(day.ForClass(knight)!.GetItems().Single(), Is.SameAs(standalone));
        Assert.That(day.ForClass(elf)!.GetChoices().Select(choice => choice.Length), Is.EqualTo(new[] { 2, 1 }));
    }

    private static uint OfferKey(DailyRewardDay reward) => reward.GetOfferKey(DailyRewardCalendar.Today(Now).Month);

    private static DailyRewardItem AddSkin(DailyRewardDay reward, int hours)
    {
        var definition = new BasicModel.ItemDefinition { Group = 12, Number = 320, Width = 1, Height = 1, Durability = 1, Name = "Skin" };
        definition.ItemSlot = new BasicModel.ItemSlotType { ItemSlots = { 247 } };
        var entry = new DailyRewardItem { Item = definition, ItemDurationHours = hours };
        reward.Items.Add(entry);
        return entry;
    }

    private static async Task<(Player Player, DailyRewardActions Actions, byte Today)> CreateAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        player.Money = 0;
        var definition = new BasicModel.ItemDefinition { Group = 14, Number = 13, Width = 1, Height = 1, Durability = 1, MaximumItemLevel = 15, Name = "Jewel of Bless" };
        player.GameContext.Configuration.Items.Add(definition);
        var today = (byte)DailyRewardCalendar.Today(Now).Day;
        var settings = new DailyRewardSettings();
        var reward = settings.Days.Single(day => day.Day == today);
        reward.Zen = 1000;
        reward.WCoinC = 10;
        reward.WCoinP = 20;
        reward.GoblinPoints = 30;
        reward.Item = definition;
        reward.ItemLevel = 3;
        player.GameContext.FeaturePlugIns.AddPlugIn(new DailyRewardFeaturePlugIn { Configuration = settings }, true);
        return (player, new DailyRewardActions(), today);
    }
}
