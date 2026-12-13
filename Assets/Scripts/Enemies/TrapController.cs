#nullable enable
using System;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Shared home for static security (cameras now, other traps later), the way CharController is for characters:
    /// health via its OperatingSystem, being shot or broken, and hack effects (stun, blind).
    /// Behaviour components such as SecurityCamera sit beside it and check IsActive / IsBlind.
    /// </summary>
    public class TrapController : MonoBehaviour, IDamageable, IHackable
    {
        [Tooltip("Holds health. Its Char Settings sets max health.")]
        [SerializeField] private OperatingSystem? os;
        [SerializeField] private FXType hitFX = FXType.EnvHit;
        [Tooltip("Optional: shown when the trap is destroyed.")]
        [SerializeField] private SpriteRenderer? spriteRenderer;
        [SerializeField] private Sprite? brokenSprite;

        private float blindUntil = 0f;
        private float stunnedUntil = 0f;

        /// <summary>Raised once when the trap is destroyed.</summary>
        public event Action<TrapController>? OnBroken;

        public bool IsDead { get; private set; }
        public FXType HitFXType => hitFX;
        public OperatingSystem? OperatingSystem => os;

        public bool IsStunned => Time.time < stunnedUntil;
        public bool IsBlind => Time.time < blindUntil;
        /// <summary>Not destroyed and not stunned.</summary>
        public bool IsActive => !IsDead && !IsStunned;

        private void Awake()
        {
            if (os == null) os = GetComponent<OperatingSystem>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            if (os != null) os.Reset();
        }

        public void TakeDamage(int amount, Vector3 contact, Vector3 direction, bool applyKnockback)
        {
            if (IsDead) return;
            if (FXPool.Instance != null) FXPool.Instance.Spawn(hitFX, contact, direction);
            if (os == null)
            {
                Break();
                return;
            }
            os.Health -= os.ReduceDamage(amount);
            if (os.Health <= 0f) Break();
        }

        /// <summary>Destroyed for the rest of the level. Does not add Alarm (Ben, 2026-11-23).</summary>
        public void Break()
        {
            if (IsDead) return;
            IsDead = true;
            if (spriteRenderer != null && brokenSprite != null) spriteRenderer.sprite = brokenSprite;
            OnBroken?.Invoke(this);
        }

        public bool Stun(float duration)
        {
            if (IsDead) return false;
            stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
            return true;
        }

        public void Blind(float duration) => blindUntil = Mathf.Max(blindUntil, Time.time + duration);
    }
}
