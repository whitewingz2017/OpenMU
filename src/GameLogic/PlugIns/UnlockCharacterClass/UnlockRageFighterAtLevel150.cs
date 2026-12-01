// <copyright file="UnlockRageFighterAtLevel150.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.UnlockCharacterClass;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Unlocks the Rage Fighter character class when a character reaches the configured level.
/// </summary>
[PlugIn]
[Display(Name = nameof(PlugInResources.UnlockRageFighterAtLevel150_Name), Description = nameof(PlugInResources.UnlockRageFighterAtLevel150_Description), ResourceType = typeof(PlugInResources))]
[Guid("2DFFD752-7652-4FA2-93D2-9890CA0F04F2")]
public class UnlockRageFighterAtLevel150 : UnlockCharacterAtLevelBase, ISupportCustomConfiguration<RageFighterUnlockConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <summary>
    /// The base Rage Fighter character class number.
    /// </summary>
    internal const byte RageFighterNumber = 24;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnlockRageFighterAtLevel150"/> class.
    /// </summary>
    public UnlockRageFighterAtLevel150()
        : base(RageFighterNumber, RageFighterUnlockConfiguration.DefaultMinimumLevel, "Rage Fighter")
    {
    }

    /// <inheritdoc />
    public RageFighterUnlockConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    protected override int MinimumLevel => this.Configuration?.MinimumLevel ?? RageFighterUnlockConfiguration.DefaultMinimumLevel;

    /// <summary>
    /// Checks whether the account has a character with the normal level needed to create a Rage Fighter.
    /// </summary>
    /// <param name="gameContext">The current game context.</param>
    /// <param name="account">The account creating the character.</param>
    /// <returns>Whether any character on the account meets the level requirement.</returns>
    public static bool CanCreateRageFighter(IGameContext gameContext, Account account)
    {
        var plugIn = gameContext.PlugInManager.GetActivePlugInsOf<ICharacterLevelUpPlugIn>()
            .OfType<UnlockRageFighterAtLevel150>()
            .FirstOrDefault();
        var minimumLevel = plugIn?.MinimumLevel ?? RageFighterUnlockConfiguration.DefaultMinimumLevel;
        return account.Characters.Any(character => character.Attributes.Any(attribute =>
            attribute.Definition == Stats.Level && attribute.Value >= minimumLevel));
    }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new RageFighterUnlockConfiguration();
}
