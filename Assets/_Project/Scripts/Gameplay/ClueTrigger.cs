// AI-assisted: Claude Code, 01.12.2026, a place that gives a clue when Sahra walks in (Chapter 6 plan checks, level-design §9: the servants' passage behind the King's Chamber curtain, unlocked and swept clean). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Linq;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>P_ClueTrigger: a trigger volume; in its chapter (and by day, if set) it shows a line and adds its clue once.</summary>
    [RequireComponent(typeof(Collider))]
    public class ClueTrigger : MonoBehaviour
    {
        [SerializeField, Range(1, 7)] private int _chapter = 6;
        [SerializeField] private bool _dayOnly = true;
        [SerializeField] private string _clueId = "";
        [SerializeField] private string _holder = "";
        [SerializeField, TextArea] private string _line = "";

        public void Configure(int chapter, bool dayOnly, string clueId, string holder, string line)
        {
            _chapter = chapter; _dayOnly = dayOnly; _clueId = clueId; _holder = holder; _line = line;
        }

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() == null) return;
            GameManager game = GameManager.Instance;
            if (game == null || !ClueTriggerRules.Due(game.Flow.IsRunning ? game.Flow.Chapter : 0, game.Flow.Phase, _chapter, _dayOnly, game.Journal.FoundIds.Contains(_clueId))) return;
            Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.Shine, transform.position, 0.6f);
            if (!string.IsNullOrEmpty(_line)) ToastView.Show(_line);
            game.AddClue(_clueId, _holder);
        }
    }

    public static class ClueTriggerRules
    {
        public static bool Due(int chapter, DayPhase phase, int triggerChapter, bool dayOnly, bool alreadyFound) =>
            chapter == triggerChapter && (!dayOnly || phase == DayPhase.Day) && !alreadyFound;
    }
}
