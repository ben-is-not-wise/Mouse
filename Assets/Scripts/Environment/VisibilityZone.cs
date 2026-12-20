using UnityEngine;

namespace HackedDesign
{
    [RequireComponent(typeof(Collider2D))]
    public class VisibilityZone : MonoBehaviour
    {
        [SerializeField] private bool isShadow = false;
        [SerializeField, Range(0f, 1f)] private float visibility = 1f;
        [Tooltip("Only affects characters who are indoors (see IndoorOutdoor). Off = outdoor zone.")]
        [SerializeField] private bool indoors = false;

        [Header("Light rim (characters at full visibility)")]
        [Tooltip("Where the light comes from. Empty = this zone's position.")]
        [SerializeField] private Transform rimLightPoint;
        [Tooltip("Rim takes this sprite's Color. Empty = a SpriteRenderer on this object, if any.")]
        [SerializeField] private SpriteRenderer rimColorSprite;
        [SerializeField] private bool overrideRimColor = false;
        [SerializeField] private Color rimColor = new(1f, 0.95f, 0.85f, 1f);

        public bool IsShadow => this.isShadow;
        public float Visibility => this.visibility;
        public bool Indoors => this.indoors;
        public Vector2 RimLightPosition => (this.rimLightPoint != null ? this.rimLightPoint : this.transform).position;
        public Color? RimColor
        {
            get
            {
                if (this.overrideRimColor) return this.rimColor;
                if (this.rimColorSprite == null) TryGetComponent(out this.rimColorSprite);
                if (this.rimColorSprite != null)
                {
                    var c = this.rimColorSprite.color;
                    c.a = 1f;
                    return c;
                }
                return null;
            }
        }
    }
}
