// AI-assisted: Claude Code, 25.11.2026, Chapter 2 twist: the afternoon-bell search of the Dancers' Quarters (the knife is gone wherever it was; Zafir is searched and clean) and his closing line by hiding place at the chapter's end (level-design §5, Phase 13). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using Ashes.Core;
using Ashes.Data;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>P_KnifeSearch (one in Palace). Listens to the journal and the phase; runs only in Chapter 2.</summary>
    public class KnifeSearch : MonoBehaviour
    {
        [SerializeField] private AudioSource _bell;

        private GameManager _game;

        private IEnumerator Start()
        {
            while (GameManager.Instance == null) yield return null;
            _game = GameManager.Instance;
            _game.Journal.ClueAdded += OnClueAdded;
            _game.Flow.PhaseChanged += OnPhaseChanged;
        }

        private void OnDestroy()
        {
            if (_game == null) return;
            _game.Journal.ClueAdded -= OnClueAdded;
            _game.Flow.PhaseChanged -= OnPhaseChanged;
        }

        private bool InChapter => _game != null && _game.Flow.IsRunning && _game.Flow.Chapter == KnifeRules.Chapter;

        private void OnClueAdded(ClueData clue)
        {
            if (!InChapter || _game.Flow.Phase != DayPhase.Day) return;
            if (KnifeRules.SearchDue(_game.Journal.CountIn(KnifeRules.Chapter), _game.HasFlag(KnifeRules.SearchFlag), _game.HasFlag(_game.Flow.Info.IntroFlag))) StartCoroutine(Search());
        }

        private IEnumerator Search()
        {
            _game.SetFlag(KnifeRules.SearchFlag);
            _game.SetFlag(KnifeRules.KnifeWithZafirFlag);
            Ashes.Audio.Sfx.PlayOn(_bell, Ashes.Audio.SoundIds.BellAfternoon);
            yield return new WaitForSeconds(2f);
            // Merve 25.11: show the search happening, then send Sahra to check her hiding place herself.
            ToastView.Show(KnifeRules.SearchSweepLine);
            ToastView.Show(KnifeRules.ZafirSearchedLine);
            HidingRank rank = KnifeRules.Parse((_game.State.Ch2HidingPlace ?? "").Split(':')[0]);
            DayNightManager dayNight = DayNightManager.Instance;
            if (rank == HidingRank.None)
            {
                ToastView.Show(KnifeRules.SashEmptyLine);
                _game.SetFlag(KnifeRules.CheckedFlag);
                if (dayNight != null) dayNight.SetGoalOverride(KnifeRules.AfterCheckGoal);
            }
            else if (dayNight != null) dayNight.SetGoalOverride(KnifeRules.CheckGoal);
            Debug.Log("[Ashes Knife] Search done; hidden: " + rank);
        }

        // After the rehearsal Zafir gives the knife back; his line depends on where she hid it.
        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            if (!InChapter || phase != DayPhase.Ending) return;
            SpeechView.Say(KnifeRules.ClosingLine(KnifeRules.Parse((_game.State.Ch2HidingPlace ?? "").Split(':')[0])));
            _game.SetFlag(TailRules.KnifeFlag);
        }
    }
}
