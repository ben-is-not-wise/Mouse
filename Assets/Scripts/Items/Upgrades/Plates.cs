using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "Plates", menuName = "Mouse/OS/Upgrades/Plates")]
    public class Plates : Upgrade
    {
        [SerializeField, Range(0, 1)] private float damageReduction = 0.25f;

        public override void Apply(OperatingSystem os) => os.DamageReduction += this.damageReduction;

        public override void Remove(OperatingSystem os) => os.DamageReduction -= this.damageReduction;
    }
}
