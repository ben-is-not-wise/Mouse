#nullable enable
using UnityEngine;

namespace HackedDesign
{
    public interface IAi
    {
        bool IsAlive { get; }
        CharController Character { get; }
        StatusIcon Icon { get; }

        bool WallInFront { get; }

        bool DropInFront { get; }

        void Alert(Vector3 position);
    }
}
