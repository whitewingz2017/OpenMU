// <copyright file="EclipsePhoenixTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

/// <summary>
/// Verifies the Season Six Eclipse Phoenix encounter on fresh and upgraded servers.
/// </summary>
[TestFixture]
internal class EclipsePhoenixTest
{
    /// <summary>
    /// The optional update creates the same encounter as initialization and preserves customizations on replay.
    /// </summary>
    [Test]
    public async Task InstallAndRepairAsync()
    {
        var (context, configuration) = await TestGameConfiguration.CreateSeason6Async().ConfigureAwait(false);
        using var _ = context;
        var map = configuration.Maps.Single(m => m.Number == Icarus.Number);
        var classic = map.MonsterSpawns.Single(s => s.MonsterDefinition?.Number == 77);
        var spawn = AssertEncounter(configuration, map);
        var monster = configuration.Monsters.Single(m => m.Number == EclipsePhoenix.Number);
        map.MonsterSpawns.Remove(spawn);
        configuration.Monsters.Remove(monster);
        await context.DeleteAsync(spawn).ConfigureAwait(false);
        await context.DeleteAsync(monster).ConfigureAwait(false);

        var update = new EclipsePhoenixUpdatePlugIn();
        Assert.That(update.IsMandatory, Is.False);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        var restored = AssertEncounter(configuration, map);
        restored.X1 = restored.X2 = 41;
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        Assert.That(configuration.Monsters.Single(m => m.Number == EclipsePhoenix.Number), Is.SameAs(restored.MonsterDefinition));
        Assert.That(map.MonsterSpawns.Single(s => s.MonsterDefinition == restored.MonsterDefinition), Is.SameAs(restored));
        Assert.That(restored.X1, Is.EqualTo(41));
        Assert.That(map.MonsterSpawns.Single(s => s.MonsterDefinition?.Number == 77), Is.SameAs(classic));
        Assert.That(configuration.Monsters.Any(m => m.Number == Ashwing.Number), Is.False);
    }

    /// <summary>
    /// A custom monster using the same number must never be spawned as Eclipse Phoenix.
    /// </summary>
    [Test]
    public async Task PreservesConflictingMonsterAsync()
    {
        var (context, configuration) = await TestGameConfiguration.CreateSeason6Async().ConfigureAwait(false);
        using var _ = context;
        var map = configuration.Maps.Single(m => m.Number == Icarus.Number);
        var monster = configuration.Monsters.Single(m => m.Number == EclipsePhoenix.Number);
        var spawn = map.MonsterSpawns.Single(s => s.MonsterDefinition == monster);
        map.MonsterSpawns.Remove(spawn);
        await context.DeleteAsync(spawn).ConfigureAwait(false);
        monster.Designation = "Custom monster";

        await new EclipsePhoenixUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        Assert.That(configuration.Monsters.Single(m => m.Number == EclipsePhoenix.Number).Designation.ValueInNeutralLanguage, Is.EqualTo("Custom monster"));
        Assert.That(map.MonsterSpawns.Any(s => s.MonsterDefinition == monster), Is.False);
    }

    /// <summary>
    /// The optional update enables the telegraphed attack on a Phoenix already present in an existing configuration.
    /// </summary>
    [Test]
    public async Task EnablesGroundAttackOnExistingPhoenixAsync()
    {
        var (context, configuration) = await TestGameConfiguration.CreateSeason6Async().ConfigureAwait(false);
        using var _ = context;
        var map = configuration.Maps.Single(m => m.Number == Icarus.Number);
        var monster = configuration.Monsters.Single(m => m.Number == EclipsePhoenix.Number);
        var spawn = map.MonsterSpawns.Single(s => s.MonsterDefinition == monster);
        monster.IntelligenceTypeName = null;

        var update = new EclipsePhoenixTelegraphUpdatePlugIn();
        Assert.That(update.IsMandatory, Is.False);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        Assert.That(monster.IntelligenceTypeName, Is.EqualTo(typeof(TelegraphedAreaMonsterIntelligence).FullName));
        Assert.That(map.MonsterSpawns.Single(s => s.MonsterDefinition == monster), Is.SameAs(spawn));

        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        Assert.That(map.MonsterSpawns.Single(s => s.MonsterDefinition == monster), Is.SameAs(spawn));
    }

    private static MonsterSpawnArea AssertEncounter(GameConfiguration configuration, GameMapDefinition map)
    {
        var monster = configuration.Monsters.Single(m => m.Number == 670);
        var spawn = map.MonsterSpawns.Single(s => s.MonsterDefinition == monster);
        var terrain = new GameMapTerrain(map);
        Assert.That(monster.Designation.ValueInNeutralLanguage, Is.EqualTo("Eclipse Phoenix"));
        Assert.That(monster[Stats.Level], Is.EqualTo(115));
        Assert.That(monster[Stats.MaximumHealth], Is.EqualTo(150000));
        Assert.That(monster.AttackSkill?.Number, Is.EqualTo((short)SkillNumber.FireBall));
        Assert.That(monster.IntelligenceTypeName, Is.EqualTo(typeof(TelegraphedAreaMonsterIntelligence).FullName));
        Assert.That(monster.RespawnDelay, Is.EqualTo(TimeSpan.FromMinutes(5)));
        Assert.That((spawn.X1, spawn.Y1, spawn.X2, spawn.Y2), Is.EqualTo(((byte)42, (byte)231, (byte)42, (byte)231)));
        Assert.That(spawn.Quantity, Is.EqualTo(1));
        Assert.That(spawn.SpawnTrigger, Is.EqualTo(SpawnTrigger.Automatic));
        Assert.That(terrain.WalkMap[spawn.X1, spawn.Y1], Is.True);
        Assert.That(terrain.SafezoneMap[spawn.X1, spawn.Y1], Is.False);
        return spawn;
    }
}
