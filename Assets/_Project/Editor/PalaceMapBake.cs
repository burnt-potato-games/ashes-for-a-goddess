// AI-assisted: Claude Code, 10.12.2026, bakes the M map's picture of the real level (Merve 10.12: "the minimap design", chose "Redo the M map screen"): a top-down render of Palace cut above the floors, inked onto parchment in the Celestial kit's colours. Reviewed by: pending.
using System.IO;
using Ashes.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Bake Palace Map Picture. Opens Palace, renders it straight down (orthographic, everything above
    /// <see cref="CutHeight"/> left out so the rooms show), turns the render into ink on parchment and saves it as
    /// Resources/Map/T_PalaceMap.png. The area is <see cref="PalaceMapView.WorldArea"/>. Run it again after the level changes.
    /// </summary>
    public static class PalaceMapBake
    {
        public const string OutPath = "Assets/_Project/Resources/Map/T_PalaceMap.png";
        public const float CutHeight = -44f;     // just above the upper floor (the King's Chamber floor is at about -49)
        public const float PixelsPerMetre = 5.5f;

        [MenuItem("Ashes/UI/Bake Palace Map Picture")]
        public static void Bake()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Palace.unity");
            Rect area = PalaceMapView.WorldArea;
            int w = Mathf.RoundToInt(area.width * PixelsPerMetre), h = Mathf.RoundToInt(area.height * PixelsPerMetre);

            // People would show as blobs: leave them out of the picture (the scene is not saved).
            foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) r.enabled = false;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;

            var go = new GameObject("MapBakeCamera");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = area.height * 0.5f;
            cam.aspect = area.width / area.height;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f);
            go.transform.SetPositionAndRotation(new Vector3(area.center.x, CutHeight, area.center.y), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var raw = new Texture2D(w, h, TextureFormat.RGB24, false);
            raw.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            raw.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(go);
            rt.Release();

            Texture2D map = Parchment(raw);
            Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
            if (File.Exists(OutPath)) File.SetAttributes(OutPath, FileAttributes.Normal); // Git LFS keeps pictures read-only
            File.WriteAllBytes(OutPath, map.EncodeToPNG());
            AssetDatabase.ImportAsset(OutPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(OutPath);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 4096;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            Debug.Log("[PalaceMapBake] saved " + OutPath + " " + w + "x" + h);
        }

        private enum Ground { Sand, Stone, Water, Plant }

        /// <summary>
        /// A hand-inked chart from the render: sand becomes flat parchment, stone (walls, floors, rocks) warm sepia in a few
        /// flat tones with hatching in the darkest, water teal, plants olive; ink lines where ground types meet and on strong
        /// edges; paper grain and a soft burnt vignette.
        /// </summary>
        public static Texture2D Parchment(Texture2D src)
        {
            int w = src.width, h = src.height;
            Color[] p = src.GetPixels();
            var lum = new float[p.Length];
            var kind = new Ground[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                Color c = p[i];
                lum[i] = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                Color.RGBToHSV(c, out float hue, out float sat, out float val);
                if (lum[i] < 0.035f) kind[i] = Ground.Sand; // nothing there (the far dunes above the cut, an unlit box)
                else if (c.b > c.r + 0.03f && c.b > c.g) kind[i] = Ground.Water;
                else if (c.g > c.r * 1.02f && c.g > c.b * 1.15f) kind[i] = Ground.Plant;
                else if (sat > 0.3f && hue > 0.04f && hue < 0.15f && val > 0.45f) kind[i] = Ground.Sand;
                else kind[i] = Ground.Stone;
            }
            // Softened light, so the ink follows shapes and not noise.
            var soft = new float[p.Length];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float s = 0f;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    s += lum[Mathf.Clamp(y + dy, 0, h - 1) * w + Mathf.Clamp(x + dx, 0, w - 1)];
                soft[y * w + x] = s / 9f;
            }

            var paper = new Color(0.95f, 0.87f, 0.69f);
            var stoneDark = new Color(0.42f, 0.3f, 0.19f);
            var stoneLight = new Color(0.84f, 0.74f, 0.57f);
            var water = new Color(0.36f, 0.56f, 0.6f);
            var plant = new Color(0.45f, 0.5f, 0.28f);
            var ink = new Color(0.24f, 0.14f, 0.06f);
            var burnt = new Color(0.42f, 0.27f, 0.13f);
            var outp = new Color[p.Length];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float L = soft[i];
                Color c;
                switch (kind[i])
                {
                    case Ground.Water: c = Color.Lerp(water * 0.85f, water * 1.2f, L); break;
                    case Ground.Plant: c = Color.Lerp(plant * 0.75f, plant * 1.15f, L); break;
                    case Ground.Stone:
                        float band = Mathf.Floor(Mathf.Clamp01((L - 0.04f) * 2f) * 4f) / 4f; // four flat tones
                        c = Color.Lerp(stoneDark, stoneLight, band);
                        if (L < 0.2f && (x + y) % 6 == 0) c *= 0.72f;              // hatching in the deep shadow
                        break;
                    default: c = paper * Mathf.Lerp(0.93f, 1.02f, Mathf.Clamp01(L * 1.4f)); break;
                }
                // Ink: where ground types meet, and on strong edges.
                int xl = Mathf.Max(x - 1, 0), xr = Mathf.Min(x + 1, w - 1), yd = Mathf.Max(y - 1, 0), yu = Mathf.Min(y + 1, h - 1);
                bool border = kind[i] != Ground.Sand && (kind[y * w + xr] != kind[i] || kind[yu * w + x] != kind[i] || kind[y * w + xl] != kind[i] || kind[yd * w + x] != kind[i]);
                float gx = soft[y * w + xr] - soft[y * w + xl], gy = soft[yu * w + x] - soft[yd * w + x];
                float edge = Mathf.Clamp01((Mathf.Sqrt(gx * gx + gy * gy) - 0.05f) * 6f);
                if (kind[i] == Ground.Sand) edge *= 0.35f; // dunes only get a faint line
                c = Color.Lerp(c, ink, Mathf.Max(border ? 0.85f : 0f, edge * 0.85f));
                // Paper grain: fine speckle and slow blotches.
                float grain = (Hash(x, y) - 0.5f) * 0.05f + (Mathf.PerlinNoise(x * 0.012f, y * 0.012f) - 0.5f) * 0.05f;
                c = new Color(c.r + grain, c.g + grain * 0.9f, c.b + grain * 0.7f);
                // Soft burnt vignette.
                float ex = Mathf.Min(x, w - 1 - x) / (float)w, ey = Mathf.Min(y, h - 1 - y) / (float)h;
                float rim = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(ex, ey) / 0.1f));
                c = Color.Lerp(Color.Lerp(c, burnt, 0.55f), c, rim);
                c.a = 1f;
                outp[i] = c;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels(outp);
            tex.Apply();
            return tex;
        }

        private static float Hash(int x, int y)
        {
            uint n = (uint)(x * 374761393 + y * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xFFFF) / 65535f;
        }
    }
}
