// <copyright file="PlayerDeathMailPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Globalization;
using System.Runtime.InteropServices;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sends a system letter to a player killed by another player.
/// </summary>
[PlugIn]
[Display(Name = nameof(Name), Description = nameof(Description), ResourceType = typeof(PlayerDeathMailPlugIn))]
[Guid("6bb75748-2c4c-41b9-85a5-73f842615a83")]
public sealed class PlayerDeathMailPlugIn : IAttackableGotKilledPlugIn
{
    /// <summary>Gets the localized plugin name.</summary>
    public static string Name => PlugInResources.ResourceManager.GetString("PlayerDeathMailPlugIn_Name", CultureInfo.CurrentUICulture) ?? string.Empty;

    /// <summary>Gets the localized plugin description.</summary>
    public static string Description => PlugInResources.ResourceManager.GetString("PlayerDeathMailPlugIn_Description", CultureInfo.CurrentUICulture) ?? string.Empty;

    /// <inheritdoc />
    public async ValueTask AttackableGotKilledAsync(IAttackable killed, IAttacker? killer)
    {
        if (killed is not Player { Account: { IsBot: false, IsTemplate: false }, SelectedCharacter: { } victimCharacter } victim
            || killer.GetControllingPlayer() is not { Account: { IsBot: false, IsTemplate: false }, SelectedCharacter: { } killerCharacter } player
            || victim == player)
        {
            return;
        }

        try
        {
            using var context = victim.GameContext.PersistenceContextProvider.CreateNewPlayerContext(victim.GameContext.Configuration);
            var header = context.CreateNew<LetterHeader>();
            header.SenderName = victim.GetLocalizedMessage("PlayerKilledMailSender");
            header.ReceiverName = victimCharacter.Name;
            header.Subject = victim.GetLocalizedMessage("PlayerKilledMailSubject");
            header.LetterDate = DateTime.UtcNow;
            var body = context.CreateNew<LetterBody>();
            body.Header = header;
            body.Message = victim.GetLocalizedMessage("PlayerKilledMailBody", killerCharacter.Name);
            body.SenderAppearance = context.CreateNew<AppearanceData>();
            body.SenderAppearance.CharacterClass = killerCharacter.CharacterClass;
            if (!await context.CanSaveLetterAsync(header).ConfigureAwait(false)
                || !await context.SaveChangesAsync().ConfigureAwait(false))
            {
                victim.Logger.LogError("Could not save the death notification for {Player}.", victim);
                return;
            }

            if (victim.GameContext is IGameServerContext server)
            {
                await server.FriendServer.ForwardLetterAsync(header).ConfigureAwait(false);
            }
        }
        catch (Exception exception)
        {
            victim.Logger.LogError(exception, "Saving or forwarding the death notification failed for {Player}.", victim);
        }
    }
}
