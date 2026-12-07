// AI-assisted: Claude Code, 07.12.2026, plays one act (look around, laugh, dance, kneel) on a character; walking always wins, and in a conversation the talking gestures take turns. Reviewed by: pending.
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>Added in code by PalaceLife to every character and to Sahra.</summary>
    public class CharacterActs : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int Locomotion = Animator.StringToHash("Locomotion");
        public static readonly string[] TalkActs = { "TalkCalm", "TalkWarm", "TalkLively", "TalkListen" };

        private Animator _animator;
        private TalkableNPC _npc;
        private bool _sahra, _talking;
        private float _until, _repeatAt, _idleSince;

        /// <summary>The act playing now (empty = standing or walking).</summary>
        public string Current { get; private set; } = "";

        public static CharacterActs On(GameObject character)
        {
            CharacterActs acts = character.GetComponent<CharacterActs>();
            return acts != null ? acts : character.AddComponent<CharacterActs>();
        }

        private void Awake()
        {
            _npc = GetComponent<TalkableNPC>();
            _sahra = GetComponent<Ashes.Player.PlayerMovement>() != null;
        }

        private void OnEnable()
        {
            TalkableNPC.SceneStarted += OnStarted;
            TalkableNPC.SceneEnded += OnEnded;
            _idleSince = Time.time;
        }

        private void OnDisable()
        {
            TalkableNPC.SceneStarted -= OnStarted;
            TalkableNPC.SceneEnded -= OnEnded;
            Current = "";
            _talking = false;
        }

        private bool Mine(TalkableNPC npc) => _sahra || (_npc != null && npc == _npc);

        private void OnStarted(TalkableNPC npc)
        {
            if (!Mine(npc)) return;
            _talking = true;
            _until = Time.time + Random.Range(0.4f, 1.2f);
        }

        private void OnEnded(TalkableNPC npc)
        {
            if (!Mine(npc)) return;
            _talking = false;
            Stop();
        }

        private Animator Body()
        {
            if (_animator == null || !_animator.isActiveAndEnabled) _animator = GetComponentInChildren<Animator>(); // Sahra's outfits are separate bodies
            return _animator != null && _animator.isActiveAndEnabled && _animator.runtimeAnimatorController != null ? _animator : null;
        }

        /// <summary>Plays an act once or for some seconds (a short clip repeats); false when it can't.</summary>
        public bool Play(string act, float seconds = 0f)
        {
            AnimationClip clip = ActSet.Find(act);
            Animator body = Body();
            if (clip == null || body == null || Walking(body)) return false;
            int state = Animator.StringToHash(ActSet.StatePrefix + act);
            if (!body.HasState(0, state)) return false;
            body.applyRootMotion = false;
            body.CrossFadeInFixedTime(state, 0.35f, 0, 0f);
            Current = act;
            _until = Time.time + Mathf.Max(0.5f, seconds > 0f ? seconds : clip.length - 0.35f);
            _repeatAt = clip.isLooping ? float.MaxValue : Time.time + clip.length - 0.3f;
            return true;
        }

        public void Stop()
        {
            if (Current.Length == 0) return;
            Current = "";
            _idleSince = Time.time;
            Animator body = Body();
            if (body != null && body.HasState(0, Locomotion)) body.CrossFadeInFixedTime(Locomotion, 0.3f, 0);
        }

        private static bool Walking(Animator body) => body.GetFloat(SpeedHash) > 0.15f;

        private void Update()
        {
            Animator body = Body();
            if (body == null) return;
            if (Walking(body))
            {
                Stop();
                _idleSince = Time.time;
                return;
            }
            if (_talking)
            {
                if (Time.time >= _until && !Play(TalkActs[Random.Range(0, TalkActs.Length)], Random.Range(5f, 9f))) _until = Time.time + 2f;
                else if (Current.Length > 0 && Time.time >= _repeatAt) Again(body);
                return;
            }
            if (_sahra && DanceMinigame.Dancing && Current.Length == 0) Play("Dance" + Random.Range(1, 4), 600f);
            if (_sahra && Current.StartsWith("Dance") && !DanceMinigame.Dancing) { Stop(); return; }
            if (Current.Length > 0)
            {
                if (Time.time >= _until) Stop();
                else if (Time.time >= _repeatAt) Again(body);
                return;
            }
            // Sahra left standing for a while: she looks about.
            if (_sahra && !HidingSpot.SahraHidden && Time.time - _idleSince > 9f)
            {
                Play(Random.value < 0.6f ? "LookAround" : "TouchCheek");
                _idleSince = Time.time + 6f;
            }
        }

        private void Again(Animator body)
        {
            AnimationClip clip = ActSet.Find(Current);
            body.CrossFadeInFixedTime(Animator.StringToHash(ActSet.StatePrefix + Current), 0.3f, 0, 0f);
            _repeatAt = Time.time + (clip != null ? clip.length : 2f) - 0.3f;
        }
    }
}
