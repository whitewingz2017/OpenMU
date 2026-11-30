// <copyright file="ItemNamePageTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text.Json;
using MUnique.OpenMU.GameLogic.Features;
using MUnique.OpenMU.GameServer.RemoteView;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>Checks the item-name pages sent to the game client.</summary>
[TestFixture]
public class ItemNamePageTests
{
    /// <summary>The next page includes the first unseen item, using the current configured name.</summary>
    [Test]
    public async Task SendsConfiguredNameAfterPageBoundaryAsync()
    {
        const int armorType = (8 * 512) + 44;
        var armor = new BasicModel.ItemDefinition { Group = 8, Number = 44, Name = "Eternal Wing Armor" };
        var variants = new BasicModel.ItemDefinition { Group = 8, Number = 45, Name = "One;Two" };
        var items = Enumerable.Range(0, 64).Select(number => new BasicModel.ItemDefinition { Number = (short)number, Name = "Test" })
            .Concat([armor, variants]).Reverse().ToArray();
        var first = ItemNamePage.Create(items, 0);
        Assert.That(first.Names, Has.Count.EqualTo(64));
        Assert.That(first.Next, Is.EqualTo(armorType));

        armor.Name = "Goku (Super Saiyan)||de=Alter Name";
        var second = ItemNamePage.Create(items, first.Next);
        Assert.That(second.Next, Is.Zero);
        Assert.That(second.Names, Has.Count.EqualTo(1));

        var (player, output) = CastleSiegeRemoteViewTestHelper.CreatePlayer();
        using (output)
        {
            await new FeatureListView(player).ShowAsync(new FeatureListAnswer { RequestId = 3, ItemNames = second }).ConfigureAwait(false);
            using var json = JsonDocument.Parse(output.ToArray().AsMemory(5));
            var page = json.RootElement.GetProperty("ItemNames");
            Assert.That(page.GetProperty("Names").GetProperty("4140").GetString(), Is.EqualTo("Goku (Super Saiyan)"));
        }
    }

    /// <summary>Names fit the client's name field without splitting a Unicode character.</summary>
    [Test]
    public void PreservesUnicodeAtTheNameLimit()
    {
        var prefix = new string('a', 48);
        var item = new BasicModel.ItemDefinition { Name = prefix + "\U0001F525" };
        Assert.That(ItemNamePage.Create([item], 0).Names[0], Is.EqualTo(prefix));
    }

    /// <summary>Eligible promotions are sent even when the item name is level-dependent.</summary>
    /// <param name="includeDarkKnight">Whether eligibility starts at Dark Knight or Blade Knight.</param>
    [TestCase(true)]
    [TestCase(false)]
    public void SendsConfiguredClassesAndPromotions(bool includeDarkKnight)
    {
        var bladeMaster = new BasicModel.CharacterClass { Number = 7 };
        var bladeKnight = new BasicModel.CharacterClass { Number = 6, NextGenerationClass = bladeMaster };
        var darkKnight = new BasicModel.CharacterClass { Number = 4, NextGenerationClass = bladeKnight };
        var lordEmperor = new BasicModel.CharacterClass { Number = 17 };
        var darkLord = new BasicModel.CharacterClass { Number = 16, NextGenerationClass = lordEmperor };
        var slot = new BasicModel.ItemSlotType();
        slot.ItemSlots.Add(241);
        var armor = new BasicModel.ItemDefinition { Group = 8, Number = 32, ItemSlot = slot, Name = "Low;High" };
        armor.QualifiedCharacters.Add(includeDarkKnight ? darkKnight : bladeKnight);
        armor.QualifiedCharacters.Add(darkLord);
        var page = ItemNamePage.Create([armor], 0);

        var expected = (1u << bladeKnight.Number) | (1u << bladeMaster.Number) | (1u << darkLord.Number) | (1u << lordEmperor.Number);
        if (includeDarkKnight)
        {
            expected |= 1u << darkKnight.Number;
        }

        Assert.That(page.Names, Is.Empty);
        Assert.That(page.QualifiedClasses[(8 * 512) + 32], Is.EqualTo(expected));
    }
}
