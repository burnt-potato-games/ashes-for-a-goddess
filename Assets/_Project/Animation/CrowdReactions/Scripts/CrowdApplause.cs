// AI-assisted: Claude, 21.12.2026, the court claps (and some cheer) after a good nightly dance in the Throne Hall, with Kayra's Mixamo clips; upper body only, on top of whatever the watcher was doing. Does not touch PalaceLife or the NPC placement (Kayra's animation task: crowd reactions after dance night). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Crowd
{
    /// <summary>
    /// Listens to DanceMinigame.Judged (the moment the applause sound plays). After a Great dance everyone watching
    /// within 20 m of the dance floor reacts (about a third cheer, the rest clap), after a Fine one half of them clap,
    /// after a Poor one nobody does. Not in the King's Chamber (Chapters 3 and 6). Each watcher starts 0.1-0.7 s apart.
    /// The clip is sampled on the watcher and only her arms, fingers and (half) chest follow it, blended in and out; head and neck stay,
    /// so seated nobles stay seated. The king, Sahra, guards, walkers, talkers and dancers are left alone.
    /// Clips: Resources/CrowdReactions (Crowd_Clapping, Crowd_Cheering_A, Crowd_Cheering_B).
    /// </summary>
    [DefaultExecutionOrder(305)] // after the Animator and CourtDance (300), before the hair physics
    public class CrowdApplause : MonoBehaviour
    {
        public const string ClipFolder = "CrowdReactions";

        private sealed class Reaction
        {
            public Animator Animator;
            public AnimationClip Clip;
            public float Start, Seconds, Offset, Speed;
            public Transform[] Bones;
            public float[] Upper;
            public Quaternion[] Saved, Sampled;
            public Vector3 SavedHips, SavedRootPosition;
            public Quaternion SavedRootRotation;
        }

        private static CrowdApplause _instance;
        private static Dictionary<string, AnimationClip> _clips;
        private readonly List<Reaction> _reactions = new List<Reaction>();

        /// <summary>For the debug menu and tests: how many watchers are reacting now.</summary>
        public static int Reacting => _instance != null ? _instance._reactions.Count : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            DanceMinigame.Judged -= OnJudged;
            _instance = null;
            _clips = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            DanceMinigame.Judged -= OnJudged;
            DanceMinigame.Judged += OnJudged;
        }

        private static void OnJudged(DanceOutcome outcome)
        {
            int chapter = GameManager.Instance != null && GameManager.Instance.Flow != null ? GameManager.Instance.Flow.Chapter : 1;
            if (!CrowdApplauseRules.HasCrowd(chapter)) return;
            DanceStage stage = DanceStage.For(chapter);
            Applaud(outcome, stage != null ? stage.transform.position : (Vector3?)null);
        }

        /// <summary>Starts the reaction of the watchers around `floor` (the player's spot when null). Also used by the test menu.</summary>
        public static int Applaud(DanceOutcome outcome, Vector3? floor = null)
        {
            if (!LoadClips()) return 0;
            if (_instance == null)
            {
                var go = new GameObject("Crowd applause") { hideFlags = HideFlags.DontSave };
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<CrowdApplause>();
            }
            Transform sahra = FindSahra();
            Vector3 center = floor ?? (sahra != null ? sahra.position : Vector3.zero);
            return _instance.Begin(outcome, center, sahra);
        }

        private static bool LoadClips()
        {
            if (_clips != null && _clips.Count > 0) return true;
            _clips = new Dictionary<string, AnimationClip>();
            foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>(ClipFolder))
            {
                if (clip == null || clip.name.StartsWith("__preview__") || !clip.humanMotion) continue;
                _clips[clip.name] = clip;
            }
            if (_clips.Count == 0) Debug.LogWarning("[Ashes Crowd] No humanoid clips in Resources/" + ClipFolder + ": reimport the Crowd FBX files (Ashes > Animation > Crowd: reimport clips).");
            return _clips.Count > 0;
        }

        private static Transform FindSahra()
        {
            PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
            return player != null ? player.transform : null;
        }

        private int Begin(DanceOutcome outcome, Vector3 floor, Transform sahra)
        {
            float share = CrowdApplauseRules.ShareFor(outcome);
            if (share <= 0f) return 0;
            Vector2 seconds = CrowdApplauseRules.SecondsFor(outcome);
            int started = 0;
            foreach (Animator animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (!Watching(animator, floor, sahra) || Random.value > share) continue;
                string name = CrowdApplauseRules.ClipFor(outcome, Random.value);
                if (!_clips.TryGetValue(name, out AnimationClip clip) && !_clips.TryGetValue(CrowdApplauseRules.Clapping, out clip)) continue;
                Reaction r = Make(animator, clip);
                if (r == null) continue;
                r.Start = Time.time + Random.Range(0.1f, 0.7f);
                r.Seconds = Random.Range(seconds.x, seconds.y);
                r.Offset = Random.Range(0f, clip.length);
                r.Speed = Random.Range(0.9f, 1.1f);
                _reactions.RemoveAll(x => x.Animator == animator); // a new dance restarts her
                _reactions.Add(r);
                started++;
            }
            return started;
        }

        // A humanoid watcher near the floor who is free to clap.
        private static bool Watching(Animator animator, Vector3 floor, Transform sahra)
        {
            if (animator == null || !animator.isActiveAndEnabled || !animator.isHuman || animator.avatar == null) return false;
            Transform t = animator.transform;
            if (!CrowdApplauseRules.NearFloor(t.position, floor)) return false;
            if (sahra != null && (t == sahra || t.IsChildOf(sahra) || sahra.IsChildOf(t))) return false;
            if (t.GetComponentInParent<PlayerMovement>() != null || t.GetComponentInParent<GuardAI>() != null) return false;
            for (Transform p = t; p != null; p = p.parent)
            {
                if (p.name.Contains("Vashir")) return false; // the king keeps his dignity
                if (NpcWalk.Walking.Contains(p.gameObject)) return false;
            }
            TalkableNPC npc = t.GetComponentInParent<TalkableNPC>();
            if (npc != null && npc.InConversation) return false;
            CourtDance dance = t.GetComponentInParent<CourtDance>();
            if (dance != null && dance.Dancing) return false; // Zafir in the duet
            return !StoryCinema.With(t);
        }

        private static Reaction Make(Animator animator, AnimationClip clip)
        {
            var bones = new List<Transform>();
            var upper = new List<float>();
            for (HumanBodyBones b = HumanBodyBones.Hips; b < HumanBodyBones.LastBone; b++)
            {
                Transform bone = animator.GetBoneTransform(b);
                if (bone == null) continue;
                bones.Add(bone);
                upper.Add(CrowdApplauseRules.BoneWeight(b));
            }
            if (bones.Count == 0) return null;
            return new Reaction
            {
                Animator = animator, Clip = clip, Bones = bones.ToArray(), Upper = upper.ToArray(),
                Saved = new Quaternion[bones.Count], Sampled = new Quaternion[bones.Count],
            };
        }

        private void LateUpdate()
        {
            for (int i = _reactions.Count - 1; i >= 0; i--)
            {
                Reaction r = _reactions[i];
                float t = Time.time - r.Start;
                if (r.Animator == null || !r.Animator.isActiveAndEnabled || t >= r.Seconds || Interrupted(r.Animator))
                {
                    _reactions.RemoveAt(i);
                    continue;
                }
                float w = CrowdApplauseRules.Weight(t, r.Seconds);
                if (w <= 0f) continue;
                Apply(r, w, r.Offset + t * r.Speed);
            }
        }

        // She was called away (walking, talking, a story shot): she stops at once and the Animator takes over.
        private static bool Interrupted(Animator animator)
        {
            Transform t = animator.transform;
            for (Transform p = t; p != null; p = p.parent) if (NpcWalk.Walking.Contains(p.gameObject)) return true;
            TalkableNPC npc = t.GetComponentInParent<TalkableNPC>();
            return (npc != null && npc.InConversation) || StoryCinema.With(t);
        }

        // Sample the clip on her, keep its upper-body rotations, put everything back, then blend the upper body towards them.
        private static void Apply(Reaction r, float weight, float time)
        {
            Transform root = r.Animator.transform;
            for (int b = 0; b < r.Bones.Length; b++) r.Saved[b] = r.Bones[b].localRotation;
            r.SavedHips = r.Bones[0].localPosition;
            r.SavedRootPosition = root.localPosition;
            r.SavedRootRotation = root.localRotation;

            float length = Mathf.Max(0.01f, r.Clip.length);
            r.Clip.SampleAnimation(r.Animator.gameObject, Mathf.Repeat(time, length));

            for (int b = 0; b < r.Bones.Length; b++) r.Sampled[b] = r.Bones[b].localRotation;
            for (int b = 0; b < r.Bones.Length; b++)
                r.Bones[b].localRotation = r.Upper[b] > 0f ? Quaternion.Slerp(r.Saved[b], r.Sampled[b], weight * r.Upper[b]) : r.Saved[b];
            r.Bones[0].localPosition = r.SavedHips;
            root.localPosition = r.SavedRootPosition;
            root.localRotation = r.SavedRootRotation;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
