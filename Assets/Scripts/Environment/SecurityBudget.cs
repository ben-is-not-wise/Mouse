#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// How much security a level in one Act can buy, and what each piece costs. One asset per Act;
    /// Level holds them in a list indexed by GameData.Act and spends it at load:
    /// guards at EnemySpawns, cameras at CameraSpawn points, traps at TrapSpawn points.
    /// Later the raided corp's heat should add on top.
    /// </summary>
    [CreateAssetMenu(fileName = "SecurityBudget", menuName = "Mouse/Spawns/Security Budget")]
    public class SecurityBudget : ScriptableObject
    {
        [Tooltip("Points one level in this Act can spend.")]
        [SerializeField, Min(0)] private int points = 30;
        [Tooltip("Share of the points kept for guards. The rest, plus anything guards leave unspent, buys cameras and traps.")]
        [SerializeField, Range(0f, 1f)] private float guardShare = 0.5f;

        [Header("Costs")]
        [SerializeField, Min(1)] private int guardCost = 3;
        [SerializeField, Min(1)] private int cameraCost = 2;
        [Tooltip("How often a camera is picked against the traps below (same scale as trap weights).")]
        [SerializeField, Min(0f)] private float cameraWeight = 1f;

        [Header("Traps (unused: traps are placed in rooms, Ben 2026-12-02)")]
        [SerializeField] private List<TrapEntry> traps = new();

        public int GuardCost => guardCost;
        public int CameraCost => cameraCost;
        public float CameraWeight => cameraWeight;
        public IReadOnlyList<TrapEntry> Traps => traps;

        public int Points => points;
        public int GuardPoints => Mathf.RoundToInt(points * guardShare);

        [Serializable]
        public class TrapEntry
        {
            public GameObject? prefab;
            [Min(1)] public int cost = 1;
            [Min(0f)] public float weight = 1f;
        }
    }
}
