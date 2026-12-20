using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Put on a neon sign's root (next to SortWithParent). After the sign has taken its sorting layer,
    /// dims it for depth using GameSettings > Neon depth: tube renderers (Mouse/NeonSprite) get their
    /// colour scaled by tubeBrightness, halo renderers (Mouse/NeonEdge, Mouse/NeonGlow) get their alpha
    /// scaled by haloStrength. Uses SpriteRenderer.color, so materials stay shared and batched.
    /// </summary>
    [DefaultExecutionOrder(-40)] // after SortWithParent (-50)
    public class NeonDepth : MonoBehaviour
    {
        [Tooltip("Ignore GameSettings and keep full strength (e.g. a landmark sign).")]
        [SerializeField] private bool fullStrength = false;

        void Start() => Apply();

        public void Apply()
        {
            if (fullStrength || Game.Instance == null || Game.Instance.GameSettings == null) return;

            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                var entry = Find(r.sortingLayerName);
                if (entry == null || r.sharedMaterial == null) continue;

                string shader = r.sharedMaterial.shader.name;
                var c = r.color;
                if (shader.Contains("NeonEdge") || shader.Contains("NeonGlow"))
                {
                    c.a *= entry.haloStrength;
                }
                else if (shader.Contains("NeonSprite"))
                {
                    c.r *= entry.tubeBrightness;
                    c.g *= entry.tubeBrightness;
                    c.b *= entry.tubeBrightness;
                }
                else continue;
                r.color = c;
            }
        }

        /// <summary>Halo strength for a sorting layer (1 if not listed). Used to scale the character rim.</summary>
        public static float HaloStrengthFor(string layer)
        {
            if (Game.Instance == null || Game.Instance.GameSettings == null) return 1f;
            return Find(layer)?.haloStrength ?? 1f;
        }

        private static NeonDepthEntry Find(string layer)
        {
            foreach (var e in Game.Instance.GameSettings.NeonDepth)
                if (e.layer == layer) return e;
            return null;
        }
    }
}
