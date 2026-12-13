using UnityEngine;


namespace HackedDesign
{
    public class Building : MonoBehaviour
    {
        [SerializeField] private Transform exterior;
        [SerializeField] private Transform interior;
        [Tooltip("Optional. Area that counts as indoors. If empty, the interior's sprite bounds are used.")]
        [SerializeField] private Collider2D interiorArea;

        // The building whose interior is currently shown, or null when outside.
        public static Building ActiveInterior { get; private set; }
        private Bounds interiorBounds;

        // True if a world position is inside this building's interior.
        public bool ContainsIndoors(Vector2 position)
        {
            if (interiorArea != null)
            {
                return interiorArea.OverlapPoint(position);
            }
            return interiorBounds.Contains(new Vector3(position.x, position.y, interiorBounds.center.z));
        }

        private void CalculateInteriorBounds()
        {
            interiorBounds = default;
            if (interior.OrNull() == null)
            {
                return;
            }
            var renderers = interior.GetComponentsInChildren<SpriteRenderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (i == 0) interiorBounds = renderers[i].bounds;
                else interiorBounds.Encapsulate(renderers[i].bounds);
            }
        }

        void Awake() => SetExternal();

        public void SetExternal()
        {
            if (interior.OrNull() != null)
            {
                interior.gameObject.SetActive(false);
            }

            if (exterior.OrNull() != null)
            {
                exterior.gameObject.SetActive(true);
            }
            if (ActiveInterior == this)
            {
                ActiveInterior = null;
            }
            EnemyManager.Instance.SetOutside(true);
        }

        public void SetInternal()
        {
            if (exterior.OrNull() != null)
            {
                exterior.gameObject.SetActive(false);
            }

            if (interior.OrNull() != null)
            {
                interior.gameObject.SetActive(true);
            }
            CalculateInteriorBounds();
            ActiveInterior = this;
            EnemyManager.Instance.SetOutside(false);
        }

        void OnDestroy()
        {
            if (ActiveInterior == this)
            {
                ActiveInterior = null;
            }
        }

        public EnemySpawn GetSpawns() => gameObject.GetComponentInChildren<EnemySpawn>(true);
    }
}
