// <copyright file="SkinShopSettings.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Cosmetics;

using MUnique.OpenMU.DataModel.Configuration.Items;

/// <summary>Category defaults and individual skin availability and WCoinC prices.</summary>
public sealed class SkinShopSettings
{
    /// <summary>Gets or sets the price of a full armor set skin.</summary>
    [Range(0, int.MaxValue)]
    public int ArmorPrice { get; set; } = 100;

    /// <summary>Gets or sets the price of a weapon skin.</summary>
    [Range(0, int.MaxValue)]
    public int WeaponPrice { get; set; } = 100;

    /// <summary>Gets or sets the price of a shield skin.</summary>
    [Range(0, int.MaxValue)]
    public int ShieldPrice { get; set; } = 100;

    /// <summary>Gets or sets the price of a wing or cape skin.</summary>
    [Range(0, int.MaxValue)]
    public int WingPrice { get; set; } = 100;

    /// <summary>Gets or sets the price of a pet skin.</summary>
    [Range(0, int.MaxValue)]
    public int PetPrice { get; set; } = 100;

    /// <summary>Gets or sets the price of a standalone Fenrir mount.</summary>
    [Range(0, int.MaxValue)]
    public int MountPrice { get; set; } = 100;

    /// <summary>Gets or sets the Goblin Points price of a full armor set skin. Zero means WCoinC only.</summary>
    [Range(0, int.MaxValue)]
    public int GoblinArmorPrice { get; set; }

    /// <summary>Gets or sets the Goblin Points price of a weapon skin. Zero means WCoinC only.</summary>
    [Range(0, int.MaxValue)]
    public int GoblinWeaponPrice { get; set; }

    /// <summary>Gets or sets the Goblin Points price of a shield skin. Zero means WCoinC only.</summary>
    [Range(0, int.MaxValue)]
    public int GoblinShieldPrice { get; set; }

    /// <summary>Gets or sets the Goblin Points price of a wing or cape skin. Zero means WCoinC only.</summary>
    [Range(0, int.MaxValue)]
    public int GoblinWingPrice { get; set; }

    /// <summary>Gets or sets the Goblin Points price of a pet skin. Zero means WCoinC only.</summary>
    [Range(0, int.MaxValue)]
    public int GoblinPetPrice { get; set; }

    /// <summary>Gets or sets the Goblin Points price of a standalone Fenrir mount. Zero means WCoinC only.</summary>
    [Range(0, int.MaxValue)]
    public int GoblinMountPrice { get; set; }

    /// <summary>Gets or sets the Goblin Points price of a one-day rental for every enabled skin. Zero disables this duration.</summary>
    [Range(0, int.MaxValue)]
    public int RentalOneDayPrice { get; set; }

    /// <summary>Gets or sets the Goblin Points price of a three-day rental for every enabled skin. Zero disables this duration.</summary>
    [Range(0, int.MaxValue)]
    public int RentalThreeDaysPrice { get; set; }

    /// <summary>Gets or sets the Goblin Points price of a seven-day rental for every enabled skin. Zero disables this duration.</summary>
    [Range(0, int.MaxValue)]
    public int RentalSevenDaysPrice { get; set; }

    /// <summary>Gets or sets categories which are preview only.</summary>
    public HashSet<SkinShopCategory> DisabledCategories { get; set; } = [];

    /// <summary>Gets or sets individual skin prices, keyed by group times 512 plus item number.</summary>
    public Dictionary<int, SkinShopItemSettings> Items { get; set; } = [];

    /// <summary>Gets the category of a cosmetic definition.</summary>
    /// <param name="definition">The skin definition.</param>
    /// <returns>The category shown in the client.</returns>
    public static SkinShopCategory Category(ItemDefinition definition)
        => FenrirMountRules.IsCustom(definition) ? SkinShopCategory.Mounts : definition.Group switch
        {
            8 => SkinShopCategory.Sets,
            6 => SkinShopCategory.Shields,
            12 => SkinShopCategory.Wings,
            13 => SkinShopCategory.Pets,
            _ => SkinShopCategory.Weapons,
        };

    /// <summary>Checks whether an item is a full cosmetic armor set that supports skin auras.</summary>
    /// <param name="definition">The item definition.</param>
    /// <returns>Whether the item is a custom set in the armor skin slot.</returns>
    public static bool IsFullSet(ItemDefinition definition)
        => Category(definition) == SkinShopCategory.Sets
            && CosmeticArmorRules.GetSlot(definition) == CosmeticArmorRules.FirstSlot + 1;

    /// <summary>Gets selected visual effects independently of sale availability or ownership.</summary>
    /// <param name="definitions">The configured item definitions.</param>
    /// <returns>The item types which display the excellent effect.</returns>
    public IEnumerable<int> ExcellentEffectItems(IEnumerable<ItemDefinition> definitions)
        => definitions.Where(FenrirMountRules.IsShopItem)
            .Select(definition => (definition.Group * 512) + definition.Number)
            .Where(type => this.Items?.TryGetValue(type, out var item) == true && item is { ExcellentEffect: true });

