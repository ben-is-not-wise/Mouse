using System.Collections.Generic;
using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "Chip", menuName = "Mouse/OS/Chip")]
    public class Chip : Item
    {
        [SerializeField] private OSCategory category = OSCategory.Electric;
        [SerializeField] private List<Hack> hacks = new();
        [SerializeField] private List<Upgrade> upgrades = new();
        [SerializeField, Range(0, 3)] private int subroutineSlots = 1;

        public OSCategory Category => this.category;
        public IReadOnlyList<Hack> Hacks => this.hacks;
        public IReadOnlyList<Upgrade> Upgrades => this.upgrades;
        public int SubroutineSlots => this.subroutineSlots;
    }
}
