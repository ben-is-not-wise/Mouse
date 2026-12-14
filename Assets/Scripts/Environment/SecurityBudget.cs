#nullable enable
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// How much security a level in one Act can buy, and what each piece costs. One asset per Act;
    /// Level holds them in a list indexed by GameData.Act and spends it at load:
    /// guards at EnemySpawns and cameras at CameraSpawn points.
    /// Later the raided corp's heat should add on top.
    /// </summary>
    [CreateAssetMenu(fileName = "SecurityBudget", menuName = "Mouse/Spawns/Security Budget")]
    public class SecurityBudget : ScriptableObject
    {
        [Tooltip("Points one level in this Act can spend.")]
        [SerializeField, Min(0)] private int points = 30;
        [Tooltip("Share of the points kept for guards. The rest, plus anything guards leave unspent, buys cameras.")]
        [SerializeField, Range(0f, 1f)] private float guardShare = 0.5f;

        [Header("Costs")]
        [SerializeField, Min(1)] private int guardCost = 3;
        [SerializeField, Min(1)] private int cameraCost = 2;
        [Tooltip("Pick weight for cameras in the kit roll.")]
        [SerializeField, Min(0f)] private float cameraWeight = 1f;


        public int GuardCost => guardCost;
        public int CameraCost => cameraCost;
        public float CameraWeight => cameraWeight;

        public int Points => points;
        public int GuardPoints => Mathf.RoundToInt(points * guardShare);
    }
}
