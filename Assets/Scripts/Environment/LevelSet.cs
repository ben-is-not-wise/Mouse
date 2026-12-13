using System.Collections.Generic;
using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "BuildingSet", menuName = "Mouse/Environment/Building Set")]
    public class LevelSet : ScriptableObject
    {
        [SerializeField] private List<GameObject> startBuildings = new();
        [SerializeField] private List<GameObject> midBuildings = new();
        [SerializeField] private List<GameObject> endBuildings = new();
        [SerializeField] private List<GameObject> baseBuildings = new();
        [SerializeField] private int minLength = 20;
        [SerializeField] private int maxLength = 20;
        [Tooltip("Guards, cameras and traps a level in this set can buy. Empty = flat guard count, no cameras.")]
        [SerializeField] private SecurityBudget securityBudget;


        [Header("Spacing")]
        [Tooltip("Gap between buildings, in units, before growth.")]
        [SerializeField] private float minGap = 3f;
        [SerializeField] private float maxGap = 9f;
        [Tooltip("Extra gap per unit travelled, so jumps widen further out (1/300 = +1 every 300 units).")]
        [SerializeField] private float gapGrowth = 1f / 300f;
        [Tooltip("Height step from one building to the next (whole units, inclusive).")]
        [SerializeField] private int minHeight = -2;
        [SerializeField] private int maxHeight = 1;

        public SecurityBudget SecurityBudget => securityBudget;

        public float GetRandomGap(float xPosition) => Random.Range(minGap, maxGap) + xPosition * gapGrowth;
        public int GetRandomHeight() => Random.Range(minHeight, maxHeight + 1);

        public int GetRandomLength() => Random.Range(minLength, maxLength + 1);

        public GameObject GetRandomStartBuilding() => GetRandomBuilding(startBuildings);

        public GameObject GetRandomMidBuilding() => GetRandomBuilding(midBuildings);

        public GameObject GetRandomEndBuilding() => GetRandomBuilding(endBuildings);

        public GameObject GetRandomBaseBuilding() => GetRandomBuilding(baseBuildings);

        public GameObject GetRandomBuilding(List<GameObject> set) => set.Count == 0 ? null : set[Random.Range(0, set.Count)];

    }
}
