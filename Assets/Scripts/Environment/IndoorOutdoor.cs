using UnityEngine;

namespace HackedDesign
{
    // Put on characters, NPCs and props. While the object is inside the active
    // building interior, its sprites move to the Interior sorting layer, which
    // billboard (outdoor) lights don't target. Outside, they go back to the
    // layers they started on.
    // Runs after SortingLayerOverride so it caches the final outdoor layers.
    [DefaultExecutionOrder(100)]
    public class IndoorOutdoor : MonoBehaviour
    {
        [SerializeField, SortingLayer] private string interiorLayer = "Interior";
        [Tooltip("Start on the Interior layer, for props placed inside a building.")]
        [SerializeField] private bool startIndoors = false;

        private SpriteRenderer[] renderers;
        private int[] outdoorLayerIds;
        private int interiorLayerId;
        private bool indoors;

        public bool Indoors => indoors;

        void Awake()
        {
            interiorLayerId = SortingLayer.NameToID(interiorLayer);
        }

        void Start()
        {
            CacheRenderers();
            Apply(startIndoors);
        }

        void LateUpdate()
        {
            if (renderers == null) return;
            var building = Building.ActiveInterior;
            bool inside = building != null && building.ContainsIndoors(transform.position);
            if (building == null && startIndoors)
            {
                inside = true;
            }
            if (inside != indoors)
            {
                Apply(inside);
            }
        }

        // Call if renderers are added or removed at runtime.
        public void CacheRenderers()
        {
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            outdoorLayerIds = new int[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                outdoorLayerIds[i] = renderers[i].sortingLayerID;
            }
        }

        public void Apply(bool inside)
        {
            indoors = inside;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].sortingLayerID = inside ? interiorLayerId : outdoorLayerIds[i];
                }
            }
        }
    }
}
