#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Where reinforcements enter the level when the Alarm goes up. Mouse never uses it.
    /// Put on a prefab tagged "ReinforcementDoor" inside the start, mid and base buildings.
    /// </summary>
    public class ReinforcementDoor : MonoBehaviour, ILockable
    {
        [Tooltip("Guards that can come through this door. One is picked at random per guard.")]
        [SerializeField] private List<EnemyController> guardPrefabs = new();
        [Tooltip("Gap between guards coming through together, in units.")]
        [SerializeField] private float spacing = 0.5f;

        private float lockedUntil = 0f;

        public float Spacing => spacing;

        public bool IsLocked => Time.time < lockedUntil;

        public bool Lock(float duration)
        {
            lockedUntil = Mathf.Max(lockedUntil, Time.time + duration);
            return true;
        }

        public EnemyController? GetRandomGuardPrefab() =>
            guardPrefabs.Count == 0 ? null : guardPrefabs[Random.Range(0, guardPrefabs.Count)];
    }
}
