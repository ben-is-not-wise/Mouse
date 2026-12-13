using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "Kinesis", menuName = "Mouse/OS/Upgrades/Kinesis")]
    public class Kinesis : Upgrade
    {
        [SerializeField, Min(0)] private float runSpeedBonus = 0.2f;

        public override void Apply(OperatingSystem os) => os.SpeedMultiplier += this.runSpeedBonus;

        public override void Remove(OperatingSystem os) => os.SpeedMultiplier -= this.runSpeedBonus;
    }
}
