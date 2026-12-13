namespace HackedDesign
{
    /// <summary>Anything bullets, explosions and melee can hurt: characters and security cameras.</summary>
    public interface IDamageable
    {
        bool IsDead { get; }
        FXType HitFXType { get; }
        void TakeDamage(int amount, UnityEngine.Vector3 contact, UnityEngine.Vector3 direction, bool applyKnockback);
    }

    /// <summary>Anything payload hacks (Crash, Flash) can land on: guards and security cameras.</summary>
    public interface IHackable
    {
        /// <summary>Returns false if the stun had no effect.</summary>
        bool Stun(float duration);
        void Blind(float duration);
    }
}
