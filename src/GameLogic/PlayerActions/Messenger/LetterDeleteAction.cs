// <copyright file="LetterDeleteAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Messenger;

using MUnique.OpenMU.GameLogic.Views.Messenger;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Action to delete a letter.
/// </summary>
public class LetterDeleteAction
{
    /// <summary>
    /// Deletes the letter.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="letter">The letter.</param>
    public async ValueTask DeleteLetterAsync(Player player, LetterHeader letter)
    {
        using var loggerScope = player.Logger.BeginScope(this.GetType());
        if (player.SelectedCharacter is not { } character)
        {
            player.Logger.LogWarning("no character selected, player {0}", player);
            return;
        }

        if (player.Mailbox.IndexOf(character, letter.Id) is null)
        {
            return;
        }

        var body = await player.PersistenceContext.GetLetterBodyByHeaderIdAsync(letter.Id).ConfigureAwait(false);
        if (body?.Attachment is not null || body?.AttachedPriceAmount > 0)
        {
            await player.ShowLocalizedBlueMessageAsync("StoreClaimFirst").ConfigureAwait(false);
            return;
        }
        if (ReferenceEquals(player.SelectedCharacter, character) && player.Mailbox.Remove(character, letter) is { } letterIndex)
        {
            await player.InvokeViewPlugInAsync<ILetterDeletedPlugIn>(p => p.LetterDeletedAsync(letterIndex)).ConfigureAwait(false);
        }
    }
}
