using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The plainest EnemyBase: walks at the player; in range, a red circle grows around it for the
    /// telegraph time, then everything inside the circle (EnemyData.AttackRange) takes AttackDamage.
    /// Level 1 uses it as the "Junk Drone".
    /// </summary>
    public class MeleeEnemy : EnemyBase
    {
        [Tooltip("Knockback the slam gives the player.")]
        [SerializeField, Min(0f)] private float slamKnockback = 6f;

        private Telegraph area;

        protected override void Awake()
        {
            base.Awake();
            area = CreateAreaTelegraph("Slam");
        }

        protected override bool WantsToAttack(float distance) => distance <= data.AttackRange * 0.8f;

        protected override void OnTelegraphUpdate(float progress)
        {
            area.Progress = progress;
            area.ShowArea(Position, data.AttackRange * Mathf.Lerp(0.3f, 1f, progress));
        }

        protected override void OnTelegraphEnd() => area.Hide();

        protected override void OnAttackStart()
        {
            DamagePlayerInRadius(Position, data.AttackRange, data.AttackDamage, slamKnockback);
        }
    }
}
