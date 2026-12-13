#nullable enable
using System;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Per-raid state: the objective, alarm level and tallies for one level.
    /// Owned by Game, reset at the start of every level in LoadLevelState.
    /// </summary>
    [Serializable]
    public class RaidState
    {
        [field: SerializeField] public bool ObjectiveDone { get; set; }
        [field: SerializeField] public int Alarm { get; private set; }
        [field: SerializeField] public int MaxAlarm { get; private set; } = 10;
        [field: SerializeField] public int GhostsSaved { get; set; }
        [field: SerializeField] public int GuardsSpawned { get; set; }
        /// <summary>Ghost cap for this raid's server (0 until a server is implanted).</summary>
        [field: SerializeField] public int MaxGhosts { get; set; }

        /// <summary>Raised after the alarm changes, with the amount added.</summary>
        public event Action<int>? OnAlarmRaised;

        public void Reset()
        {
            ObjectiveDone = false;
            Alarm = 0;
            GhostsSaved = 0;
            GuardsSpawned = 0;
            MaxGhosts = 0;
        }

        public void AddAlarm(int amount = 1)
        {
            if (amount <= 0) return;
            Alarm = Mathf.Min(Alarm + amount, MaxAlarm);
            OnAlarmRaised?.Invoke(amount);
        }
    }
}
