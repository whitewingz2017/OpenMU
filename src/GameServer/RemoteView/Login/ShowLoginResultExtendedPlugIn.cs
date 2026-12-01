// <copyright file="ShowLoginResultExtendedPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameServer.RemoteView.Login;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Views.Login;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.Network.Packets.ServerToClient;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends the reason for a channel access denial to supported clients.
/// </summary>
/// <param name="player">The player logging in.</param>
[PlugIn]
[Display(Name = nameof(PlugInResources.ShowLoginResultPlugIn_Name), Description = nameof(PlugInResources.ShowLoginResultPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("1705824F-F68A-4172-A94B-5CE8838C9B73")]
[MinimumClient(106, 3, ClientLanguage.Invariant)]
public sealed class ShowLoginResultExtendedPlugIn(RemotePlayer player) : ShowLoginResultPlugIn(player)
{
    /// <inheritdoc />
    public override async ValueTask ShowLoginResultAsync(LoginResult loginResult)
    {
        if (loginResult is not (LoginResult.ChannelAccessDenied or LoginResult.VipRequired))
        {
            await base.ShowLoginResultAsync(loginResult).ConfigureAwait(false);
            return;
        }

        var reason = loginResult == LoginResult.VipRequired
            ? ChannelAccessDeniedExtended.AccessDenialReason.VipRequired
            : ChannelAccessDeniedExtended.AccessDenialReason.ChannelAccessDenied;
        await this.Player.Connection.SendChannelAccessDeniedExtendedAsync((byte)ConvertResult(loginResult), reason).ConfigureAwait(false);
    }
}
