using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Flat directional "you're in the light" rim, like MoonRim. CharController turns it on while
    /// the character stands in a VisibilityZone at visibility 1, and passes the zone's light point.
    /// Body renderers need a material using Mouse/CharacterRim.
    /// </summary>
    public class CharacterLitRim : MonoBehaviour
    {
        [SerializeField] private Color defaultRimColor = new(1f, 0.95f, 0.85f, 1f);
        [SerializeField, Range(0f, 1f)] private float litThreshold = 1f;

        static readonly int RimOn = Shader.PropertyToID("_RimOn");
        static readonly int RimLightPos = Shader.PropertyToID("_RimLightPos");
        static readonly int RimColor = Shader.PropertyToID("_RimColor");

        private SpriteRenderer[] renderers = System.Array.Empty<SpriteRenderer>();
        private MaterialPropertyBlock block;

        public float LitThreshold => litThreshold;

        public void Bind(SpriteRenderer[] bodyRenderers)
        {
            renderers = bodyRenderers;
            Apply(false, Vector2.zero, defaultRimColor);
        }

        public void SetLit(VisibilityZone zone)
        {
            if (zone == null) { Apply(false, Vector2.zero, defaultRimColor); return; }
            Apply(true, zone.RimLightPosition, zone.RimColor ?? defaultRimColor);
        }

        private void Apply(bool on, Vector2 lightPos, Color color)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetFloat(RimOn, on ? 1f : 0f);
                block.SetVector(RimLightPos, lightPos);
                block.SetColor(RimColor, color);
                r.SetPropertyBlock(block);
            }
        }
    }
}
