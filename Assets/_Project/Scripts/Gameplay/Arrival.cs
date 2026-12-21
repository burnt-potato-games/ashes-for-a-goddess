// AI-assisted: Claude Code, 07.12.2026, Chapter 1 opens at the carriage (Merve 07.12: "start the game at the carriage point, first she will find the palace, she can ask civilians"): where Sahra starts, and the three people on the road. Reviewed by: pending.
using Ashes.Core;
using Ashes.Level;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Gameplay
{
    public static class Arrival
    {
        // Merve's "Carriage_Stop" object wins over this.
        private static readonly Vector3 Carriage = new Vector3(-113.5f, -65.7f, -89.1f);
        internal static readonly Vector3 Gate = new Vector3(0f, -58.8f, -240f);

        /// <summary>How far along the road each of the three stands.</summary>
        private static readonly float[] Along = { 0.05f, 0.5f, 0.82f };

        public static readonly string[][] Talks =
        {
            new[]
            {
                "Driver: This is as far as the wheels go. After this it's sand, and my camels have opinions about sand.",
                "Sahra: I'm the new dancer. Which way is the palace?",
                "Driver: Follow the old stones to the water temple, on your right. The palace stands behind it, up the long stairs. You can't miss it. Nothing else out here is still standing.",
            },
            new[]
            {
                "Pilgrim: You have a dancer's feet and a traveller's dust. You're for the palace?",
                "Sahra: If I can find the door.",
                "Pilgrim: Past the temple, then up. We who pray stop at the bottom. Go with her light.",
            },
            new[]
            {
                "Water carrier: The new dancer! Nura has asked after you since dawn.",
                "Sahra: Where do I find her?",
                "Water carrier: In the Hall of Dancers. Ask the young man at the gate for directions. He's been watching the road all morning.",
            },
        };

        // AI-assisted: Codex, 21.12.2026, stand beside the entrance facing the approaching dancer. Reviewer pending.
        public static Vector3 StrangerAtGate(out Quaternion facing)
        {
            Vector3 at = NavMesh.SamplePosition(Gate, out var centre, 4f, NavMesh.AllAreas) ? centre.position : Gate;
            Vector3 towardStairs = Vector3.forward;
            foreach (float side in new[] { 1.65f, -1.65f })
            {
                if (!NavMesh.SamplePosition(at + Vector3.right * side, out var edge, .75f, NavMesh.AllAreas)
                    || NavMesh.Raycast(at, edge.position, out _, NavMesh.AllAreas)) continue;
                facing = Quaternion.LookRotation(towardStairs * 4f - Vector3.right * side);
                return edge.position;
            }
            facing = Quaternion.LookRotation(towardStairs);
            return at;
        }

        private static Vector3 CarriageStop()
        {
            GameObject marker = GameObject.Find("Carriage_Stop");
            return marker != null ? marker.transform.position : Carriage;
        }

        /// <summary>The road from the carriage to the palace gate; null when there is none to walk.</summary>
        public static Vector3[] Road()
        {
            if (!NavMesh.SamplePosition(CarriageStop(), out NavMeshHit a, 4f, NavMesh.AllAreas) || !NavMesh.SamplePosition(Gate, out NavMeshHit b, 4f, NavMesh.AllAreas)) return null;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete ? path.corners : null;
        }

        /// <summary>Puts Sahra at the carriage; false = the chapter starts where it always did.</summary>
        public static bool Place(Transform sahra)
        {
            Vector3[] road = Road();
            if (road == null || road.Length < 2) return false;
            Vector3 look = On(road, 0.05f, out _) - road[0];
            look.y = 0f;
            Quaternion facing = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;
            Teleport.To(sahra, NPCSpawnPoint.FloorBelow(road[0], sahra), facing);
            return true;
        }

        // AI-assisted: Codex, 21.12.2026, share the temple walkway stop with the quest marker. Reviewer pending.
        public static bool Spot(Vector3[] road, int person, out Vector3 at, out Quaternion facing)
        {
            if (person == 1)
            {
                // West walkway beside the spring, clear of the pair at the statue.
                Vector3 walkway = new Vector3(-8f, -75.4f, -150f);
                at = NavMesh.SamplePosition(walkway, out var floor, 1.5f, NavMesh.AllAreas)
                    ? floor.position : walkway;
                facing = Quaternion.LookRotation(new Vector3(.45f, 0f, 1f));
                return true;
            }
            at = On(road, Along[person], out Vector3 ahead);
            facing = Quaternion.LookRotation(-ahead);
            Vector3 side = Vector3.Cross(Vector3.up, ahead) * 1.5f;
            if (NavMesh.SamplePosition(at + side, out NavMeshHit hit, 1f, NavMesh.AllAreas) || NavMesh.SamplePosition(at - side, out hit, 1f, NavMesh.AllAreas)) at = hit.position;
            return true;
        }

        /// <summary>0..1 along the road, by the nearest point of it.</summary>
        public static float Progress(Vector3[] road, Vector3 at)
        {
            float length = 0f, best = float.MaxValue, done = 0f;
            for (int i = 1; i < road.Length; i++)
            {
                Vector3 step = road[i] - road[i - 1];
                float t = step.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(at - road[i - 1], step) / step.sqrMagnitude) : 0f;
                float d = (road[i - 1] + step * t - at).sqrMagnitude;
                if (d < best) { best = d; done = length + step.magnitude * t; }
                length += step.magnitude;
            }
            return length > 0f ? done / length : 1f;
        }

        private static Vector3 On(Vector3[] road, float fraction, out Vector3 ahead)
        {
            float length = 0f;
            for (int i = 1; i < road.Length; i++) length += Vector3.Distance(road[i - 1], road[i]);
            float left = length * fraction;
            ahead = Vector3.forward;
            for (int i = 1; i < road.Length; i++)
            {
                Vector3 step = road[i] - road[i - 1];
                Vector3 flat = new Vector3(step.x, 0f, step.z);
                if (flat.sqrMagnitude > 0.0001f) ahead = flat.normalized;
                if (left <= step.magnitude) return road[i - 1] + step.normalized * left;
                left -= step.magnitude;
            }
            return road[road.Length - 1];
        }
    }
}
