#nullable enable
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// A laser gate: Mouse walking through it raises Spotting (Alarm + reinforcements), no damage.
    /// Off while stunned (Crash) or broken, so hacking or shooting it opens the route.
    /// Needs a trigger Collider2D. Placed by Level's security budget at TrapSpawn points.
    /// </summary>
    [RequireComponent(typeof(TrapController))]
    public class TripLaser : MonoBehaviour
    {
        [Tooltip("The beam visuals, hidden while the laser is off.")]
        [SerializeField] private GameObject? beam;
        [Tooltip("Seconds after tripping before it can trip again.")]
        [SerializeField] private float rearmSeconds = 3f;

        private TrapController trap = null!;
        private float armedAt = 0f;

        private void Awake() => trap = GetComponent<TrapController>();

        private void Update()
        {
            if (beam != null && beam.activeSelf != trap.IsActive) beam.SetActive(trap.IsActive);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!trap.IsActive || Time.time < armedAt) return;
            if (!other.CompareTag(Tags.Player)) return;

            armedAt = Time.time + rearmSeconds;
            Debug.Log($"{name} tripped", this);
            Spotting.Raise(this, other.transform.position);
        }
    }
}
