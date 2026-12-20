using System.Collections.Generic;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Put on a spawned prop's root (e.g. billboards). On Start it takes the sorting layer of the
    /// nearest SpriteRenderer above it (the building/wall it landed on) and offsets every child
    /// renderer's prefab order on top of that parent's order, so the prop always sits just in front
    /// of whatever it was spawned onto. VisibilityZones underneath stay active only when the
    /// inherited layer is at or in front of minZoneLayer (default Background 3).
    /// Indoor/outdoor still comes from each VisibilityZone's own Indoors flag.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class SortWithParent : MonoBehaviour
    {
        [SerializeField, SortingLayer] private string minZoneLayer = "Background 3";
        [Tooltip("Added to the parent's order before each child's own prefab order.")]
        [SerializeField] private int orderOffset = 1;

        void Start()
        {
            var parentRenderer = FindParentRenderer();
            if (parentRenderer == null)
            {
                return; // nothing to inherit: keep prefab sorting
            }

            int layerId = parentRenderer.sortingLayerID;
            int baseOrder = parentRenderer.sortingOrder + orderOffset;

            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                r.sortingLayerID = layerId;
                r.sortingOrder += baseOrder;
            }
            foreach (var c in GetComponentsInChildren<Canvas>(true))
            {
                if (c.renderMode != RenderMode.WorldSpace) continue;
                c.sortingLayerID = layerId;
                c.sortingOrder += baseOrder;
            }

            bool zonesOn = SortingLayer.GetLayerValueFromID(layerId) >= SortingLayer.GetLayerValueFromName(minZoneLayer);
            foreach (var zone in GetComponentsInChildren<VisibilityZone>(true))
            {
                zone.enabled = zonesOn;
                if (zone.TryGetComponent<Collider2D>(out var col))
                {
                    col.enabled = zonesOn;
                }
            }
        }

        private SpriteRenderer FindParentRenderer()
        {
            var own = new HashSet<SpriteRenderer>(GetComponentsInChildren<SpriteRenderer>(true));
            for (var t = transform.parent; t != null; t = t.parent)
            {
                // The parent itself first, then its siblings' renderers (e.g. a building whose sprite sits on a child).
                if (t.TryGetComponent<SpriteRenderer>(out var sr) && !own.Contains(sr))
                {
                    return sr;
                }
                foreach (var candidate in t.GetComponentsInChildren<SpriteRenderer>(false))
                {
                    if (!own.Contains(candidate) && candidate.transform.parent == t)
                    {
                        return candidate;
                    }
                }
            }
            return null;
        }
    }
}
