using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Pushes the player back when hit (DamageInfo.Direction x Knockback x knockbackScale), taking
    /// movement away for a short time. Ignored while dashing or pouncing (those have i-frames anyway).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerMovement), typeof(Health))]
    public class PlayerKnockback : MonoBehaviour
    {
        [Tooltip("Knockback speed per point of DamageInfo.Knockback.")]
        [SerializeField, Min(0f)] private float knockbackScale = 1.5f;
        [SerializeField, Min(0.01f)] private float duration = 0.12f;

        private Rigidbody2D body;
        private PlayerMovement movement;
        private Health health;
        private PlayerDash dash;
        private PlayerSpecial special;

        private Vector2 velocity;
        private float timer;

        private bool Busy => (dash != null && dash.IsDashing) || (special != null && special.IsLeaping);

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<Health>();
            dash = GetComponent<PlayerDash>();
            special = GetComponent<PlayerSpecial>();
        }

        private void OnEnable() => health.Damaged += HandleDamaged;

        private void OnDisable()
        {
            health.Damaged -= HandleDamaged;
            if (timer > 0f)
                Finish();
        }

        private void HandleDamaged(DamageInfo info)
        {
            float speed = info.Knockback * knockbackScale;
            if (speed < 0.01f || info.Direction.sqrMagnitude < 0.0001f || Busy)
                return;
            velocity = info.Direction.normalized * speed;
            timer = duration;
            movement.InputEnabled = false;
        }

        private void FixedUpdate()
        {
            if (timer <= 0f)
                return;
            if (Busy)
            {
                timer = 0f; // a dash or pounce took over
                return;
            }
            timer -= Time.fixedDeltaTime;
            body.linearVelocity = velocity * Mathf.Clamp01(timer / duration);
            if (timer <= 0f)
                Finish();
        }

        private void Finish()
        {
            timer = 0f;
            if (!Busy)
                movement.InputEnabled = true;
        }
    }
}
