// AI-assisted: Codex, 18.12.2026, clear interrupted poses and transfer active talk across outfit swaps. Reviewer: pending.
// AI-assisted: Claude Code, 22.11.2026, plays the "talking" idle while a conversation is open (Quaternius characters). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// Sets the Animator bool "Talking" while a conversation is running. On an NPC, set Npc to that character's
    /// TalkableNPC (only its own scenes count); on Sahra leave it empty (any scene counts).
    /// </summary>
    public class CharacterTalkAnimation : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [Tooltip("This character's TalkableNPC. Empty for the player: she talks in every scene.")]
        [SerializeField] private TalkableNPC _npc;

        private static readonly int TalkingHash = Animator.StringToHash("Talking");

        /// <summary>The active body's animator (outfit change).</summary>
        public void SetAnimator(Animator animator)
        {
            Set(false);
            _animator = animator;
            Set(_active != null && _active.InConversation);
        }

        private TalkableNPC _active;

        private void OnEnable()
        {
            TalkableNPC.SceneStarted += OnStarted;
            TalkableNPC.SceneEnded += OnEnded;
        }

        private void OnDisable()
        {
            _active = null;
            Set(false);
            TalkableNPC.SceneStarted -= OnStarted;
            TalkableNPC.SceneEnded -= OnEnded;
        }

        private void OnStarted(TalkableNPC npc)
        {
            if (!npc.InConversation || (_npc != null && npc != _npc)) return;
            _active = npc;
            Set(true);
        }

        private void OnEnded(TalkableNPC npc)
        {
            if (_active != npc) return;
            _active = null;
            Set(false);
        }

        private void Set(bool talking)
        {
            if (_animator != null && _animator.runtimeAnimatorController != null) _animator.SetBool(TalkingHash, talking);
        }
    }
}
