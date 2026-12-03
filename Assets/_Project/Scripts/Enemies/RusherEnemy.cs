using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Runs at the player, crouches, then lunges (Level 1: "Mild-strom Brawler").
    /// Telegraph: the body squashes down (crouch) and a red line shows the lunge path; the direction
    /// locks partway through. Attack: dashes lungeDistance along the line at lungeSpeed and hits the
    /// player once on contact for AttackDamage. Stops early on a wall. Recovers a little longer after.
    /// </summary>
    public class RusherEnemy : EnemyBase
    {
        [Header("Lunge")]
        [SerializeField, Min(0f)] private float lungeDistance = 5f;
        [SerializeField, Min(0.1f)] private float lungeSpeed = 16f;
        [SerializeField, Min(0f)] private float lungeKnockback = 8f;
        [Tooltip("Hit radius around the body centre during the lunge. Must be more than the two colliders' radii added together.")]
        [SerializeField, Min(0.1f)] private float hitRadius = 1.3f;
        [Tooltip("Fraction of the telegraph during which the lunge follows the player before it locks.")]
        [SerializeField, Range(0f, 1f)] private float trackFraction = 0.6f;
        [SerializeField, Min(0.01f)] private float pathLineWidth = 0.6f;

        [Header("Crouch look")]
        [Tooltip("Sprite squashed during the crouch. Empty = the first child sprite.")]
        [SerializeField] private Transform crouchVisual;
        [SerializeField] private Vector2 crouchScale = new Vector2(1.25f, 0.65f);
        [Tooltip("Turn the crouch sprite to face the lunge (good for shapes). Off for upright character art: it just " +
                 "squashes, and the red lunge line shows the direction.")]
        [SerializeField] private bool turnToLunge = true;

        private Telegraph pathLine;
        private Vector2 lungeDirection = Vector2.right;
        private Vector2 lungeStart;
        private float lungeEndTime;
        private bool hitPlayer;
        private bool blocked;
        private Vector3 visualBaseScale = Vector3.one;

        protected override void Awake()
        {
            base.Awake();
            pathLine = CreateLineTelegraph("Lunge");
            if (crouchVisual == null)
            {
                var sprite = GetComponentInChildren<SpriteRenderer>();
                crouchVisual = sprite != null && sprite.transform != transform ? sprite.transform : null;
            }
            if (crouchVisual != null)
                visualBaseScale = crouchVisual.localScale;
        }

        protected override bool WantsToAttack(float distance) =>
            distance <= Mathf.Min(data.AttackRange, lungeDistance) && HasLineOfSight();

        protected override void OnTelegraphStart()
        {
            lungeDirection = DirectionToTarget != Vector2.zero ? DirectionToTarget : lungeDirection;
            SetCrouch(true);
        }

        protected override void OnTelegraphUpdate(float progress)
        {
            if (progress < trackFraction && HasTarget && DirectionToTarget != Vector2.zero)
                lungeDirection = DirectionToTarget;
            pathLine.Progress = progress;
            pathLine.ShowLine(Position, Position + lungeDirection * lungeDistance, pathLineWidth);
            if (crouchVisual != null && turnToLunge)
                crouchVisual.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(lungeDirection.y, lungeDirection.x) * Mathf.Rad2Deg);
        }

        protected override void OnTelegraphEnd()
        {
            pathLine.Hide();
            SetCrouch(false);
        }

        protected override void OnAttackStart()
        {
            lungeStart = Position;
            hitPlayer = false;
            blocked = false;
            // Safety cap, e.g. when pushing against the player instead of moving.
            lungeEndTime = Time.time + lungeDistance / lungeSpeed * 1.5f;
        }

        protected override Vector2 AttackVelocity() => blocked ? Vector2.zero : lungeDirection * lungeSpeed;

        protected override bool AttackUpdate()
        {
            if (!hitPlayer && DamagePlayerInRadius(Position, hitRadius, data.AttackDamage, lungeKnockback))
                hitPlayer = true;
            return blocked || Time.time >= lungeEndTime || Vector2.Distance(lungeStart, Position) >= lungeDistance;
        }

        protected override void OnAttackEnd()
        {
            if (crouchVisual != null)
                crouchVisual.rotation = Quaternion.identity;
        }

        protected override float RecoverDuration => base.RecoverDuration * 1.5f;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            // A wall (anything solid we can't damage) ends the lunge.
            if (CurrentState == State.Attack && !collision.collider.isTrigger &&
                collision.collider.GetComponentInParent<IDamageable>() == null)
                blocked = true;
        }

        private void SetCrouch(bool crouched)
        {
            if (crouchVisual == null)
                return;
            crouchVisual.localScale = crouched
                ? new Vector3(visualBaseScale.x * crouchScale.x, visualBaseScale.y * crouchScale.y, visualBaseScale.z)
                : visualBaseScale;
        }
    }
}
