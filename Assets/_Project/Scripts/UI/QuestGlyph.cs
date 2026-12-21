// AI-assisted: Codex, 21.12.2026, faceted quest medallion and compass arrow. Reviewer pending.
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    public sealed class QuestGlyph : MaskableGraphic
    {
        public bool Arrow { get; set; }
        // AI-assisted: Codex, 21.12.2026, matching gold frame for the quest distance. Reviewer pending.
        public bool DistanceFrame { get; set; }
        private static readonly Color32 Ink = new Color32(24, 12, 34, 255);
        private static readonly Color32 Light = new Color32(255, 245, 192, 255);
        private static readonly Color32 Gold = new Color32(255, 200, 95, 255);
        private static readonly Color32 Bronze = new Color32(177, 95, 43, 255);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 top, Color32 bottom)
            {
                int n = vh.currentVertCount;
                vh.AddVert(a, top, Vector2.zero);
                vh.AddVert(b, top, Vector2.zero);
                vh.AddVert(c, bottom, Vector2.zero);
                vh.AddVert(d, bottom, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }
            void Gem(float x, float y, float w, float h, Color32 light, Color32 shade) =>
                Quad(new Vector2(x-w,y), new Vector2(x,y+h), new Vector2(x+w,y), new Vector2(x,y-h), light, shade);

            if (DistanceFrame)
            {
                // Split the plaque at the shoulders so the gold highlight follows both tapered ends.
                void Plaque(float w, float h, Color32 top, Color32 bottom)
                {
                    float shoulder = w - 10f;
                    var mid = Color32.Lerp(top, bottom, .5f);
                    Quad(new Vector2(-shoulder,h), new Vector2(shoulder,h),
                         new Vector2(shoulder,-h), new Vector2(-shoulder,-h), top, bottom);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int n = vh.currentVertCount;
                        vh.AddVert(new Vector2(side * shoulder,h), top, Vector2.zero);
                        vh.AddVert(new Vector2(side * w,0), mid, Vector2.zero);
                        vh.AddVert(new Vector2(side * shoulder,-h), bottom, Vector2.zero);
                        if (side > 0) vh.AddTriangle(n, n + 1, n + 2);
                        else vh.AddTriangle(n + 2, n + 1, n);
                    }
                }
                Plaque(48, 16, Ink, Ink);
                Plaque(46, 14.5f, Light, Bronze);
                Plaque(43.5f, 12.5f, new Color32(71, 34, 68, 255), Ink);
                Gem(-37, 0, 3, 4, Light, Gold);
                Gem(37, 0, 3, 4, Light, Gold);
                return;
            }

            if (Arrow)
            {
                // Points up in local space. The badge stays upright as the arrow turns.
                Quad(new Vector2(-11,-7), new Vector2(0,9), new Vector2(11,-7), new Vector2(0,-3), Ink, Ink);
                Quad(new Vector2(-7,-4), new Vector2(0,6), new Vector2(7,-4), Vector2.zero, Light, Gold);
                return;
            }

            Gem(0, -1, 24, 28, Ink, Ink);
            Gem(0, 0, 22, 25, Light, Bronze);
            Gem(0, 0, 19, 22, Ink, Ink);
            Gem(0, 0, 17, 20, Gold, Bronze);
            Gem(0, 0, 16, 19, new Color32(84, 40, 79, 255), Ink);
            foreach (int side in new[] { -1, 1 })
            {
                Gem(side * 20, 0, 6, 5, Ink, Ink);
                Gem(side * 20, 0, 4, 3, Light, Gold);
            }
            Quad(new Vector2(-3,11), new Vector2(3,11), new Vector2(1.7f,-3), new Vector2(-1.7f,-3), Light, Gold);
            Gem(0, -9, 3.5f, 3.5f, Light, Gold);
        }
    }
}
