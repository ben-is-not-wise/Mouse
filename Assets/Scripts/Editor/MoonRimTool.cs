using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Mouse > Add Moon Rim To Selection.
/// For every selected object (and its children) with a SpriteRenderer, adds a "MoonRim" child
/// that copies the sprite, draw mode, size, flip and sorting, sorted one order above, using the chosen material.
/// Skips renderers that already have a MoonRim child, and existing MoonRim overlays. Undoable.
/// Works in prefab mode too: open the building prefab, select its root, run it.
/// </summary>
public static class MoonRimTool
{
    const string ChildName = "MoonRim";

    [MenuItem("Tools/Mouse/Add Moon Rim To Selection")]
    static void AddToSelection()
    {
        var mat = FindMaterial();
        if (mat == null) { Debug.LogError("MoonRimTool: no material named 'MoonRim' found."); return; }

        int added = 0;
        foreach (var go in Selection.gameObjects)
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.gameObject.name == ChildName || sr.transform.Find(ChildName) != null) continue;
            if (sr.sprite == null) continue;

            var child = new GameObject(ChildName);
            Undo.RegisterCreatedObjectUndo(child, "Add Moon Rim");
            child.layer = sr.gameObject.layer;
            child.transform.SetParent(sr.transform, false);

            var rim = child.AddComponent<SpriteRenderer>();
            rim.sprite = sr.sprite;
            rim.drawMode = sr.drawMode;
            if (sr.drawMode != SpriteDrawMode.Simple) rim.size = sr.size;
            rim.flipX = sr.flipX;
            rim.flipY = sr.flipY;
            rim.sortingLayerID = sr.sortingLayerID;
            rim.sortingOrder = sr.sortingOrder + 1;
            rim.sharedMaterial = mat;
            added++;
        }
        Debug.Log($"MoonRimTool: added {added} moon rim overlay(s).");
    }

    [MenuItem("Tools/Mouse/Remove Moon Rim From Selection")]
    static void RemoveFromSelection()
    {
        int removed = 0;
        foreach (var go in Selection.gameObjects)
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            if (t != null && t.name == ChildName && t.GetComponent<SpriteRenderer>() != null)
            { Undo.DestroyObjectImmediate(t.gameObject); removed++; }
        Debug.Log($"MoonRimTool: removed {removed} moon rim overlay(s).");
    }

    static Material FindMaterial()
    {
        foreach (var guid in AssetDatabase.FindAssets("MoonRim t:Material"))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m != null && m.name == "MoonRim") return m;
        }
        return null;
    }
}
