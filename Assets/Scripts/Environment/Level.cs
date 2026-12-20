
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HackedDesign
{
    public interface ILevelManager
    {
        void Generate(int level);
        Vector3 GetLevelPlayerSpawnLocation();
        List<EnemySpawn> GetSpawnLocationsOnLevel();
        List<EnemySpawn> GetSpawnLocationsOnLevel(EnemyType type, int act);

        void RainOn();
        void RainOff();
        void Clear();

        void Reset();

        ICutscene ShowCutscene(string name, bool cityBg, bool rain, IPlayerController player);
        void SpawnEnemies(int count);
        void SpawnSecurity(int fallbackGuardCount);
        ICutscene ShowCutscene(string name, bool randomLevel, bool cityBg, bool rain, IPlayerController player);

        ICutscene ShowCutscene(string name, bool randomLevel, bool spawnBase, bool cityBg, bool rain, IPlayerController player);
    }
    public class Level : AutoSingleton<Level>, ILevelManager
    {
        [SerializeField] EnemyManager enemyManager;
        [Header("Environment")]
        [SerializeField] Transform sky;
        [SerializeField] Transform smog;
        [SerializeField] Transform rain;
        [Header("Prefabs")]
        [SerializeField] List<GameObject> namedRoomPrefabs;
        [SerializeField] GameObject levelStartPrefab;
        [SerializeField] GameObject levelExitPrefab;

        [Header("Background")]
        [Tooltip("Swappable set of BG1-3 building prefabs. If empty, the legacy lists below are used.")]
        [SerializeField] BackgroundSet backgroundSet;
        [SerializeField] List<GameObject> bg1Prefabs = new List<GameObject>();
        [SerializeField] Transform bg1Parent;
        [SerializeField] List<GameObject> bg2Prefabs = new List<GameObject>();
        [SerializeField] Transform bg2Parent;
        [SerializeField] List<GameObject> bg3Prefabs = new List<GameObject>();
        [SerializeField] Transform bg3Parent;

        [Header("Buildings")]
        [SerializeField] Transform parent;
        [SerializeField] Transform propsParent;
        [Tooltip("One per Act (element 0 = Act 0); past the end uses the last.")]
        [SerializeField] List<LevelSet> buildingSets = new List<LevelSet>();
        [Header("Settings")]
        [SerializeField] List<SecurityCamera> cameraPrefabs = new List<SecurityCamera>();

        private GameObject namedRoom;
        private GameObject levelStart;
        private static int CurrentAct => Game.Instance.GameData.Act;

        public bool LevelComplete { get; set; }

        void Start()
        {
            Clear();
        }

        public void Clear()
        {
            LevelComplete = false;
            if (this.namedRoom)
            {
                this.namedRoom.SetActive(false);
                Destroy(this.namedRoom);
            }

            if (this.levelStart != null)
            {
                this.levelStart.SetActive(false);
                Destroy(this.levelStart);
            }

            //backgroundLevels.ForEach(x => x.Generator.Clear(true));

            //runtimeDungeon.Generator.ClearAllDungeons(true);

            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        public void Reset()
        {
            enemyManager.Reset();
        }

        public void RainOff() => this.rain.gameObject.SetActive(false);
        public void RainOn() => this.rain.gameObject.SetActive(true);

        public ICutscene ShowCutscene(string name, bool randomLevel, bool cityBg, bool rain, IPlayerController player) => ShowCutscene(name, randomLevel, false, cityBg, rain, player);

        public ICutscene ShowCutscene(string name, bool randomLevel, bool spawnBase, bool cityBg, bool rain, IPlayerController player)
        {
            Clear();

            if (cityBg)
            {
                SpawnBG1();
                SpawnBG2();
                SpawnBG3();
            }

            var room = namedRoomPrefabs.First(x => x.name == name);
            this.namedRoom = Instantiate(room, parent);
            this.namedRoom.SetActive(true);

            if (randomLevel)
            {

                var buildingX = this.namedRoom.GetWorldBounds().max.x;

                var buildingSet = GetBuildingSet();

                if (buildingSet != null)
                {
                    var length = buildingSet.GetRandomLength();

                    //var basePos = (length / 2) + Random.Range(0, (length / 3));

                    for (int i = 1; i < length; i++)
                    {
                        buildingX = SpawnBuilding(buildingSet.GetRandomMidBuilding(), buildingX, buildingSet);
                    }

                    //if (spawnBase)
                    //{
                    //    Debug.Log("spawning base at " + basePos);

                        buildingX = SpawnBuilding(buildingSet.GetRandomBaseBuilding(), buildingX, buildingSet, out var baseBuilding);
                        SpawnExit();
                    //}

                    //for (int i = 1; i <= (length - basePos); i++)
                    //{
                    //    buildingX = SpawnBuilding(buildingSet.GetRandomMidBuilding(), buildingX, buildingSet);
                    //}

                    //SpawnBuilding(buildingSet.GetRandomEndBuilding(), buildingX, buildingSet);
                }
            }

            ClearProps();
            //SpawnProps(propCount);


            //var spawn = this.namedRoom.transform.Find("Spawn");
            //if (spawn)
            //{
            //    player.Teleport(this.namedRoom.transform.Find("Spawn").transform.position);
            //}

            this.rain.gameObject.SetActive(rain);

            return this.namedRoom.GetComponent<ICutscene>();
        }

        public ICutscene ShowCutscene(string name, bool cityBg, bool rain, IPlayerController player)
        {
            Clear();
            Random.InitState(1);
            

            if (cityBg)
            {
                SpawnBG1();
                SpawnBG2();
                SpawnBG3();
                //backgroundLevels.ForEach(bg =>
                //{
                //    try
                //    {
                //        bg.Generator.Seed = 50;
                //        bg.Generate();
                //    }
                //    catch
                //    {
                //        Debug.LogWarning("Failed to generate bg level");
                //    }
                //}
                //);
            }

            var room = namedRoomPrefabs.First(x => x.name == name);

            this.namedRoom = Instantiate(room, this.transform);
            this.namedRoom.SetActive(true);

            var buildingX = this.namedRoom.GetWorldBounds().max.x;




            var spawn = this.namedRoom.transform.Find("Spawn");
            if (spawn)
            {
                player.Teleport(this.namedRoom.transform.Find("Spawn").transform.position);
            }

            this.rain.gameObject.SetActive(rain);

            return this.namedRoom.GetComponent<ICutscene>();
        }

        public void Generate(int level)
        {
            Random.InitState(level);
            //Random.seed = level;

            SpawnBG1();
            SpawnBG2();
            SpawnBG3();

            //backgroundLevels.ForEach(bg =>
            //{
            //    try
            //    {
            //        bg.Generator.Seed = level;
            //        bg.Generate();
            //    }
            //    catch
            //    {
            //        Debug.LogWarning("Failed to generate bg level");
            //    }
            //});

            var buildingSet = GetBuildingSet();

            if (buildingSet != null)
            {
                var buildingX = SpawnBuilding(buildingSet.GetRandomStartBuilding(), 0, buildingSet);

                var length = buildingSet.GetRandomLength();

                //var basePos = (length / 2) + Random.Range(0, (length / 3));

                for (int i = 1; i < length; i++)
                {
                    buildingX = SpawnBuilding(buildingSet.GetRandomMidBuilding(), buildingX, buildingSet);
                }

                Debug.Log("spawning base" );

                buildingX = SpawnBuilding(buildingSet.GetRandomBaseBuilding(), buildingX, buildingSet, out var baseBuilding);
                SpawnExit();

                //for (int i = 1; i <= (length - basePos); i++)
                //{
                //    buildingX = SpawnBuilding(buildingSet.GetRandomMidBuilding(), buildingX, buildingSet);
                //}

                //SpawnBuilding(buildingSet.GetRandomEndBuilding(), buildingX, buildingSet);
            }

            ClearProps();
            //SpawnProps(propCount);
        }

        private void SpawnBG1() => SpawnBG(backgroundSet != null ? backgroundSet.layer1 : bg1Prefabs, bg1Parent);

        private void SpawnBG2() => SpawnBG(backgroundSet != null ? backgroundSet.layer2 : bg2Prefabs, bg2Parent);

        private void SpawnBG3() => SpawnBG(backgroundSet != null ? backgroundSet.layer3 : bg3Prefabs, bg3Parent);

        private void SpawnBG(List<GameObject> prefabs, Transform parent)
        {
            if (prefabs == null || prefabs.Count == 0 || parent == null)
            {
                return;
            }

            float xPosition = 0;
            for (int i = 0; i < 10; i++)
            {
                var prefab = prefabs[Random.Range(0, prefabs.Count)];
                var bg = Instantiate(prefab, new Vector3(xPosition, Random.Range(-8f, 5f) + parent.transform.position.y, 0), Quaternion.identity, parent);
                xPosition = bg.GetWorldBounds().max.x + Random.Range(0.5f, 8f);
            }
        }

        /// <summary>The building set for the current Act (GameData.Act).</summary>
        private LevelSet GetBuildingSet() => buildingSets.Count == 0 ? null : buildingSets[Mathf.Clamp(Game.Instance.GameData.Act, 0, buildingSets.Count - 1)];

        private float SpawnBuilding(GameObject prefab, float xPosition, LevelSet set) => SpawnBuilding(prefab, xPosition, set, out _);

        private float SpawnBuilding(GameObject prefab, float xPosition, LevelSet set, out GameObject building)
        {
            building = null;
            if (prefab == null)
            {
                return xPosition;
            }

            var position = new Vector3(Mathf.Round(xPosition + set.GetRandomGap(xPosition)), set.GetRandomHeight(), 0);
            building = Instantiate(prefab, position, Quaternion.identity, parent);

            // BuildingDistance is a gap measured from xPosition to this building's pivot, but
            // the pivot isn't necessarily at the sprite's left edge - if the sprite extends
            // further left than its pivot, it can still overlap the previous building despite
            // a "correct" gap. Nudge it right by however much it actually overlaps.
            var overlap = xPosition - building.GetWorldBounds().min.x;
            if (overlap > 0)
            {
                building.transform.position += new Vector3(Mathf.Round(overlap), 0, 0);
            }

            return building.GetWorldBounds().max.x;
        }

        private void SpawnExit()
        {
            if (levelExitPrefab == null)
            {
                Debug.LogWarning("No level exit prefab, skipping exit", this);
                return;
            }

            var spawn = GameObject.FindGameObjectWithTag("Respawn");
            if (spawn == null)
            {
                Debug.LogWarning("No Respawn point, skipping exit", this);
                return;
            }

            Instantiate(levelExitPrefab, spawn.transform.position, Quaternion.identity, spawn.transform).ClearCloneSuffix();
        }

        private void ClearProps()
        {
            for (int i = 0; i < propsParent.childCount; i++)
            {
                var child = propsParent.GetChild(i);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        public void SpawnEnemies(int count)
        {
            enemyManager.Reset();

            var spawns = GetSpawnLocationsOnLevel();
            var mustSpawnLocations = spawns.Where(s => s.MustSpawn).ToList();

            if (Game.Instance.GameSettings.SpawnChaser)
            {
                var chaseSpawnLocation = spawns.FirstOrDefault(s => s.ChaseSpawn);

                if (chaseSpawnLocation != null)
                {
                    enemyManager.SpawnChase(chaseSpawnLocation, CurrentAct);
                }
            }
            else
            {
                Debug.Log("Skipping chaser", this);
            }

            if (Game.Instance.GameSettings.SpawnEnemies)
            {

                Debug.Log("Spawning required " + Mathf.Min(count, mustSpawnLocations.Count) + " enemies");
                for (int i = 0; i < Mathf.Min(count, mustSpawnLocations.Count); i++)
                {
                    enemyManager.SpawnRandom(mustSpawnLocations[i], CurrentAct);
                }

                spawns = spawns.Where(s => !s.MustSpawn).ToList();

                Debug.Log("Spawning " + Mathf.Min(count, spawns.Count) + " enemies");

                for (int i = 0; i < Mathf.Min(count, spawns.Count); i++)
                {
                    enemyManager.SpawnRandom(spawns[i], CurrentAct);
                }
            }
            else
            {
                Debug.Log("Skipping enemies", this);
            }

        }


        /// <summary>
        /// Stage 4: spend the level's security budget on guards and cameras.
        /// Falls back to SpawnEnemies(fallbackGuardCount) when no budget is assigned.
        /// </summary>
        public void SpawnSecurity(int fallbackGuardCount)
        {
            var act = Game.Instance.GameData.Act;
            var buildingSet = GetBuildingSet();
            var securityBudget = buildingSet != null ? buildingSet.SecurityBudget : null;
            if (securityBudget == null)
            {
                Debug.LogWarning("No SecurityBudget on the Act " + act + " LevelSet, using flat enemy count", this);
                SpawnEnemies(fallbackGuardCount);
                return;
            }

            enemyManager.Reset();
            var settings = Game.Instance.GameSettings;
            var start = GetLevelPlayerSpawnLocation();
            bool Safe(Vector3 p) => Mathf.Abs(p.x - start.x) > settings.SecuritySafeRadius;

            var total = securityBudget.Points;
            var spawns = GetSpawnLocationsOnLevel();

            if (settings.SpawnChaser)
            {
                var chaseSpawnLocation = spawns.FirstOrDefault(s => s.ChaseSpawn);
                if (chaseSpawnLocation != null) enemyManager.SpawnChase(chaseSpawnLocation, act);
            }

            // Guards: must-spawn points first, then the rest (already shuffled).
            var guardPoints = securityBudget.GuardPoints;
            var guards = 0;
            var skippedSafe = 0;
            if (settings.SpawnEnemies)
            {
                foreach (var spawn in spawns.Where(s => !s.ChaseSpawn).OrderByDescending(s => s.MustSpawn))
                {
                    if (guardPoints < securityBudget.GuardCost) break;
                    if (!Safe(spawn.transform.position)) { skippedSafe++; continue; }
                    if (enemyManager.SpawnRandom(spawn, act) == null) continue;
                    guardPoints -= securityBudget.GuardCost;
                    guards++;
                }
            }
            var points = total - guards * securityBudget.GuardCost;

            // Cameras: weighted random pick among what's affordable and has a free spot.
            var cameraSpots = new Queue<GameObject>(GameObject.FindGameObjectsWithTag(Tags.CameraSpawn).Where(g => Safe(g.transform.position)).OrderBy(_ => Random.value));
            var bought = new Dictionary<string, int>();
            var options = new List<(float weight, int cost, System.Action place, string name)>();

            while (true)
            {
                options.Clear();
                if (cameraSpots.Count > 0 && cameraPrefabs.Count > 0 && points >= securityBudget.CameraCost && securityBudget.CameraWeight > 0f)
                {
                    options.Add((securityBudget.CameraWeight, securityBudget.CameraCost, () =>
                    {
                        var spot = cameraSpots.Dequeue();
                        var prefab = cameraPrefabs[Random.Range(0, cameraPrefabs.Count)];
                        Instantiate(prefab, spot.transform.position, Quaternion.identity, spot.transform).gameObject.ClearCloneSuffix();
                    }, "Camera"));
                }
                if (options.Count == 0) break;

                var roll = Random.value * options.Sum(o => o.weight);
                var pick = options[options.Count - 1];
                foreach (var o in options)
                {
                    if (roll < o.weight) { pick = o; break; }
                    roll -= o.weight;
                }

                pick.place();
                points -= pick.cost;
                bought[pick.name] = bought.TryGetValue(pick.name, out var n) ? n + 1 : 1;
            }

            var kit = bought.Count == 0 ? "nothing" : string.Join(", ", bought.Select(kv => $"{kv.Value} {kv.Key}"));
            Debug.Log($"Security budget ({securityBudget.name}, Act {act}): {total} pts. {guards} guards ({guards * securityBudget.GuardCost} pts), kit: {kit}. "
                + $"{points} pts unspent, {cameraSpots.Count} camera spots free, {skippedSafe} guard spots in safe zone.", this);
        }


        public Vector3 GetLevelPlayerSpawnLocation()
        {
            var spawn = GameObject.FindGameObjectWithTag("Respawn");

            return spawn != null ? spawn.transform.position : Vector3.zero;
        }

        /// <summary>
        /// The reinforcement door nearest the target that is off-screen, or the nearest door if all are on-screen.
        /// </summary>
        #nullable enable
        public ReinforcementDoor? GetReinforcementDoor(Vector3 target, Camera? camera)
        {
            var doors = GameObject.FindGameObjectsWithTag(Tags.ReinforcementDoor)
                .Select(go => go.GetComponent<ReinforcementDoor>())
                .Where(d => d != null && d.isActiveAndEnabled)
                .OrderBy(d => Vector3.SqrMagnitude(d.transform.position - target))
                .ToList();

            if (doors.Count == 0)
            {
                Debug.LogWarning("No ReinforcementDoor in level", this);
                return null;
            }

            doors.RemoveAll(d => d.IsLocked);
            if (doors.Count == 0)
            {
                Debug.Log("Every ReinforcementDoor is locked out", this);
                return null;
            }

            return doors.FirstOrDefault(d => !IsOnScreen(d.transform.position, camera)) ?? doors[0];
        }

        private static bool IsOnScreen(Vector3 position, Camera? camera)
        {
            if (camera == null) return false;
            var v = camera.WorldToViewportPoint(position);
            return v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f;
        }
#nullable restore

        public List<EnemySpawn> GetSpawnLocationsOnLevel() => FindObjectsByType<EnemySpawn>().OrderBy(_ => Random.value).ToList();
        public List<EnemySpawn> GetSpawnLocationsOnLevel(EnemyType type, int act) => FindObjectsByType<EnemySpawn>().Where(x => x.CanSpawnEnemy(type, act)).OrderBy(_ => Random.value).ToList();

    }

    public static class Cutscenes
    {
        public static string TestingSkyline = "Testing Skyline";
        public static string Rooftop1 = "Act 0 Rooftop 1";
        public static string Rooftop2 = "Act 0 Rooftop 2";
        public static string Rooftop3 = "Act 0 Rooftop 3";
        public static string MouseStartingRoom1 = "Act 0 Mouse Starting Room 1";
        public static string MouseStartingRoom2 = "Act 0 Mouse Starting Room 2";

        public static string Hotdog1 = "Act 1 Hotdog 1";
    }
}