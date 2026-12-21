// AI-assisted: Claude, 21.12.2026 (head fix and longer applause the same day), plain rules for the court's applause after the nightly dance (Kayra's animation task: crowd reactions after dance night). Reviewed by: pending.
using Ashes.Gameplay;
using UnityEngine;

namespace Ashes.Crowd
{
    /// <summary>Who claps after the dance, with which clip, for how long, and how strongly at each moment.</summary>
    public static class CrowdApplauseRules
    {
        public const string Clapping = "Crowd_Clapping";
        public const string CheeringA = "Crowd_Cheering_A";
        public const string CheeringB = "Crowd_Cheering_B";

        /// <summary>Watchers within this distance of the dance floor (metres, on the ground plane) react.</summary>
        public const float Radius = 20f;

        /// <summary>...and within this height of it (the same floor of the palace).</summary>
        public const float Height = 5f;

        /// <summary>Fade in and out of the clap (seconds).</summary>
        public const float FadeIn = 0.3f, FadeOut = 0.6f;

        /// <summary>The public dances: everywhere but the King's Chamber (Chapters 3 and 6, where nobody else watches).</summary>
        public static bool HasCrowd(int chapter) => chapter >= 1 && chapter <= 6 && !DanceRules.ForTheKingAlone(chapter);

        /// <summary>Is a watcher at this spot near enough to the dance floor?</summary>
        public static bool NearFloor(Vector3 watcher, Vector3 floor)
        {
            Vector3 d = watcher - floor;
            return Mathf.Abs(d.y) <= Height && new Vector2(d.x, d.z).magnitude <= Radius;
        }

        /// <summary>Part of the watchers who react: everybody after a great dance, half after a fine one, nobody after a poor one.</summary>
        public static float ShareFor(DanceOutcome outcome)
        {
            switch (outcome)
            {
                case DanceOutcome.Great: return 1f;
                case DanceOutcome.Fine: return 0.5f;
                default: return 0f;
            }
        }

        /// <summary>How long one watcher reacts (seconds, min and max).</summary>
        public static Vector2 SecondsFor(DanceOutcome outcome) => outcome == DanceOutcome.Great ? new Vector2(8f, 11f) : new Vector2(4.5f, 6.5f);

        /// <summary>The clip for one watcher (roll = 0 .. 1): a great dance gets cheers from about a third, the rest clap.</summary>
        public static string ClipFor(DanceOutcome outcome, float roll)
        {
            if (outcome != DanceOutcome.Great || roll < 0.65f) return Clapping;
            return roll < 0.825f ? CheeringA : CheeringB;
        }

        /// <summary>Strength of the clap at time t of a reaction lasting `seconds` (0 before it starts and after it ends).</summary>
        public static float Weight(float t, float seconds)
        {
            if (t <= 0f || t >= seconds) return 0f;
            float fadeIn = Mathf.Clamp01(t / FadeIn);
            float fadeOut = Mathf.Clamp01((seconds - t) / FadeOut);
            return Mathf.Min(fadeIn, fadeOut);
        }

        /// <summary>
        /// How much of the clip each bone takes (0 = stays with the Animator). Arms, hands and fingers fully, the chest
        /// half (the Mixamo clips lean far forward), the head and neck not at all (they dropped onto the chest, and
        /// PalaceLife keeps the watchers looking at Sahra), hips, spine and legs not at all (seated stays seated).
        /// </summary>
        public static float BoneWeight(HumanBodyBones bone)
        {
            switch (bone)
            {
                case HumanBodyBones.Chest:
                case HumanBodyBones.UpperChest:
                    return 0.5f;
                case HumanBodyBones.LeftShoulder:
                case HumanBodyBones.RightShoulder:
                case HumanBodyBones.LeftUpperArm:
                case HumanBodyBones.RightUpperArm:
                case HumanBodyBones.LeftLowerArm:
                case HumanBodyBones.RightLowerArm:
                case HumanBodyBones.LeftHand:
                case HumanBodyBones.RightHand:
                    return 1f;
                default:
                    return bone >= HumanBodyBones.LeftThumbProximal && bone <= HumanBodyBones.RightLittleDistal ? 1f : 0f; // fingers
            }
        }
    }
}
