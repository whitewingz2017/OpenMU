// <copyright file="EclipsePhoenix.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.Initialization.Skills;

/// <summary>
/// Adds the Eclipse Phoenix and its Icarus spawn to a Season Six configuration.
/// </summary>
internal static class EclipsePhoenix
{
    /// <summary>
    /// The monster number used by the matching MuMain monster catalog.
    /// </summary>
    internal const short Number = 670;

    private const short SpawnNumber = 670;

    /// <summary>
    /// Installs missing data without changing existing monsters or customized spawns.
    /// </summary>
    /// <param name="context">The initialization or update context.</param>
    /// <param name="configuration">The Season Six configuration.</param>
    /// <param name="map">The Icarus map.</param>
    internal static void Ensure(IContext context, GameConfiguration configuration, GameMapDefinition map)
    {
        var name = LocalizedString.FromResource(() => MonsterNames.EclipsePhoenix);
        var monster = configuration.Monsters.SingleOrDefault(m => m.Number == Number);
        var spawnId = GuidHelper.CreateGuid<MonsterSpawnArea>(map.Number, SpawnNumber);
        if (monster is not null && monster.Designation.SourceKey != name.SourceKey)
        {
            // This installation already uses the client number for a different monster.
            return;
        }

        if (monster is null)
        {
            monster = context.CreateNew<MonsterDefinition>();
            monster.Number = Number;
            monster.SetGuid(Number);
            monster.Designation = name;
            monster.MoveRange = 2;
            monster.ViewRange = 7;
            monster.AttackRange = 6;
            monster.MoveDelay = TimeSpan.FromMilliseconds(400);
            monster.AttackDelay = TimeSpan.FromMilliseconds(1800);
            monster.RespawnDelay = TimeSpan.FromMinutes(5);
            monster.Attribute = 2;
            monster.NumberOfMaximumItemDrops = 1;
            monster.AttackSkill = configuration.Skills.Single(s => s.Number == (short)SkillNumber.FireBall);
            var attributes = new Dictionary<AttributeDefinition, float>
            {
                { Stats.Level, 115 },
                { Stats.MaximumHealth, 150000 },
                { Stats.MinimumPhysBaseDmg, 1050 },
                { Stats.MaximumPhysBaseDmg, 1150 },
                { Stats.DefenseBase, 650 },
                { Stats.AttackRatePvm, 980 },
                { Stats.DefenseRatePvm, 380 },
                { Stats.PoisonResistance, 30f / 255 },
                { Stats.IceResistance, 30f / 255 },
                { Stats.WaterResistance, 35f / 255 },
                { Stats.FireResistance, 50f / 255 },
            };

            monster.AddAttributes(attributes, context, configuration);
            configuration.Monsters.Add(monster);
        }

        if (string.IsNullOrWhiteSpace(monster.IntelligenceTypeName))
        {
            monster.IntelligenceTypeName = typeof(TelegraphedAreaMonsterIntelligence).FullName;
        }

        if (map.MonsterSpawns.Any(s => s.GetId() == spawnId || s.MonsterDefinition?.Number == Number))
        {
            return;
        }

        var spawn = context.CreateNew<MonsterSpawnArea>();
        spawn.SetGuid(map.Number, SpawnNumber);
        spawn.GameMap = map;
        spawn.MonsterDefinition = monster;
        spawn.X1 = spawn.X2 = 42;
        spawn.Y1 = spawn.Y2 = 231;
        spawn.Quantity = 1;
        spawn.SpawnTrigger = SpawnTrigger.Automatic;
        spawn.Direction = Direction.Undefined;
        map.MonsterSpawns.Add(spawn);
    }
}
