// AI-assisted: Claude Code, 24.11.2026, the dance floor: at night, E: Dance starts the nightly dance (Phase 11); per-chapter floors (Throne Hall; the King's Chamber for the private dance in Chapter 3) and the audience-first rule (Phase 13, 25.11.2026). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>P_DanceStage. Only at night (before the dance), in its chapters, outside conversations, after the night's audience if any.</summary>
    public class DanceStage : MonoBehaviour, IInteractable
    {
        [SerializeField] private DanceMinigame _dance;

        [Tooltip("After the dance Sahra may stay around the floor (she just performed): guards ignore her within this radius.")]
        [SerializeField, Min(0f)] private float _safeRadius = 14f;

        [Tooltip("Seconds after the dance before any guard watches again.")]
        [SerializeField, Min(0f)] private float _graceSeconds = 4f;

        [Tooltip("Only this chapter (0 = every chapter not listed below).")]
        [SerializeField, Range(0, 7)] private int _onlyChapter;

        [Tooltip("Chapters danced somewhere else (the Throne Hall floor: 3 and 6 are in the King's Chamber).")]
        [SerializeField] private int[] _exceptChapters = new int[0];

        private static readonly List<DanceStage> All = new List<DanceStage>();
        private static float _graceUntil;

        public Vector3 PromptPosition => transform.position + Vector3.up * 1.6f;

        public bool ServesChapter(int chapter) => DanceRules.StageServes(_onlyChapter, _exceptChapters, chapter);

        /// <summary>The floor used in this chapter (null when none).</summary>
        public static DanceStage For(int chapter)
        {
            foreach (DanceStage stage in All) if (stage != null && stage.ServesChapter(chapter)) return stage;
            return null;
        }

        /// <summary>
        /// Merve 24.11: after the dance the throne guard caught her at once. Right after the dance, and while she stays
        /// near the floor, the guards leave the dancer alone; she is only watched once she slips away (to tail Zafir).
        /// </summary>
        public static bool PerformerExcused(Vector3 sahra, Vector3 guard)
        {
            if (Time.time < _graceUntil) return true;
            GameManager game = GameManager.Instance;
            DanceStage stage = For(game != null && game.Flow.IsRunning ? game.Flow.Chapter : 1);
            if (stage == null) return false;
            Vector3 floor = stage.transform.position;
            // Guards around the floor never hunt the King's dancer at night; she is also free near the floor.
            return StealthRules.WithinRadius(floor, guard, stage._safeRadius) || StealthRules.WithinRadius(floor, sahra, stage._safeRadius);
        }

        private void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            DanceMinigame.Finished += OnDanceFinished;
        }

        private void OnDisable()
        {
            DanceMinigame.Finished -= OnDanceFinished;
            All.Remove(this);
        }

        private void OnDanceFinished(DanceOutcome outcome) => _graceUntil = Time.time + _graceSeconds;

        public const string AudienceFirstHint = "First, an audience with the King";

        public string GetInteractPrompt() => AudienceFirst(GameManager.Instance) ? AudienceFirstHint : "Dance";

        // Merve 25.11: at nightfall in Chapter 3 the floor showed nothing; it now says the audience comes first.
        private bool AudienceFirst(GameManager game)
        {
            return game != null && game.Flow.IsRunning && game.Flow.Phase == DayPhase.Night
                   && !ConversationController.NightDanceOpen(game.Flow.Info, game.HasFlag(ConversationController.NightSceneFlag(game.Flow.Chapter)));
        }

        public bool CanInteract(GameObject interactor)
        {
            GameManager game = GameManager.Instance;
            if (!isActiveAndEnabled || _dance == null || DanceMinigame.Dancing || ConversationController.AnyOpen) return false;
            if (game == null || !game.Flow.IsRunning) return true;
            if (AudienceFirst(game)) return true; // shows the hint
            int chapter = game.Flow.Chapter;
            return game.Flow.Phase == DayPhase.Night && ServesChapter(chapter);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            if (AudienceFirst(GameManager.Instance))
            {
                Ashes.UI.ToastView.Show("The king holds audience at the throne. Speak with him first.");
                return;
            }
            _dance.Begin(interactor != null ? interactor.GetComponentInParent<PlayerMovement>() : null);
        }

        public void SetInteractionFocus(bool focused) { }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.79f, 0.64f, 0.36f, 0.5f); // Old gold
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.05f, new Vector3(4f, 0.1f, 4f));
        }
    }

    public static class DanceRules
    {
        /// <summary>The private dances in the King's Chamber (Chapters 3 and 6): no court is watching.</summary>
        public static bool ForTheKingAlone(int chapter) => chapter == 3 || chapter == 6;

        /// <summary>A floor serves its only chapter, or every chapter not in its except list.</summary>
        public static bool StageServes(int onlyChapter, int[] exceptChapters, int chapter)
        {
            if (chapter == StealthRules.GhostChapter) return false; // Merve 06.12: no dance in the ghost palace
            if (onlyChapter > 0) return onlyChapter == chapter;
            return exceptChapters == null || System.Array.IndexOf(exceptChapters, chapter) < 0;
        }
    }
}
