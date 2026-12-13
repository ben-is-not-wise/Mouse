using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;

namespace HackedDesign
{
    public interface IEnemyManager
    {
        void Reset();
        EnemyController SpawnRandom(EnemySpawn spawn, int act);
        void UpdateAllBehaviour();
        void UpdateAllFixedBehaviour(IPlayerController player);
        void UpdateAllLateBehaviour();
        void StopAll();
    }

    public class EnemyManager : AutoSingleton<EnemyManager>, IEnemyManager
    {
        [SerializeField] private Transform outsideParent;
        private readonly List<EnemyController> pool = new(100);

        public Transform OutsideParent => this.outsideParent ?? this.transform;

        public void Reset()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] == null)
                {
                    continue;
                }

                pool[i].gameObject.SetActive(false);
                Destroy(pool[i].gameObject);
            }

            pool.Clear();

            for (int i = 0; i < OutsideParent.childCount; i++)
            {
                OutsideParent.GetChild(i).gameObject.SetActive(false);
                Destroy(OutsideParent.GetChild(i).gameObject);
            }

            SetOutside(true);
        }

        public EnemyController SpawnChase(EnemySpawn spawn, int act)
        {
            Debug.Log("Spawning chase enemy at " + spawn.transform.position);

            var enemyPrefab = spawn.GetChaseSpawn(act);

            Debug.Log("spawning " + enemyPrefab.EnemyType);

            var enemy = pool.Where(e => e.EnemyType == enemyPrefab.EnemyType).OrderBy(_ => Random.value).FirstOrDefault();

            if (enemy == null)
            {
                enemy = InstantiateChaseEnemy(enemyPrefab, spawn);
                //enemy = InstantiateNewEnemy(spawn, act);
                pool.Add(enemy);
            }

            enemy.Spawn(spawn.transform.position);

            return enemy;

        }

        public EnemyController SpawnRandom(EnemySpawn spawn, int act)
        {
            Debug.Log("Spawning enemy at " + spawn.transform.position);

            var prefab = spawn.GetRandomEnemyPrefab(act);

            if (prefab == null)
            {
                Debug.LogWarning("No enemy prefab for act " + act, spawn);
                return null;
            }

            var enemy = FindInactiveEnemyForSpawn(prefab);

            if (enemy == null)
            {
                enemy = InstantiateNewEnemy(prefab, spawn, act);
                pool.Add(enemy);
            }

            enemy.Spawn(spawn.transform.position);

            return enemy;
        }

        public EnemyController InstantiateChaseEnemy(EnemyController prefab, EnemySpawn spawn)
        {
            var enemy = Instantiate(prefab, spawn.transform.position + (Vector3)prefab.EnemySettings.SpawnOffset, Quaternion.identity, OutsideParent);
            enemy.gameObject.ClearCloneSuffix();
            return enemy;
        }

        public EnemyController InstantiateNewEnemy(EnemyController prefab, EnemySpawn spawn, int act)
        {
            if (prefab == null)
            {
                Debug.LogError("Could not find a prefab to spawn", this);
                return null;
            }

            var enemy = Instantiate(prefab, spawn.transform.position + (Vector3)prefab.EnemySettings.SpawnOffset, Quaternion.identity, spawn.Parent);
            enemy.gameObject.ClearCloneSuffix();
            return enemy;
        }

        /// <summary>
        /// Spawns guards at a reinforcement door, already alerted to where Mouse was last seen.
        /// They are never pooled or reused, so they stay for the rest of the level.
        /// </summary>
        public int SpawnReinforcements(ReinforcementDoor door, int count, Vector3 lastKnownPosition)
        {
            var spawned = 0;
            for (int i = 0; i < count; i++)
            {
                var prefab = door.GetRandomGuardPrefab();
                if (prefab == null)
                {
                    Debug.LogWarning("Reinforcement door has no guard prefabs", door);
                    break;
                }

                var position = door.transform.position + (Vector3)prefab.EnemySettings.SpawnOffset + Vector3.right * (i * door.Spacing);
                var enemy = Instantiate(prefab, position, Quaternion.identity, door.transform);
                enemy.gameObject.ClearCloneSuffix();
                pool.Add(enemy);
                enemy.Spawn(position);
                enemy.Alert(lastKnownPosition);
                spawned++;
            }

            return spawned;
        }

        /// <summary>Guards alive and active in the level right now.</summary>
        public int ActiveCount()
        {
            var n = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                var e = pool[i];
                if (e != null && e.gameObject.activeInHierarchy && e.Character != null && !e.Character.IsDead) n++;
            }
            return n;
        }

        public EnemyController FindInactiveEnemyForSpawn(EnemyController prefab) =>
            pool.Where(e => !e.gameObject.activeSelf && e.EnemyType == prefab.EnemyType).OrderBy(_ => Random.value).FirstOrDefault();

        public void Remove(EnemyController enemy) => pool.Remove(enemy);

        public void SetOutside(bool flag)
        {
            OutsideParent.gameObject.SetActive(flag);
        }

        public void UpdateAllBehaviour()
        {
            // Index loop over a fixed count: a sighting can spawn reinforcements (adding to pool) mid-loop.
            var count = pool.Count;
            for (int i = 0; i < count; i++)
            {
                var enemy = pool[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;
                enemy.UpdateBehaviour();
            }
        }

        public void UpdateAllFixedBehaviour(IPlayerController player)
        {
            // Index loop over a fixed count: a sighting can spawn reinforcements (adding to pool) mid-loop.
            var count = pool.Count;
            for (int i = 0; i < count; i++)
            {
                var enemy = pool[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;
                enemy.FixedUpdateBehaviour(player);
            }
        }

        public void UpdateAllLateBehaviour()
        {
            // Index loop over a fixed count: a sighting can spawn reinforcements (adding to pool) mid-loop.
            var count = pool.Count;
            for (int i = 0; i < count; i++)
            {
                var enemy = pool[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;
                enemy.LateUpdateBehaviour();
            }
        }

        public void StopAll()
        {
            foreach (var enemy in pool.Where(e => e.gameObject.activeInHierarchy))
            {
                enemy.Character.ExecuteCommand(new StopCommand());
            }
        }
    }
}
