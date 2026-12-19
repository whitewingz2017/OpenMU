// <copyright file="TelegraphedAreaMonsterIntelligence.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.NPC;

using System.Threading;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// A monster intelligence which warns players at the target position before hitting a circular area.
/// </summary>
/// <remarks>
/// The 900 millisecond warning and impact time is shared with the Eclipse Phoenix client effect. The damaging radius
/// is half the monster's attack range, in map tiles, so the normal attack range can still position the monster.
/// Clients can render the warning and impact by recognizing <see cref="AnimationSkillNumber"/>.
/// </remarks>
public sealed class TelegraphedAreaMonsterIntelligence : BasicMonsterIntelligence
{
    /// <summary>
    /// The time players have to leave the marked area before the attack lands.
    /// </summary>
    public const int CastDurationMilliseconds = 900;

    /// <summary>
    /// The skill number sent with the cast animation for clients that render this attack.
    /// </summary>
    public const short AnimationSkillNumber = 50;

    private int _isCasting;

    /// <inheritdoc />
    protected override ValueTask<bool> CanAttackAsync() => ValueTask.FromResult(Volatile.Read(ref this._isCasting) == 0);

    /// <inheritdoc />
    protected override async ValueTask AttackAsync(IAttackable target)
    {
        if (Interlocked.Exchange(ref this._isCasting, 1) != 0)
        {
            return;
        }

        try
        {
            var monster = this.Monster;
            if (monster.Definition.AttackSkill is null)
            {
                await base.AttackAsync(target).ConfigureAwait(false);
                return;
            }

            var targetPosition = target.Position;
            await monster.ForEachWorldObserverAsync<IShowSkillAnimationPlugIn>(
                observer => observer.ShowSkillAnimationAsync(monster, target, AnimationSkillNumber, false),
                true).ConfigureAwait(false);

            var castDelay = TimeSpan.FromMilliseconds(CastDurationMilliseconds);
            await Task.Delay(castDelay).ConfigureAwait(false);
            if (!monster.IsAlive)
            {
                return;
            }

            var radius = Math.Max(1, (int)monster.Definition.AttackRange / 2);
            var targets = monster.CurrentMap.GetAttackablesInRange(targetPosition, radius)
                .OfType<Player>()
                .Where(player => player.IsActive()
                    && !player.IsAtSafezone()
                    && player is not { IsInvisible: true }
                    && player.GetDistanceTo(targetPosition) <= radius)
                .ToList();
            foreach (var player in targets)
            {
                var hitInfo = await monster.AttackTargetAsync(player).ConfigureAwait(false);
                await monster.ApplyAttackSkillEffectsAsync(player, hitInfo).ConfigureAwait(false);
            }
        }
        finally
        {
            Volatile.Write(ref this._isCasting, 0);
        }
    }
}
