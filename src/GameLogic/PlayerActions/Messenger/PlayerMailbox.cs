// <copyright file="PlayerMailbox.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Messenger;

using MUnique.OpenMU.Interfaces;
using Character = MUnique.OpenMU.DataModel.Entities.Character;

/// <summary>Keeps letter indices stable for one character session.</summary>
public sealed class PlayerMailbox
{
    private readonly object _sync = new();
    private readonly Dictionary<Guid, ushort> _indices = new();
    private readonly List<Guid> _letterIds = new();
    private Character? _character;

    /// <summary>Gets the visible letter at the supplied client index.</summary>
    /// <param name="character">The selected character.</param>
    /// <param name="index">The client index.</param>
    /// <returns>The visible letter, if any.</returns>
    public LetterHeader? Find(Character character, ushort index)
    {
        lock (this._sync)
        {
            this.Initialize(character);
            return index < this._letterIds.Count
                ? character.Letters.FirstOrDefault(letter => letter.Id == this._letterIds[index])
                : null;
        }
    }

    /// <summary>Gets an existing client index for a letter identifier.</summary>
    /// <param name="character">The selected character.</param>
    /// <param name="id">The letter identifier.</param>
    /// <returns>The client index, if assigned.</returns>
    public ushort? IndexOf(Character character, Guid id)
    {
        lock (this._sync)
        {
            this.Initialize(character);
            return this._indices.TryGetValue(id, out var index) ? index : null;
        }
    }

    /// <summary>Adds a newly delivered letter and reserves its client index.</summary>
    /// <param name="character">The selected character.</param>
    /// <param name="letter">The letter loaded in the player's context.</param>
    /// <returns>The new client index, if the letter can be announced.</returns>
    public ushort? Add(Character character, LetterHeader letter)
    {
        lock (this._sync)
        {
            this.Initialize(character);
            if (this._indices.ContainsKey(letter.Id) || this._letterIds.Count > ushort.MaxValue)
            {
                return null;
            }

            if (!character.Letters.Any(existing => existing.Id == letter.Id))
            {
                character.Letters.Add(letter);
            }

            return this.ReserveIndex(letter.Id);
        }
    }

    /// <summary>Removes a letter and leaves its client index reserved until logout.</summary>
    /// <param name="character">The selected character.</param>
    /// <param name="letter">The letter to remove.</param>
    /// <returns>The former client index, if the letter was removed.</returns>
    public ushort? Remove(Character character, LetterHeader letter)
    {
        lock (this._sync)
        {
            this.Initialize(character);
            return this._indices.TryGetValue(letter.Id, out var index) && character.Letters.Remove(letter)
                ? index
                : null;
        }
    }

    /// <summary>Lists the current mailbox entries and their client indices.</summary>
    /// <param name="character">The selected character.</param>
    /// <returns>A snapshot of indexed letters.</returns>
    public IReadOnlyList<(ushort Index, LetterHeader Letter)> List(Character character)
    {
        lock (this._sync)
        {
            this.Initialize(character);
            return character.Letters.Where(letter => this._indices.ContainsKey(letter.Id))
                .Select(letter => (this._indices[letter.Id], letter)).ToArray();
        }
    }

    /// <summary>Clears the indices when the player switches characters or logs out.</summary>
    internal void Reset()
    {
        lock (this._sync)
        {
            this._character = null;
            this._indices.Clear();
            this._letterIds.Clear();
        }
    }

    private void Initialize(Character character)
    {
        if (ReferenceEquals(this._character, character))
        {
            return;
        }

        this._character = character;
        this._indices.Clear();
        this._letterIds.Clear();
        foreach (var letter in character.Letters.Take(ushort.MaxValue + 1).DistinctBy(letter => letter.Id))
        {
            this.ReserveIndex(letter.Id);
        }
    }

    private ushort ReserveIndex(Guid id)
    {
        var index = (ushort)this._letterIds.Count;
        this._letterIds.Add(id);
        this._indices.Add(id, index);
        return index;
    }
}
