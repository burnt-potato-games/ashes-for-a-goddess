// AI-assisted: Claude Code, 17.11.2026, plain C# target choice for the Interactor: in range, in front, nearest wins (Phase 2). Reviewed by: pending.
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>Testable rules for choosing what E will use.</summary>
    public static class InteractionRules
    {
        /// <summary>Detection radius in metres (decided 10.11.2026).</summary>
        public const float Radius = 2f;

        /// <summary>How often the Interactor looks for targets, in seconds.</summary>
        public const float ScanInterval = 0.1f;

        /// <summary>
        /// Index of the nearest candidate that is within the radius and not behind Sahra
        /// (dot of forward and direction ≥ 0, on the ground plane), or -1 if none.
        /// </summary>
        public static int PickTarget(Vector3 origin, Vector3 forward, IReadOnlyList<Vector3> candidates, float radius = Radius)
        {
            Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
            if (flatForward.sqrMagnitude > 0f)
            {
                flatForward.Normalize();
            }
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                Vector3 offset = candidates[i] - origin;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distance > radius)
                {
                    continue;
                }
                if (distance > 0.001f && Vector3.Dot(flatForward, offset / distance) < 0f)
                {
                    continue;
                }
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return best;
        }
    }
}
