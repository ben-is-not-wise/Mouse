
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace HackedDesign
{
    public class EnemySpawn : MonoBehaviour
    {
        [SerializeField] private Transform parent;
        [Tooltip("One per Act (element 0 = Act 0); past the end uses the last.")]
        [SerializeField, FormerlySerializedAs("difficultyLevels")] private List<EnemySpawnSet> actSets = new();

        [SerializeField] private bool mustSpawn = false;
        [SerializeField] private bool chaseSpawn = false;

        public bool MustSpawn => mustSpawn;
        public bool ChaseSpawn => chaseSpawn;

        public Transform Parent => parent ?? transform.parent;

        public bool CanSpawnEnemy(EnemyType enemyType, int act)
        {
            var set = GetSpawnSet(act);
            return set != null && set.CanSpawnEnemy(enemyType);
        }

        public EnemyController GetRandomEnemyPrefab(int act)
        {
            var set = GetSpawnSet(act);
            return set == null ? null : set.GetRandomEnemyPrefab();
        }

        public EnemyController GetChaseSpawn(int act)
        {
            var set = GetSpawnSet(act);
            return set.GetChaseEnemyPrefab();
        }

        private EnemySpawnSet GetSpawnSet(int act)
        {
            return actSets.Count == 0 ? null : actSets[Mathf.Clamp(act, 0, actSets.Count - 1)];
        }

    }
}
