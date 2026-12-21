// AI-assisted: Codex, 21.12.2026, gold pointer with crescent and star. Reviewer pending.
using UnityEngine;

namespace Ashes.UI
{
    public static class CelestialCursor
    {
        private static Texture2D _texture;
        private static readonly Color Ink = new Color32(32, 13, 40, 255);
        private static readonly Color Gold = new Color32(255, 193, 79, 255);
        private static readonly Color Light = new Color32(255, 248, 196, 255);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || _texture != null) return;
            _texture = Draw();
            Cursor.SetCursor(_texture, new Vector2(1, 1), CursorMode.Auto);
            Application.quitting += Release;
        }

        private static void Release()
        {
            Application.quitting -= Release;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            Object.Destroy(_texture);
            _texture = null;
        }

        // Coordinates are measured from the hot corner. Supersample the fine metal rim once at startup.
        public static Texture2D Draw()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Celestial cursor" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color sum = Color.clear;
                for (int j = 0; j < 4; j++)
                for (int i = 0; i < 4; i++)
                    sum += Sample(x + (i + .5f) / 4, y + (j + .5f) / 4);
                if (sum.a == 0) continue;
                Color pixel = sum / sum.a;
                pixel.a = sum.a / 16;
                pixels[(size - 1 - y) * size + x] = pixel;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Color Sample(float x, float y)
        {
            // Four pointed glint beside the tail, with a contrasting keyline on bright backgrounds.
            float sx = Mathf.Abs(x - 24), sy = Mathf.Abs(y - 23);
            float star = Mathf.Sqrt(sx / 6) + Mathf.Sqrt(sy / 8);
            if (star < 1.22f && sx <= 6 && sy <= 8)
                return star < 1f ? Color.Lerp(Light, Gold, sy / 7) : Ink;
            float edge = Mathf.Min(x - .13f * y, y - .69f * x);
            float tail = Mathf.Max(22 - x * .14f - y, 34 - x * 1.65f - y);
            if (edge < 0 || tail < 0) return Color.clear;
            if (edge < 1.1f || tail < 1.7f) return Ink;
            if (edge < 2.4f || tail < 3.4f) return Color.Lerp(Light, Gold, y / 20);
            float moon = new Vector2(x - 9.4f, y - 13.1f).magnitude;
            float cut = new Vector2(x - 11.3f, y - 11.5f).magnitude;
            if (moon < 3.65f && cut > 3.15f) return Light;
            return Ink;
        }
    }
}
