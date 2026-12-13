using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HackedDesign.Editor
{
    /// <summary>
    /// Right-click a sprite (or a texture containing sprites) > Create > Prefab From Sprite.
    /// Creates one prefab per sprite beside the source asset: root GameObject named after
    /// the sprite with a SpriteRenderer using it. Never overwrites existing prefabs.
    /// </summary>
    public static class PrefabFromSprite
    {
        const string MenuPath = "Assets/Create/Prefab From Sprite";
    
        [MenuItem(MenuPath, false, 210)]
        static void Create()
        {
            var created = new List<Object>();
            foreach (var sprite in GetSelectedSprites())
            {
                string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(sprite)).Replace('\\', '/');
                string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{sprite.name}.prefab");
    
                var go = new GameObject(sprite.name);
                go.AddComponent<SpriteRenderer>().sprite = sprite;
                created.Add(PrefabUtility.SaveAsPrefabAsset(go, path));
                Object.DestroyImmediate(go);
            }
            if (created.Count > 0) Selection.objects = created.ToArray();
        }
    
        [MenuItem(MenuPath, true)]
        static bool Validate() => GetSelectedSprites().Any();
    
        // Selected Sprite sub-assets, plus every sprite inside any selected texture (sliced sheets).
        static IEnumerable<Sprite> GetSelectedSprites()
        {
            var seen = new HashSet<Sprite>();
            foreach (var obj in Selection.objects)
            {
                if (obj is Sprite s) { if (seen.Add(s)) yield return s; }
                else if (obj is Texture2D)
                    foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(obj)).OfType<Sprite>())
                        if (seen.Add(sub)) yield return sub;
            }
        }
    }
}
