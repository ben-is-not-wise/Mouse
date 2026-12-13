#nullable enable

namespace HackedDesign
{
    public enum UtilityActionType
    {
        Patrol,
        Sleep,
        Investigate,
        Attack,
        Advance,
        AutoShoot,
        Search, // append only: serialized as int in UtilityBrainSettings assets
    }
}
