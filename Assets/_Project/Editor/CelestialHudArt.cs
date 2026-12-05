// AI-assisted: Claude Code, 04.12.2026, draws the few Celestial textures the kit has no piece for (a stretchable veil frame, the HUD's side fade, the conversation's bottom veil, the dance's lane glow) from the kit's colour tokens, anti-aliased, as PNGs (Phase 15 Celestial step 8). Reviewed by: pending.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Generate Celestial HUD Art. Writes UI/Celestial/Hud/T_Cel_Hud_*.png and imports them as sprites
    /// (the frame with 9-slice borders). Colours: Abyss #07050A, Star Gold #F2CF86, Starlight #FFF1C9. Safe to run again.
    /// </summary>
    public static class CelestialHudArt
    {
        public const string Folder = CelestialPauseSetup.CelestialFolder + "/Hud";
        public const string VeilFrame = Folder + "/T_Cel_Hud_VeilFrame.png";
        public const string SideFade = Folder + "/T_Cel_Hud_SideFade.png";
        public const string BottomVeil = Folder + "/T_Cel_Hud_BottomVeil.png";
        public const string LaneGlow = Folder + "/T_Cel_Hud_LaneGlow.png";
        public const int FrameBorder = 46;

        private static readonly Color Abyss = new Color32(0x0B, 0x08, 0x12, 0xFF);
        private static readonly Color AbyssTop = new Color32(0x1A, 0x12, 0x24, 0xFF);
        private static readonly Color StarGold = new Color32(0xF2, 0xCF, 0x86, 0xFF);
        private static readonly Color Starlight = new Color32(0xFF, 0xF1, 0xC9, 0xFF);

        [MenuItem("Ashes/UI/Generate Celestial HUD Art")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            Write(VeilFrame, Frame(128));
            Write(SideFade, Fade(512, 160));
            Write(BottomVeil, Bottom(32, 256));
            Write(LaneGlow, Lane(48, 512));
            AssetDatabase.Refresh();
            Import(VeilFrame, new Vector4(FrameBorder, FrameBorder, FrameBorder, FrameBorder));
            Import(SideFade, Vector4.zero);
            Import(BottomVeil, Vector4.zero);
            Import(LaneGlow, Vector4.zero);
            Debug.Log("[Ashes UI] Celestial HUD art written to " + Folder);
        }

        private static void Write(string path, Texture2D tex)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void Import(string path, Vector4 border)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            ti.spriteBorder = border;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }

        // Signed distance to a rounded rectangle centred in the texture (negative inside).
        private static float RoundRect(float x, float y, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(x) - (halfW - radius);
            float qy = Mathf.Abs(y) - (halfH - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        // smoothstep(edge0, edge1, x) as in shaders (Mathf.SmoothStep interpolates between its first two values instead).
        private static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Band(float d, float centre, float halfWidth) => Mathf.Clamp01(halfWidth + 0.5f - Mathf.Abs(d - centre));

        // Straight-alpha "over" of a colour with coverage a.
        private static Color Over(Color under, Color colour, float a)
        {
            float outA = a + under.a * (1f - a);
            if (outA <= 0f) return new Color(0, 0, 0, 0);
            Color c = (colour * a + under * under.a * (1f - a)) / outA;
            c.a = outA;
            return c;
        }

        /// <summary>The veil frame: an abyss plate, a soft shadow, a Star Gold hairline, a faint inner line and four corner glints.</summary>
        private static Texture2D Frame(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            const float inset = 8f, radius = 20f;
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float x = px + 0.5f - half, y = py + 0.5f - half;
                float d = RoundRect(x, y, half - inset, half - inset, radius);
                Color c = new Color(0, 0, 0, 0);
                // shadow
                float shadow = Mathf.Clamp01(1f - Mathf.Max(0f, d) / 7f);
                c = Over(c, Color.black, 0.45f * shadow * shadow);
                // plate (a touch lighter at the top)
                float fill = Mathf.Clamp01(0.5f - d);
                float v = (y + half) / size; // 0 bottom, 1 top
                Color plate = Color.Lerp(Abyss, AbyssTop, Smooth(0.35f, 1f, v));
                c = Over(c, plate, 0.88f * fill);
                // hairlines
                c = Over(c, StarGold, 0.85f * Band(d, -0.8f, 0.7f));
                c = Over(c, StarGold, 0.22f * Band(d, -6f, 0.45f));
                tex.SetPixel(px, py, c);
            }
            // corner glints: a small 4-point star on the line at 45° of each corner arc
            float off = half - inset - radius + radius * 0.7071f;
            foreach (Vector2 s in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
                Glint(tex, half + s.x * off, half + s.y * off, 7f);
            tex.Apply();
            return tex;
        }

        private static void Glint(Texture2D tex, float cx, float cy, float r)
        {
            int x0 = Mathf.FloorToInt(cx - r - 2), x1 = Mathf.CeilToInt(cx + r + 2);
            int y0 = Mathf.FloorToInt(cy - r - 2), y1 = Mathf.CeilToInt(cy + r + 2);
            for (int py = y0; py <= y1; py++)
            for (int px = x0; px <= x1; px++)
            {
                float dx = Mathf.Abs(px + 0.5f - cx), dy = Mathf.Abs(py + 0.5f - cy);
                // a four-point star: thin along the axes, a soft core
                float star = Mathf.Clamp01(1.2f - (dx * dy) / (r * 0.55f) - (dx + dy) / (r * 1.6f));
                float core = Mathf.Clamp01(1f - new Vector2(dx, dy).magnitude / (r * 0.45f));
                float a = Mathf.Clamp01(star * 0.9f + core);
                if (a <= 0f) continue;
                tex.SetPixel(px, py, Over(tex.GetPixel(px, py), Color.Lerp(StarGold, Starlight, core), a));
            }
        }

        /// <summary>The HUD's backdrop: abyss on the left fading out to the right, soft at the top and bottom.</summary>
        private static Texture2D Fade(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
            {
                float u = (px + 0.5f) / w, v = (py + 0.5f) / h;
                float across = 1f - Smooth(0.25f, 1f, u);
                float edge = Smooth(0f, 0.38f, v) * Smooth(0f, 0.38f, 1f - v);
                Color c = Abyss;
                c.a = 0.78f * across * edge;
                tex.SetPixel(px, py, c);
            }
            tex.Apply();
            return tex;
        }

        /// <summary>The conversation's veil: clear at the top, abyss at the bottom.</summary>
        private static Texture2D Bottom(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int py = 0; py < h; py++)
            {
                float v = (py + 0.5f) / h; // 0 bottom
                Color c = Abyss;
                c.a = 0.9f * Mathf.Pow(1f - Smooth(0f, 1f, v), 1.4f);
                for (int px = 0; px < w; px++) tex.SetPixel(px, py, c);
            }
            tex.Apply();
            return tex;
        }

        /// <summary>A dance lane: a thin Star Gold thread with a soft glow, fading in at the top and out at the bottom.</summary>
        private static Texture2D Lane(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = w * 0.5f;
            for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
            {
                float v = (py + 0.5f) / h;
                float along = Smooth(0f, 0.2f, v) * Smooth(0f, 0.12f, 1f - v);
                float dx = Mathf.Abs(px + 0.5f - cx);
                float thread = Mathf.Clamp01(1.2f - dx);
                float glow = Mathf.Exp(-dx * dx / 40f) * 0.35f;
                Color c = Color.Lerp(StarGold, Starlight, thread);
                c.a = Mathf.Clamp01(thread * 0.9f + glow) * along;
                tex.SetPixel(px, py, c);
            }
            tex.Apply();
            return tex;
        }
    }
}