    /// <summary>Gets the explicitly configured visual aura colors for full sets.</summary>
    /// <param name="definitions">The configured item definitions.</param>
    /// <returns>Item types paired with their client palette values.</returns>
    public IEnumerable<int[]> AuraColors(IEnumerable<ItemDefinition> definitions)
    {
        foreach (var (type, item) in this.ConfiguredSets(definitions))
        {
            if (item.AuraColor != SkinAuraColor.Default && Enum.IsDefined(item.AuraColor))
            {
                yield return [type, (int)item.AuraColor];
            }
        }
    }

    /// <summary>Gets full custom sets with Aura 2, independently of the original aura and sale settings.</summary>
    /// <param name="definitions">The configured item definitions.</param>
    /// <returns>The item types which display the golden aura.</returns>
    public IEnumerable<int> GoldenAuraItems(IEnumerable<ItemDefinition> definitions)
        => this.ConfiguredSets(definitions).Where(set => set.Item.GoldenAura).Select(set => set.Type);

    /// <summary>Gets the configured default price for a category.</summary>
    /// <param name="category">The skin category.</param>
    /// <returns>The category price, or zero if unknown.</returns>
    public int DefaultPrice(SkinShopCategory category) => category switch
    {
        SkinShopCategory.Sets => this.ArmorPrice,
        SkinShopCategory.Shields => this.ShieldPrice,
        SkinShopCategory.Wings => this.WingPrice,
        SkinShopCategory.Pets => this.PetPrice,
        SkinShopCategory.Mounts => this.MountPrice,
        SkinShopCategory.Weapons => this.WeaponPrice,
        _ => 0,
    };

    /// <summary>Gets the configured default Goblin Points price for a category.</summary>
    /// <param name="category">The skin category.</param>
    /// <returns>The category price, or zero if it's sold for WCoinC only.</returns>
    public int DefaultGoblinPrice(SkinShopCategory category) => category switch
    {
        SkinShopCategory.Sets => this.GoblinArmorPrice,
        SkinShopCategory.Shields => this.GoblinShieldPrice,
        SkinShopCategory.Wings => this.GoblinWingPrice,
        SkinShopCategory.Pets => this.GoblinPetPrice,
        SkinShopCategory.Mounts => this.GoblinMountPrice,
        SkinShopCategory.Weapons => this.GoblinWeaponPrice,
        _ => 0,
    };

    /// <summary>Gets the Goblin Points sale price; disabled skins and categories, and skins sold for WCoinC only, return zero.</summary>
    /// <param name="definition">The skin definition.</param>
    /// <returns>The authoritative Goblin Points price.</returns>
    public int GoblinPrice(ItemDefinition definition)
    {
        var category = Category(definition);
        if (this.DisabledCategories?.Contains(category) == true)
        {
            return 0;
        }

        if (this.Items?.TryGetValue((definition.Group * 512) + definition.Number, out var item) == true)
        {
            return item is { Enabled: true, GoblinPrice: > 0 } ? item.GoblinPrice : 0;
        }

        return Math.Max(0, this.DefaultGoblinPrice(category));
    }

    /// <summary>Gets the sale price; disabled skins and categories return zero.</summary>
    /// <param name="definition">The skin definition.</param>
    /// <returns>The authoritative WCoinC price.</returns>
    public int Price(ItemDefinition definition)
    {
        var category = Category(definition);
        var defaultPrice = this.DefaultPrice(category);
        if (defaultPrice <= 0 || this.DisabledCategories?.Contains(category) == true)
        {
            return 0;
        }

        if (this.Items?.TryGetValue((definition.Group * 512) + definition.Number, out var item) == true)
        {
            return item is { Enabled: true, Price: > 0 } ? item.Price : 0;
        }

        return defaultPrice;
    }

    /// <summary>Gets the configured rental price, respecting individual and category availability.</summary>
    /// <param name="definition">The requested skin.</param>
    /// <param name="days">One, three, or seven days.</param>
    /// <returns>The Goblin Points price, or zero when unavailable.</returns>
    public int RentalPrice(ItemDefinition definition, int days)
    {
        SkinShopItemSettings? item = null;
        if (this.DisabledCategories?.Contains(Category(definition)) == true
            || (this.Items?.TryGetValue((definition.Group * 512) + definition.Number, out item) == true && item is not { Enabled: true }))
        {
            return 0;
        }

        return Math.Max(0, days switch
        {
            1 => item?.RentalOneDayPrice ?? this.RentalOneDayPrice,
            3 => item?.RentalThreeDaysPrice ?? this.RentalThreeDaysPrice,
            7 => item?.RentalSevenDaysPrice ?? this.RentalSevenDaysPrice,
            _ => 0,
        });
    }

    private IEnumerable<(int Type, SkinShopItemSettings Item)> ConfiguredSets(IEnumerable<ItemDefinition> definitions)
    {
        foreach (var definition in definitions.Where(IsFullSet))
        {
            var type = (definition.Group * 512) + definition.Number;
            if (this.Items?.TryGetValue(type, out var item) == true && item is not null)
            {
                yield return (type, item);
            }
        }
    }
}
