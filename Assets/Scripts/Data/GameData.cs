


using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace HackedDesign
{
    [System.Serializable]
    public class GameData : ISerializationCallbackReceiver
    {
        public List<string> GameFlags = new();

        public void AddFlag(string flag)
        {
            if (!GameFlags.Contains(flag))
            {
                GameFlags.Add(flag);
            }
        }

        public bool HasFlag(string flag) => GameFlags.Contains(flag);

        // Tutorial hints already shown on this save. Unity can't serialize a HashSet, so it's
        // mirrored into seenHintIds around serialization.
        [SerializeField] private List<string> seenHintIds = new();
        private HashSet<string> seenHints = new();

        public bool HasSeenHint(string id) => seenHints.Contains(id);

        public void MarkHintSeen(string id) => seenHints.Add(id);

        public void OnBeforeSerialize()
        {
            seenHintIds.Clear();
            seenHintIds.AddRange(seenHints);
        }

        public void OnAfterDeserialize() => seenHints = new HashSet<string>(seenHintIds);

        [SerializeField] private List<DiscoveredInfo> discoveredInfo = new();

        public void Discover(InfoCategory category, string name)
        {
            if (!IsDiscovered(category, name))
            {
                this.discoveredInfo.Add(new DiscoveredInfo(category, name));
            }
        }

        public void Discover(Item item) => Discover(item.InfoCategory, item.name);

        public bool IsDiscovered(Item item) => IsDiscovered(item.InfoCategory, item.name);

        public bool IsDiscovered(InfoCategory category, string name) => this.discoveredInfo.Any(info => info.Category == category && info.Name == name);

        public IEnumerable<string> GetDiscovered(InfoCategory category) => this.discoveredInfo.Where(info => info.Category == category).Select(info => info.Name);

        [Tooltip("Story Act the player is in (0 = Act 0). Picks the security budget, later the level and enemy sets.")]
        public int Act = 0;

        public List<MissionData> completedMissions = new();
        //public List<MissionData> availableMissions = new();
        private MissionData currentMission;


        public MissionData CurrentMission { get => currentMission; private set => currentMission = value; }
        public bool FinishedTutorial { get; set; }

        public void Reset()
        {
            this.discoveredInfo.Clear();
            this.seenHints.Clear();
            Act = 0;
            CurrentMission = new MissionData()
            {
                seed = 1,
                
            }; 
        }

        private void AddMission(int seed, string corp, MissionType type)
        {


            //availableMissions.Add(firstMission);
        }

        /*
        public void SelectMission(int seed)
        {
            Debug.Log("Select mission " + seed);
            var found = availableMissions.Find(x => x.seed == seed);
            if(found != null)
            {
                CurrentMission = found;
            }
        }*/
    }


    [System.Serializable]
    public struct DiscoveredInfo
    {
        [SerializeField] private InfoCategory category;
        [SerializeField] private string name;

        public DiscoveredInfo(InfoCategory category, string name)
        {
            this.category = category;
            this.name = name;
        }

        public InfoCategory Category => category;
        public string Name => name;
    }

    [System.Serializable]
    public class MissionData
    {
        public int seed;
        public Mission mission;
        public MissionState state;
        public List<string> completedObjectives;
    }

    public enum MissionState : byte { InProgress, Completed, Failed }
}
