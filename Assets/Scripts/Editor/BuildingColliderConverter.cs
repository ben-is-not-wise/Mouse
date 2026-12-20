using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Mouse > Building Colliders. Replaces EdgeCollider2D on building prefabs with a closed
/// PolygonCollider2D using the same points (the polygon closes last point -> first). Point queries
/// (neon occlusion) need an enclosed collider; an edge has no inside. Copies offset, trigger,
/// effector and physics material. Report lists what would change without touching anything.
/// </summary>
public static class BuildingColliderConverter
{
    const string Root = "Assets/Content/Environment/Buildings";

    [MenuItem("Tools/Mouse/Building Colliders/Report Edge Colliders")]
    static void Report() => Run(false);

    [MenuItem("Tools/Mouse/Building Colliders/Convert Edge To Polygon")]
    static void Convert()
    {
        if (!EditorUtility.DisplayDialog("Convert building colliders",
            $"Replace every EdgeCollider2D under {Root} with a PolygonCollider2D? Commit first so you can revert.",
            "Convert", "Cancel")) return;
        Run(true);
    }

    static void Run(bool apply)
    {
        var log = new StringBuilder();
        int changed = 0, skipped = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.ToLowerInvariant().Contains("archive")) continue;

            var root = PrefabUtility.LoadPrefabContents(path);
            bool dirty = false;
            foreach (var edge in root.GetComponentsInChildren<EdgeCollider2D>(true))
            {
                // Skip edges that come from a nested prefab: convert those in their own prefab.
                if (PrefabUtility.IsPartOfPrefabInstance(edge))
                {
                    log.AppendLine($"SKIP (nested prefab) {path} > {edge.name}");
                    skipped++;
                    continue;
                }
                var pts = edge.points;
                if (pts.Length < 3)
                {
                    log.AppendLine($"SKIP (only {pts.Length} points) {path} > {edge.name}");
                    skipped++;
                    continue;
                }
                log.AppendLine($"{(apply ? "CONVERT" : "WOULD CONVERT")} {path} > {edge.name} ({pts.Length} points)");
                changed++;
                if (!apply) continue;

                var go = edge.gameObject;
                var poly = go.AddComponent<PolygonCollider2D>();
                poly.pathCount = 1;
                poly.SetPath(0, new List<Vector2>(pts));
                poly.offset = edge.offset;
                poly.isTrigger = edge.isTrigger;
                poly.usedByEffector = edge.usedByEffector;
                poly.sharedMaterial = edge.sharedMaterial;
                poly.enabled = edge.enabled;
                Object.DestroyImmediate(edge, true);
                dirty = true;
            }
            if (dirty) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log($"[BuildingColliders] {(apply ? "Converted" : "Would convert")} {changed}, skipped {skipped}.\n{log}");
        if (apply) AssetDatabase.SaveAssets();
    }
}
