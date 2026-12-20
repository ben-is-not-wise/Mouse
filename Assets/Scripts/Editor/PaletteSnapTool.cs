using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HackedDesign.Editor
{
    public static class PaletteSnapTool
    {
        private const string PalettePath = "Palettes/Mouse-Working.gpl";
        private const string MenuPath = "Assets/Mouse/Snap To Palette";

        [MenuItem(MenuPath, false, 2000)]
        private static void SnapSelection()
        {
            var palette = LoadPalette(PalettePath);
            if (palette.Count == 0)
            {
                Debug.LogError($"PaletteSnapTool: no colours read from {PalettePath}.");
                return;
            }

            var paletteLab = new List<Vector3>(palette.Count);
            foreach (var colour in palette)
            {
                paletteLab.Add(ToOklab(colour));
            }

            var files = CollectPngs();
            if (files.Count == 0)
            {
                Debug.LogWarning("PaletteSnapTool: no PNGs in the selection.");
                return;
            }

            if (!EditorUtility.DisplayDialog("Snap To Palette", $"Snap {files.Count} PNG(s) to {palette.Count} palette colours? Files are overwritten in place.", "Snap", "Cancel"))
            {
                return;
            }

            var totalChanged = 0;
            var filesChanged = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                for (var i = 0; i < files.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Snap To Palette", files[i], (float)i / files.Count);
                    var changed = SnapFile(files[i], palette, paletteLab);
                    if (changed > 0)
                    {
                        totalChanged += changed;
                        filesChanged++;
                        Debug.Log($"PaletteSnapTool: {files[i]} - {changed} pixel(s) snapped.");
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
                AssetDatabase.Refresh();
            }

            Debug.Log($"PaletteSnapTool: {filesChanged} of {files.Count} file(s) changed, {totalChanged} pixel(s) snapped.");
        }

        [MenuItem(MenuPath, true)]
        private static bool SnapSelectionValidate()
        {
            return Selection.assetGUIDs.Length > 0;
        }

        private static int SnapFile(string assetPath, List<Color32> palette, List<Vector3> paletteLab)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(assetPath)))
            {
                Debug.LogWarning($"PaletteSnapTool: could not read {assetPath}.");
                Object.DestroyImmediate(texture);
                return 0;
            }

            var pixels = texture.GetPixels32();
            var cache = new Dictionary<int, Color32>();
            var changed = 0;

            for (var i = 0; i < pixels.Length; i++)
            {
                var pixel = pixels[i];
                if (pixel.a == 0)
                {
                    continue;
                }

                var key = (pixel.r << 16) | (pixel.g << 8) | pixel.b;
                if (!cache.TryGetValue(key, out var snapped))
                {
                    snapped = Nearest(pixel, palette, paletteLab);
                    cache[key] = snapped;
                }

                if (snapped.r != pixel.r || snapped.g != pixel.g || snapped.b != pixel.b)
                {
                    pixels[i] = new Color32(snapped.r, snapped.g, snapped.b, pixel.a);
                    changed++;
                }
            }

            if (changed > 0)
            {
                texture.SetPixels32(pixels);
                File.WriteAllBytes(assetPath, texture.EncodeToPNG());
            }

            Object.DestroyImmediate(texture);
            return changed;
        }

        private static Color32 Nearest(Color32 pixel, List<Color32> palette, List<Vector3> paletteLab)
        {
            var lab = ToOklab(pixel);
            var best = 0;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < paletteLab.Count; i++)
            {
                var distance = (paletteLab[i] - lab).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return palette[best];
        }

        private static List<string> CollectPngs()
        {
            var result = new HashSet<string>();
            foreach (var guid in Selection.assetGUIDs)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path))
                {
                    foreach (var file in Directory.GetFiles(path, "*.png", SearchOption.AllDirectories))
                    {
                        var normalised = file.Replace('\\', '/');
                        if (!normalised.ToLowerInvariant().Contains("/archive/"))
                        {
                            result.Add(normalised);
                        }
                    }
                }
                else if (path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(path);
                }
            }

            var list = new List<string>(result);
            list.Sort();
            return list;
        }

        private static List<Color32> LoadPalette(string path)
        {
            var colours = new List<Color32>();
            if (!File.Exists(path))
            {
                return colours;
            }

            foreach (var line in File.ReadAllLines(path))
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#") || !char.IsDigit(trimmed[0]))
                {
                    continue;
                }

                var parts = trimmed.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 3
                    && byte.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var r)
                    && byte.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var g)
                    && byte.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var b))
                {
                    colours.Add(new Color32(r, g, b, 255));
                }
            }

            return colours;
        }

        private static Vector3 ToOklab(Color32 colour)
        {
            var r = ToLinear(colour.r / 255f);
            var g = ToLinear(colour.g / 255f);
            var b = ToLinear(colour.b / 255f);

            var l = Mathf.Pow(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b, 1f / 3f);
            var m = Mathf.Pow(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b, 1f / 3f);
            var s = Mathf.Pow(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b, 1f / 3f);

            return new Vector3(
                0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
        }

        private static float ToLinear(float channel)
        {
            return channel <= 0.04045f ? channel / 12.92f : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }
    }
}
