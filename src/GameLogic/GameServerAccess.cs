// <copyright file="GameServerAccess.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

/// <summary>
/// Checks the account requirements for entering a game channel.
/// </summary>
public static class GameServerAccess
{
    /// <summary>
    /// Determines whether the channel's access mode permits entry.
    /// </summary>
    /// <param name="mode">The channel's access mode.</param>
    /// <param name="account">The account attempting to enter.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>Whether the account meets the channel's requirements.</returns>
    public static bool AllowsEntry(this GameServerAccessMode mode, Account? account, DateTime utcNow)
        => mode switch
        {
            GameServerAccessMode.Public => true,
            GameServerAccessMode.GameMasterOnly => account?.State is AccountState.GameMaster or AccountState.GameMasterInvisible,
            GameServerAccessMode.GoldOnly => account is { State: not (AccountState.Banned or AccountState.TemporarilyBanned), VipExpiresAtUtc: { } expires } && expires > utcNow,
            _ => false,
        };
}
