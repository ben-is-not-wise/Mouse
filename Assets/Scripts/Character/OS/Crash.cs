using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "Crash", menuName = "Mouse/OS/Crash")]
    public class Crash : Payload
    {
        protected override bool Apply(IHackable target, float duration) => target.Stun(duration);
    }
}
