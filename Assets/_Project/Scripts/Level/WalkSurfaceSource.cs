// AI-assisted: Claude Code, 20.11.2026, remembers which stairs a walk surface was built from, so it follows them when they move (Merve: "I moved some stairs but the ramps stay there"). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// Sits on each invisible walk surface made by Ashes > Level > Add Smooth Walk Surface To Selected Stairs.
    /// Stores the stair pieces it covers and where they were when it was built. The editor rebuilds the surface
    /// when those pieces move, turn or scale, and removes it when they are all deleted. Data only; no runtime cost.
    /// </summary>
    [DisallowMultipleComponent]
    public class WalkSurfaceSource : MonoBehaviour
    {
        [Tooltip("The stair pieces this surface lies on.")]
        public GameObject[] Stairs = new GameObject[0];

        [HideInInspector] public Matrix4x4[] BuiltPoses = new Matrix4x4[0];

        [Tooltip("Keeps the saved mesh file name stable when the stairs move.")]
        [HideInInspector] public string Id = "";

        /// <summary>True when every stair piece is gone (deleted from the scene).</summary>
        public bool AllStairsMissing()
        {
            foreach (GameObject s in Stairs) if (s != null) return false;
            return true;
        }

        /// <summary>True when a stair piece moved, turned or scaled since the surface was built (or one was deleted).</summary>
        public bool StairsChanged()
        {
            if (BuiltPoses == null || BuiltPoses.Length != Stairs.Length) return true;
            for (int i = 0; i < Stairs.Length; i++)
            {
                if (Stairs[i] == null) return true;
                Matrix4x4 now = Stairs[i].transform.localToWorldMatrix;
                for (int k = 0; k < 16; k++)
                {
                    if (Mathf.Abs(now[k] - BuiltPoses[i][k]) > 0.0005f) return true;
                }
            }
            return false;
        }

        /// <summary>Remembers where the stairs are now.</summary>
        public void RecordPoses()
        {
            BuiltPoses = new Matrix4x4[Stairs.Length];
            for (int i = 0; i < Stairs.Length; i++)
                BuiltPoses[i] = Stairs[i] != null ? Stairs[i].transform.localToWorldMatrix : Matrix4x4.zero;
        }
    }
}
