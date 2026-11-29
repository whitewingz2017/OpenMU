// <copyright file="DuelBetInvitation.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DuelBetting;

/// <summary>Server settings associated with an incoming duel invitation.</summary>
/// <param name="Requester">The character who issued the challenge.</param>
/// <param name="RequesterClass">The challenger's character class.</param>
/// <param name="Public">Whether the challenger opened the duel to betting.</param>
/// <param name="Seconds">The countdown before combat.</param>
/// <param name="FirstTo">The score that wins the duel.</param>
/// <param name="OfferId">The identity required to consent to a wager.</param>
/// <param name="Wager">The WCoinC stake per fighter, for clients which only support WCoinC wagers.</param>
/// <param name="Stake">The stake per fighter in the selected currency.</param>
/// <param name="StakeCurrency">The selected currency when a stake is required.</param>
public sealed record DuelBetInvitation(string Requester, byte? RequesterClass, bool Public, int Seconds, int FirstTo,
    Guid? OfferId = null, int Wager = 0, int Stake = 0, DuelBetCurrency? StakeCurrency = null);
