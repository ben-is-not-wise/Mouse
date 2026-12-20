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
        [Tooltip("How fast the rim fades in/out, in full opacity per second.")]
        [SerializeField] private float fadeSpeed = 4f;

        private VisibilityZone lastZone;
        private float current;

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

        /// <summary>
        /// amount = how much of the body the zone lights (0-1). The rim's opacity eases toward it,
        /// so it blends on and off at zone and building edges instead of snapping.
        /// </summary>
        public void SetLit(VisibilityZone zone, float amount = 1f)
        {
            float target = zone != null ? Mathf.Clamp01(amount) : 0f;
            if (zone != null) lastZone = zone;
            current = Mathf.MoveTowards(current, target, fadeSpeed * Time.deltaTime);

            if (current <= 0.001f || lastZone == null) { Apply(false, Vector2.zero, defaultRimColor); return; }
            var c = lastZone.RimColor ?? defaultRimColor;
            c.a *= lastZone.RimStrength * current;
            Apply(true, lastZone.RimLightPosition, c);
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
