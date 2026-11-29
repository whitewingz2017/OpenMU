// <copyright file="PlayerMailboxTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlayerActions.Messenger;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>Checks the mailbox indices sent to the game client.</summary>
[TestFixture]
public class PlayerMailboxTests
{
    /// <summary>Deleting one letter cannot hide the next death notice or change another letter's index.</summary>
    [Test]
    public void NewDeathMailDoesNotReuseAnIndex()
    {
        var first = new BasicModel.LetterHeader { Id = Guid.NewGuid() };
        var second = new BasicModel.LetterHeader { Id = Guid.NewGuid() };
        var character = new BasicModel.Character { Letters = { first, second } };
        var mailbox = new PlayerMailbox();
        Assert.That(mailbox.List(character).Select(entry => entry.Index), Is.EqualTo(new ushort[] { 0, 1 }));
        Assert.That(mailbox.Remove(character, first), Is.EqualTo(0));

        var deathNotice = new BasicModel.LetterHeader { Id = Guid.NewGuid(), Subject = "Player death notification" };
        Assert.That(mailbox.Add(character, deathNotice), Is.EqualTo(2));
        Assert.That(mailbox.Add(character, deathNotice), Is.Null);
        Assert.That(mailbox.Find(character, 0), Is.Null);
        Assert.That(mailbox.Find(character, 1), Is.SameAs(second));
        Assert.That(mailbox.Find(character, 2), Is.SameAs(deathNotice));
        Assert.That(mailbox.List(character).Select(entry => entry.Index), Is.EqualTo(new ushort[] { 1, 2 }));
    }
}
