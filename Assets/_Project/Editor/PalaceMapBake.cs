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
        public const float PixelsPerMetre = 6.4f;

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
            cam.backgroundColor = new Color(0.2f, 0.15f, 0.1f);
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

        /// <summary>Ink on parchment: light ground turns to warm parchment, dark to brown ink, edges get ink lines, a burnt rim.</summary>
        public static Texture2D Parchment(Texture2D src)
        {
            int w = src.width, h = src.height;
            Color[] p = src.GetPixels();
            var lum = new float[p.Length];
            for (int i = 0; i < p.Length; i++) lum[i] = p[i].r * 0.3f + p[i].g * 0.59f + p[i].b * 0.11f;

            var paper = new Color(0.95f, 0.85f, 0.64f);
            var ink = new Color(0.27f, 0.17f, 0.09f);
            var line = new Color(0.33f, 0.2f, 0.08f);
            var outp = new Color[p.Length];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.8f, lum[i]));
                Color c = Color.Lerp(ink, paper, t);
                c = Color.Lerp(c, p[i], 0.22f); // a little of the real colour (red carpets, water, plants)
                int xl = Mathf.Max(x - 1, 0), xr = Mathf.Min(x + 1, w - 1), yd = Mathf.Max(y - 1, 0), yu = Mathf.Min(y + 1, h - 1);
                float gx = lum[y * w + xr] - lum[y * w + xl], gy = lum[yu * w + x] - lum[yd * w + x];
                float edge = Mathf.Clamp01((Mathf.Sqrt(gx * gx + gy * gy) - 0.06f) * 3.5f);
                c = Color.Lerp(c, line, edge * 0.75f);
                // Burnt rim: darker toward the edges.
                float ex = Mathf.Min(x, w - 1 - x) / (float)w, ey = Mathf.Min(y, h - 1 - y) / (float)h;
                float rim = Mathf.Clamp01(Mathf.Min(ex, ey) / 0.06f);
                c = Color.Lerp(c * 0.55f, c, Mathf.SmoothStep(0f, 1f, rim));
                c.a = 1f;
                outp[i] = c;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels(outp);
            tex.Apply();
            return tex;
        }
    }
}
