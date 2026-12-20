using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Mouse > Building Colliders > Add Light Blockers To Background Buildings.
/// Background (parallax) buildings have no colliders, so they can't block neon light. For every
/// building prefab in every BackgroundSet, adds a "LightBlocker" child on the Background physics
/// layer with a trigger PolygonCollider2D traced from the building sprite's physics shape.
/// Triggers don't collide with the player; CharController's light check counts them.
/// Re-running replaces existing LightBlocker children.
/// </summary>
public static class LightBlockerTool
{
    const string ChildName = "LightBlocker";

    [MenuItem("Tools/Mouse/Building Colliders/Add Light Blockers To Background Buildings")]
    static void Run()
    {
        int layer = LayerMask.NameToLayer("Background");
        if (layer < 0) { Debug.LogError("[LightBlocker] No 'Background' physics layer."); return; }

        var paths = new HashSet<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:BackgroundSet"))
        {
            var set = AssetDatabase.LoadAssetAtPath<HackedDesign.BackgroundSet>(AssetDatabase.GUIDToAssetPath(guid));
            if (set == null) continue;
            foreach (var list in new[] { set.layer1, set.layer2, set.layer3 })
                foreach (var go in list)
                    if (go != null) paths.Add(AssetDatabase.GetAssetPath(go));
        }

        if (!EditorUtility.DisplayDialog("Add light blockers",
            $"Add trigger LightBlocker colliders to {paths.Count} background building prefabs? Commit first so you can revert.",
            "Add", "Cancel")) return;

        var log = new System.Text.StringBuilder();
        int done = 0;
        foreach (var path in paths)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            int added = 0;

            // Remove old blockers (only ones this prefab owns).
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == ChildName && !PrefabUtility.IsPartOfPrefabInstance(t))
                    Object.DestroyImmediate(t.gameObject);

            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                // Only the building body: skip billboards/neon/props nested inside.
                if (sr.GetComponentInParent<HackedDesign.SortWithParent>() != null) continue;
                if (sr.sprite == null || sr.GetComponentInParent<HackedDesign.VisibilityZone>() != null) continue;
                if (sr.transform.parent != null && sr.transform.parent.name == ChildName) continue;

                var child = new GameObject(ChildName) { layer = layer };
                child.transform.SetParent(sr.transform, false);
                var poly = child.AddComponent<PolygonCollider2D>();
                poly.isTrigger = true;

                int shapes = sr.sprite.GetPhysicsOutlineCount();
                var pts = new List<Vector2>();
                if (shapes > 0)
                {
                    poly.pathCount = shapes;
                    for (int i = 0; i < shapes; i++) { pts.Clear(); sr.sprite.GetPhysicsOutline(i, pts); poly.SetPath(i, pts); }
                }
                else
                {
                    var b = sr.sprite.bounds;
                    poly.pathCount = 1;
                    poly.SetPath(0, new[] { new Vector2(b.min.x, b.min.y), new Vector2(b.min.x, b.max.y), new Vector2(b.max.x, b.max.y), new Vector2(b.max.x, b.min.y) });
                }
                if (sr.flipX || sr.flipY)
                    child.transform.localScale = new Vector3(sr.flipX ? -1 : 1, sr.flipY ? -1 : 1, 1);
                added++;
            }
            if (added > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); done++; }
            log.AppendLine($"{path}: {added} blocker(s)");
            PrefabUtility.UnloadPrefabContents(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[LightBlocker] Updated {done} of {paths.Count} prefabs.\n{log}");
    }
}
