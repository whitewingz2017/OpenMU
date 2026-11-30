// <copyright file="ItemNamePage.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Features;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Cosmetics;
using MUnique.OpenMU.GameLogic.ItemBonuses;

/// <summary>A page of display names and custom equipment classes, keyed by the client's item type.</summary>
public sealed class ItemNamePage
{
    /// <summary>The number of item types supported by the client (16 groups of 512).</summary>
    internal const int ItemTypeCount = 16 * ItemsPerGroup;

    private const int ItemsPerGroup = 512;

    // Keeps even fully escaped UTF-8 JSON comfortably within the C2 packet size.
    private const int PageSize = 64;

    // Matches the legacy client's 50-unit item name field, including its terminator.
    private const int NameLength = 49;

    /// <summary>Gets the display names in this page.</summary>
    public IReadOnlyDictionary<int, string> Names { get; init; } = new Dictionary<int, string>();

    /// <summary>Gets the qualified class masks, with the server class number as the bit index.</summary>
    public IReadOnlyDictionary<int, uint> QualifiedClasses { get; init; } = new Dictionary<int, uint>();

    /// <summary>Gets the next item type to request, or zero at the end.</summary>
    public int Next { get; init; }

    /// <summary>Builds a page starting at the requested item type.</summary>
    /// <param name="definitions">The server's item definitions.</param>
    /// <param name="start">The first item type to include.</param>
    /// <returns>The page and its next cursor.</returns>
    internal static ItemNamePage Create(IEnumerable<ItemDefinition> definitions, int start)
    {
        var entries = definitions
            .Where(item => item.Group < ItemTypeCount / ItemsPerGroup && item.Number is >= 0 and < ItemsPerGroup)
            .Select(item => (Type: (item.Group * ItemsPerGroup) + item.Number, Definition: item))
            .Where(item => item.Type >= start)
            .OrderBy(item => item.Type)
            .Select(item => (item.Type, Name: DisplayName(item.Definition), Classes: ClassMask(item.Definition)))
            .Where(item => item.Name.Length > 0 || item.Classes.HasValue)
            .DistinctBy(item => item.Type)
            .Take(PageSize + 1)
            .ToArray();
        return new ItemNamePage
        {
            Names = entries.Take(PageSize).Where(item => item.Name.Length > 0).ToDictionary(item => item.Type, item => item.Name),
            QualifiedClasses = entries.Take(PageSize).Where(item => item.Classes.HasValue)
                .ToDictionary(item => item.Type, item => item.Classes!.Value),
            Next = entries.Length > PageSize ? entries[PageSize].Type : 0,
        };
    }

    private static uint? ClassMask(ItemDefinition definition)
    {
        if (definition.ItemSlot is null || !ItemBonusFeaturePlugIn.IsCustom(definition))
        {
            return null;
        }

        if (CosmeticArmorRules.GetSlot(definition) is not null && definition.QualifiedCharacters.Count == 0)
        {
            return uint.MaxValue;
        }

        uint mask = 0;
        foreach (var characterClass in CharacterClassFamily.EquipmentClasses(definition).Where(characterClass => characterClass.Number < 32))
        {
            mask |= 1u << characterClass.Number;
        }

        return mask;
    }

    private static string DisplayName(ItemDefinition definition)
    {
        var name = definition.Name.ValueInNeutralLanguage.Trim();

        // OpenMU uses semicolons for item types whose names depend on their level.
        if (name.Contains(';') || name.Any(char.IsControl))
        {
            return string.Empty;
        }

        var length = Math.Min(name.Length, NameLength);
        if (length > 0 && char.IsHighSurrogate(name[length - 1]))
        {
            length--;
        }

        return name[..length];
    }
}
