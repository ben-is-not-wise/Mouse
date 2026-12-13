using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "Flash", menuName = "Mouse/OS/Flash")]
    public class Flash : Payload
    {
        protected override bool Apply(IHackable target, float duration)
        {
            target.Blind(duration);
            return true;
        }
    }
}
