// AI-assisted: Claude Code, 04.12.2026, where the Celestial crescent menu's items sit on the gold rim, and the pause subtitle text (Phase 15 Pause). Reviewed by: pending.
using Ashes.Core;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// The crescent menu's maths. The gold rim is part of an ellipse; each item's gem sits on it. Like the kit
    /// (ashes-ui-kit-v0.3-celestial.html), items are 12% of the screen height apart and centred on the middle,
    /// so 5 items fall at 26%, 38%, 50%, 62% and 74%. Coordinates: x to the right, y down from the top, in the
    /// 1920×1080 design canvas.
    /// </summary>
    public static class CrescentLayout
    {
        public const float ItemSpacing = 0.12f;

        /// <summary>Item i of n: its y as a fraction of the height (0 = top).</summary>
        public static float ItemY(int index, int count)
        {
            if (count <= 0) return 0.5f;
            return 0.5f + (index - (count - 1) * 0.5f) * ItemSpacing;
        }

        /// <summary>The rim's x at height y (the right side of the ellipse); the centre x where y is outside it.</summary>
        public static float RimX(float y, Vector2 centre, Vector2 radii)
        {
            if (radii.y <= 0f) return centre.x + radii.x;
            float t = (y - centre.y) / radii.y;
            return centre.x + radii.x * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
        }

        /// <summary>The gem centre of item i of n on a canvas this tall.</summary>
        public static Vector2 GemPosition(int index, int count, float height, Vector2 centre, Vector2 radii)
        {
            float y = ItemY(index, count) * height;
            return new Vector2(RimX(y, centre, radii), y);
        }

        /// <summary>I, II, ... XII for chapter and night numbers (1..39); other numbers as digits.</summary>
        public static string Roman(int number)
        {
            if (number < 1 || number > 39) return number.ToString();
            string[] ones = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };
            return new string('X', number / 10) + ones[number % 10];
        }

        /// <summary>The line under PAUSED, like the kit's "NIGHT XII · DUSK": "CHAPTER III · NIGHT".</summary>
        public static string Subtitle(bool running, int chapter, DayPhase phase)
        {
            if (!running) return "";
            string time = phase == DayPhase.Day ? "DAY" : "NIGHT";
            return "CHAPTER " + Roman(chapter) + " · " + time;
        }
    }
}
