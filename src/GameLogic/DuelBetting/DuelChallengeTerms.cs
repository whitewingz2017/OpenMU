// <copyright file="DuelChallengeTerms.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DuelBetting;

/// <summary>The rules proposed for one duel.</summary>
/// <param name="FirstTo">The winning score, or null for the server default.</param>
/// <param name="Seconds">The pre-combat countdown, or null for the server default.</param>
/// <param name="Amount">The stake per fighter, or zero for no stake.</param>
/// <param name="Currency">The currency of the stake.</param>
public sealed record DuelChallengeTerms(int? FirstTo, int? Seconds, int Amount, DuelBetCurrency Currency)
{
    /// <summary>Gets whether the score and countdown are supported by the custom duel setup.</summary>
    internal bool HasValidRules => (this.FirstTo is null or (>= 1 and <= 10))
        && (this.Seconds is null or 10 or 20 or 30 or 60 or 120);
}
