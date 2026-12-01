// <copyright file="ChannelAccessLoginResponseTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Login;
using MUnique.OpenMU.GameServer.RemoteView.Login;
using MUnique.OpenMU.Network.PlugIns;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the login response sent to clients which use either packet format.
/// </summary>
[TestFixture]
public class ChannelAccessLoginResponseTests
{
    /// <summary>
    /// Verifies the compatibility result and the additional denial reason sent to extended clients.
    /// </summary>
    /// <param name="season">The client version's season.</param>
    /// <param name="result">The game server's login result.</param>
    /// <param name="legacyResult">The byte read by standard clients.</param>
    /// <param name="reason">The additional reason byte, when supported.</param>
    [TestCase(6, LoginResult.ChannelAccessDenied, 7, null)]
    [TestCase(6, LoginResult.VipRequired, 11, null)]
    [TestCase(106, LoginResult.ChannelAccessDenied, 7, 1)]
    [TestCase(106, LoginResult.VipRequired, 11, 2)]
    [TestCase(106, LoginResult.AccountBlocked, 5, null)]
    public async ValueTask SendsTheExpectedLoginResponseAsync(byte season, LoginResult result, byte legacyResult, byte? reason)
    {
        var manager = new PlugInManager(null, NullLoggerFactory.Instance, null, null);
        manager.RegisterPlugIn<IViewPlugIn, ShowLoginResultPlugIn>();
        manager.RegisterPlugIn<IViewPlugIn, ShowLoginResultExtendedPlugIn>();
        var gameContext = new Mock<IGameServerContext>();
        gameContext.SetupGet(c => c.PersistenceContextProvider).Returns(new Mock<IPersistenceContextProvider>().Object);
        gameContext.SetupGet(c => c.Configuration).Returns(new GameConfiguration());
        gameContext.SetupGet(c => c.PlugInManager).Returns(manager);
        gameContext.SetupGet(c => c.LoggerFactory).Returns(NullLoggerFactory.Instance);
        var (player, output) = CastleSiegeRemoteViewTestHelper.CreatePlayer(gameContext.Object);
        player.ClientVersion = new ClientVersion(season, 3, ClientLanguage.English);

        await player.ViewPlugIns.GetPlugIn<IShowLoginResultPlugIn>()!.ShowLoginResultAsync(result).ConfigureAwait(false);

        byte[] expected = reason is { } denialReason
            ? [0xC1, 6, 0xF1, 0x01, legacyResult, denialReason]
            : [0xC1, 5, 0xF1, 0x01, legacyResult];
        Assert.That(output.ToArray(), Is.EqualTo(expected));
    }
}
