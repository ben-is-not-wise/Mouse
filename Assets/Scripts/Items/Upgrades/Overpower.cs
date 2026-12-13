using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "Overpower", menuName = "Mouse/OS/Upgrades/Overpower")]
    public class Overpower : Upgrade
    {
        [SerializeField, Min(0)] private float damageBonus = 0.25f;

        public override void Apply(OperatingSystem os) => os.DamageMultiplier += this.damageBonus;

        public override void Remove(OperatingSystem os) => os.DamageMultiplier -= this.damageBonus;
    }
}
