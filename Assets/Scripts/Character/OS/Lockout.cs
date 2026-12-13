using HackedDesign.UI.DamageNumbers;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>Locks a door for a while. A locked reinforcement door lets no guards through.</summary>
    [CreateAssetMenu(fileName = "Lockout", menuName = "Mouse/OS/Lockout")]
    public class Lockout : Hack
    {
        [SerializeField, Min(0)] private float duration = 10f;
        [SerializeField] private string tagText = "LOCKED";
        [SerializeField] private Color tagColour = new(1f, 0.2f, 0.3f, 1f);
        [Tooltip("Pixels above the target's bounds where the tag appears.")]
        [SerializeField] private float tagOffsetPixels = 4f;

        public override void Trigger(GameObject target, PlayerController player) =>
            this.Trigger(target, player, target != null ? target.transform.position : player.transform.position);

        public override void Trigger(GameObject target, PlayerController player, Vector3 hitPoint)
        {
            if (target == null)
            {
                return;
            }

            var lockable = target.GetComponentInParent<ILockable>();
            if (lockable == null || !lockable.Lock(this.duration))
            {
                Debug.Log($"{this.name} landed on {target.name} but it has nothing to lock", this);
                return;
            }

            Debug.Log($"{this.name} locked {target.name} for {this.duration}s", this);
            if (DamageNumberPool.Instance == null)
            {
                return;
            }

            float top = target.TryGetComponent<Collider2D>(out var body) ? body.bounds.max.y : hitPoint.y;
            DamageNumberPool.Instance.SpawnTag(this.tagText, this.tagColour, new Vector3(hitPoint.x, top + this.tagOffsetPixels / PixelBatch.PixelsPerUnit, hitPoint.z));
        }
    }
}
