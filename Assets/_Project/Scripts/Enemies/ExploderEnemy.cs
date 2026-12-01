using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Rushes the player, flashes, detonates (Level 1: "Flatbread").
    /// Chase: runs straight at the player at MoveSpeed. When the player is within EnemyData.AttackRange it
    /// stops and lights the fuse: a red circle the size of the blast grows around it and the body flashes
    /// faster and faster for the telegraph time. Then it explodes: AttackDamage to the player if inside
    /// blastRadius, a flash and a screen shake, and it dies (counts as a kill).
    /// Killing it first stops the blast, unless explodeWhenKilled is on (then it goes off at once,
    /// with killedBlastMultiplier of the damage).
    /// </summary>
    public class ExploderEnemy : EnemyBase
    {
        [Header("Blast")]
        [SerializeField, Min(0.1f)] private float blastRadius = 2.4f;
        [SerializeField, Min(0f)] private float blastKnockback = 12f;
        [SerializeField] private bool explodeWhenKilled = false;
        [SerializeField, Range(0f, 1f)] private float killedBlastMultiplier = 0.5f;
        [SerializeField, Min(0f)] private float blastShake = 0.35f;

        [Header("Look")]
        [Tooltip("Sprite that flashes during the fuse. Empty = the first child sprite.")]
        [SerializeField] private SpriteRenderer bodySprite;
        [SerializeField] private Color fuseFlashColor = Color.white;
        [Tooltip("Flashes per second at the start and at the end of the fuse.")]
        [SerializeField] private Vector2 flashRate = new Vector2(4f, 18f);
        [SerializeField] private Sprite blastSprite;
        [SerializeField] private Color blastColor = new Color(1f, 0.75f, 0.3f, 0.8f);
        [SerializeField] private int blastSortingOrder = 20;

        private Telegraph fuseCircle;
        private Color bodyColor = Color.white;
        private bool exploded;
        private float flashPhase;

        protected override void Awake()
        {
            base.Awake();
            fuseCircle = CreateAreaTelegraph("Fuse");
            if (bodySprite == null)
                bodySprite = GetComponentInChildren<SpriteRenderer>();
            if (bodySprite != null)
                bodyColor = bodySprite.color;
        }

        protected override bool WantsToAttack(float distance) => distance <= data.AttackRange;

        protected override void OnTelegraphStart() => flashPhase = 0f;

        protected override void OnTelegraphUpdate(float progress)
        {
            fuseCircle.Progress = progress;
            fuseCircle.ShowArea(Position, blastRadius * Mathf.Lerp(0.4f, 1f, progress));
            if (bodySprite == null)
                return;
            flashPhase += Time.deltaTime * Mathf.Lerp(flashRate.x, flashRate.y, progress);
            bodySprite.color = Mathf.Repeat(flashPhase, 1f) < 0.5f ? fuseFlashColor : bodyColor;
        }

        protected override void OnTelegraphEnd()
        {
            fuseCircle.Hide();
            if (bodySprite != null)
                bodySprite.color = bodyColor;
        }

        protected override void OnAttackStart()
        {
            Explode(1f);
            Health.Kill(gameObject);
        }

        protected override void OnDeath(DamageInfo killingBlow)
        {
            if (!exploded && explodeWhenKilled)
                Explode(killedBlastMultiplier);
        }

        private void Explode(float damageMultiplier)
        {
            if (exploded)
                return;
            exploded = true;
            // Explosions aren't stopped by walls (on purpose).
            DamagePlayerInRadius(Position, blastRadius, data.AttackDamage * damageMultiplier, blastKnockback, throughWalls: true);
            BlastEffect.Spawn(blastSprite, blastColor, Position, blastRadius, 0.3f, blastSortingOrder);
            ScreenShake.Shake(blastShake, 0.25f);
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = new Color(1f, 0.6f, 0f);
            Gizmos.DrawWireSphere(transform.position, blastRadius);
        }
    }
}
