// <copyright file="AshwingTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

/// <summary>
/// Checks fresh, upgraded and already-upgraded installations.
/// </summary>
[TestFixture]
internal class AshwingTest
{
    /// <summary>
    /// Ashwing stays opt-in and receives just one spawn even after repeated updates.
    /// </summary>
    [Test]
    public async Task InstallAndRepairAsync()
    {
        var (context, config) = await TestGameConfiguration.CreateSeason6Async().ConfigureAwait(false);
        using var _ = context;
        var map = config.Maps.Single(m => m.Number == Icarus.Number);
        Assert.That(config.Monsters.Any(m => m.Number == Ashwing.Number), Is.False);
        var update = new AshwingUpdatePlugIn();
        await update.ApplyUpdateAsync(context, config).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, config).ConfigureAwait(false);
        var restored = config.Monsters.Single(m => m.Number == Ashwing.Number);
        Assert.That(restored.AttackSkill?.Number, Is.EqualTo(4));
        var spawn = map.MonsterSpawns.Single(s => s.MonsterDefinition == restored);
        Assert.That((spawn.X1, spawn.Y1, spawn.Quantity), Is.EqualTo(((byte)47, (byte)189, (short)1)));
    }
}
