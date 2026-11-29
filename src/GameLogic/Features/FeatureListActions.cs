// <copyright file="FeatureListActions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Features;

using MUnique.OpenMU.GameLogic.Views;

/// <summary>Answers the custom client's question which of its features are active.</summary>
public sealed class FeatureListActions
{
    /// <summary>Sends the features.</summary>
    /// <param name="player">The player.</param>
    /// <param name="requestId">The request identifier which the answer carries.</param>
    /// <param name="itemNameStart">The first item type to include, when the client requests names.</param>
    /// <returns>The completion.</returns>
    public ValueTask ExecuteAsync(Player player, uint requestId, int? itemNameStart = null)
    {
        var answer = new FeatureListAnswer
        {
            RequestId = requestId,
            Features = FeatureList.Create(player.GameContext),
            ItemAttributesRevision = ItemBonuses.ItemBonusActions.Revision(player.GameContext),
            ItemNames = itemNameStart is >= 0 and < ItemNamePage.ItemTypeCount && player.SelectedCharacter is not null
                && player.PlayerState.CurrentState.IsLoggedIn()
                ? ItemNamePage.Create(player.GameContext.Configuration.Items, itemNameStart.Value)
                : null,
        };
        return player.InvokeViewPlugInAsync<IFeatureListView>(view => view.ShowAsync(answer));
    }
}
