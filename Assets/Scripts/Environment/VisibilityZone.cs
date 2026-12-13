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

        public bool IsShadow => this.isShadow;
        public float Visibility => this.visibility;
        public bool Indoors => this.indoors;
    }
}
