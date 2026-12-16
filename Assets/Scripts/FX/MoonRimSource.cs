using UnityEngine;

/// <summary>
/// Put on the moon. Publishes its world position each frame for the Mouse/MoonRim shader,
/// so rims on parallaxed buildings shift as the camera moves.
/// </summary>
[ExecuteAlways]
public class MoonRimSource : MonoBehaviour
{
    static readonly int MoonRimPos = Shader.PropertyToID("_MoonRimPos");

    void LateUpdate()
    {
        Vector3 p = transform.position;
        Shader.SetGlobalVector(MoonRimPos, new Vector4(p.x, p.y, 0, 0));
    }
}
