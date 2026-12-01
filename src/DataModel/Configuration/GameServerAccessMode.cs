// <copyright file="GameServerAccessMode.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Determines which accounts may enter a game server.
/// </summary>
public enum GameServerAccessMode
{
    /// <summary>Any eligible account may enter.</summary>
    Public = 0,

    /// <summary>Only game master accounts may enter.</summary>
    GameMasterOnly = 1,

    /// <summary>Only accounts with active Gold Channel time may enter.</summary>
    GoldOnly = 2,
}
