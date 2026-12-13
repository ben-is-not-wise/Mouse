using UnityEngine;

namespace HackedDesign
{
    /// <summary>The camera shows an empty room for a while. Nobody comes to check.</summary>
    [CreateAssetMenu(fileName = "CameraLoop", menuName = "Mouse/OS/Camera Loop")]
    public class CameraLoop : Payload
    {
        protected override bool Apply(IHackable target, float duration)
        {
            if (target is not TrapController trap || trap.IsDead || !trap.TryGetComponent<SecurityCamera>(out _))
            {
                return false;
            }

            trap.Blind(duration);
            return true;
        }
    }
}
