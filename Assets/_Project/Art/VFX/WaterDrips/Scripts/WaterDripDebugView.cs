// AI-assisted: Claude, 17.12.2026, on-screen numbers for testing the water drips (SO_WaterDrips > Show Debug) (Kayra's VFX task). Reviewed by: pending.
using UnityEngine;

namespace Ashes.VFX
{
    /// <summary>Added by WaterDripSystem only while SO_WaterDrips' Show Debug is on.</summary>
    public class WaterDripDebugView : MonoBehaviour
    {
        private GUIStyle _style;

        private void OnGUI()
        {
            WaterDripSystem drips = WaterDripSystem.Instance;
            if (drips == null) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                _style.normal.textColor = Color.white;
            }
            string text = "Water drips  water surfaces: " + drips.WaterCount
                          + "   in water: " + (drips.InWater ? "yes (" + drips.WaterDepth.ToString("0.00") + " m deep)" : "no")
                          + "\nbody: " + drips.BodyName + "   drip points: " + drips.PointCount + " (" + drips.WetPoints + " dripping)   drops: " + drips.DropCount;
            GUI.Label(new Rect(12f, Screen.height - 140f, 1000f, 52f), text, _style);
        }
    }
}
