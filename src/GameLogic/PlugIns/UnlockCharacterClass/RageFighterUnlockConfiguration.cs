// <copyright file="RageFighterUnlockConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.UnlockCharacterClass;

/// <summary>
/// Configures the level requirement to create a Rage Fighter.
/// </summary>
public class RageFighterUnlockConfiguration
{
    /// <summary>
    /// The default normal level required on an existing character, corresponding to the Season 6 cap.
    /// </summary>
    internal const int DefaultMinimumLevel = 400;

    /// <summary>
    /// Gets or sets the minimum normal level that a character on the account must have.
    /// </summary>
    [Range(1, ushort.MaxValue)]
    public int MinimumLevel { get; set; } = DefaultMinimumLevel;
}
