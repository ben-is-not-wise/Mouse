using UnityEngine;

namespace HackedDesign
{
    /// <summary>Drops a hologram of Mouse that draws nearby guards until it times out or a guard reaches it.</summary>
    [CreateAssetMenu(fileName = "Decoy", menuName = "Mouse/OS/Decoy")]
    public class Decoy : Hack
    {
        [SerializeField, Min(0)] private float duration = 8f;
        [Tooltip("Guards within this many units come to look.")]
        [SerializeField, Min(0)] private float lureRadius = 12f;
        [Tooltip("A guard this close (in x) destroys the decoy.")]
        [SerializeField, Min(0)] private float meleeRange = 1.5f;
        [Tooltip("How far in front of Mouse the decoy appears.")]
        [SerializeField] private float placeDistance = 1.5f;
        [SerializeField] private Color tint = new(0.3f, 0.9f, 1f, 0.6f);

        public override bool RequiresTarget => false;

        public override void Trigger(GameObject target, PlayerController player)
        {
            float facing = player.Character.transform.right.x >= 0f ? 1f : -1f;
            var position = player.transform.position + Vector3.right * (facing * this.placeDistance);
            DecoyHologram.Spawn(player, position, this.duration, this.lureRadius, this.meleeRange, this.tint);
        }
    }
}
