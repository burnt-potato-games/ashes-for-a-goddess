// AI-assisted: Claude, 16.12.2026 (v3: 17.12.2026), on-screen numbers for tuning the sand and dust (SO_SandDust > Show Debug) (Kayra's VFX task 1). Reviewed by: pending.
using UnityEngine;

namespace Ashes.VFX
{
    /// <summary>Added by SandDustSystem only while SO_SandDust's Show Debug is on.</summary>
    public class SandDustDebugView : MonoBehaviour
    {
        private GUIStyle _style;

        private void OnGUI()
        {
            SandDustSystem dust = SandDustSystem.Instance;
            if (dust == null) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                _style.normal.textColor = Color.white;
            }
            string text = "Sand dust  zone: " + dust.ZoneName + " (" + dust.ZoneWeight.ToString("0.00") + ")"
                          + "   desert here: " + dust.DesertHere.ToString("0.00")
                          + "   night: " + dust.Night.ToString("0.00")
                          + "   gust: " + dust.Gust.ToString("0.00")
                          + "\nspecks: " + dust.MoteCount + "   glints: " + dust.GlintCount + "   streaks: " + dust.StreakCount + "   wind lines: " + dust.LineCount
                          + "   in shade: " + Mathf.RoundToInt(dust.ShadedShare * 100f) + "%"
                          + "\nlast footstep: " + dust.LastStep;
            GUI.Label(new Rect(12f, Screen.height - 84f, 1000f, 76f), text, _style);
        }
    }
}
