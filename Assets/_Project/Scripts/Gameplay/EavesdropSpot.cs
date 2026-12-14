// AI-assisted: Claude Code, 24.11.2026, eavesdrop stop next to a hiding spot: while Sahra hides there and a guard waits at the stop, the guards' exchange plays line by line (from SO_Barks) and gives its clue (Phase 10) (Celestial notice kind: Phase 15, 04.12.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, the clue of the talk counts wherever it is overheard (by the throne the guards' clue was refused: wrong place name). Reviewed by: pending.
using System.Collections;
using System.Linq;
using Ashes.Core;
using Ashes.Data;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// P_EavesdropSpot. Linked to one HidingSpot. Hide there while a guard stands at the stop: the exchange
    /// (about 10 s) plays in the toast; stay hidden until it ends and the clue goes into the journal. Leave early
    /// and it stops.
    /// </summary>
    public class EavesdropSpot : MonoBehaviour
    {
        [SerializeField] private HidingSpot _spot;
        [SerializeField] private BarkTable _barks;
        [SerializeField] private string _barkId = "ch1_guards_lattice";
        [Tooltip("Guards who can be overheard here; at least one must be waiting within the range.")]
        [SerializeField] private GuardAI[] _speakers = new GuardAI[0];
        [SerializeField, Min(1f)] private float _range = 5f;
        [SerializeField, Min(0.5f)] private float _lineSeconds = 3.5f;
        [Tooltip("Hidden this long and no guard came by: the talk is heard through the screen anyway.")]
        [SerializeField, Min(0f)] private float _patience = 4f;
        [SerializeField] private string _holder = "Guards at the lattice screen";

        private Coroutine _listening;

        private void OnEnable() => HidingSpot.HiddenChanged += OnHiddenChanged;

        private void OnDisable()
        {
            HidingSpot.HiddenChanged -= OnHiddenChanged;
            _listening = null;
        }

        private void OnHiddenChanged(HidingSpot spot, bool hidden)
        {
            if (spot != _spot) return;
            if (hidden && _listening == null) _listening = StartCoroutine(Listen());
            else if (!hidden && _listening != null)
            {
                StopCoroutine(_listening);
                _listening = null;
                SpeechView.Clear();
                ToastView.Show("You slip out before they finish.");
            }
        }

        private IEnumerator Listen()
        {
            GameManager game = GameManager.Instance;
            int chapter = game != null && game.Flow.IsRunning ? game.Flow.Chapter : 1;
            BarkData bark = BarkFor(chapter);
            if (bark == null || bark.Chapter != chapter || bark.Lines.Count == 0 || (game != null && game.Journal.FoundIds.Contains(bark.ClueId)))
            {
                if (bark != null && bark.Chapter == chapter) ToastView.Show("They have nothing new to say here.", NoticeKind.Plain);
                _listening = null;
                yield break;
            }
            var poll = new WaitForSeconds(0.25f);
            // Chapter 5: nobody talks while the king's servant is watching Sahra.
            if (KingsServant.Watching) { ToastView.Show("The king's servant is watching you. Nobody will talk near him."); _listening = null; yield break; }
            // Merve 07.12 "day 6 listen the guards part does not work": the guards' route can keep them away, so after a short
            // wait the voices come through the screen anyway.
            float until = Time.time + _patience;
            if (!GuardHere()) ToastView.Show("Stay still. Somebody is coming.", NoticeKind.Plain);
            while (!GuardHere() && Time.time < until) yield return poll;
            foreach (string line in bark.Lines)
            {
                SpeechView.Say(line); // Merve 06.12: talk goes in the middle text box, the clue notice stays top right
                yield return new WaitForSeconds(Mathf.Max(_lineSeconds, SpeechRules.Seconds(line)));
            }
            if (game != null && !string.IsNullOrWhiteSpace(bark.ClueId)) 
            {
                ClueAddResult result = game.AddClue(bark.ClueId); // no holder: whoever talks here, she heard it
                Debug.Log("[Ashes Clue] Overheard at " + name + ": " + bark.ClueId + " " + result);
            }
            _listening = null;
        }

        /// <summary>
        /// The exchange heard here this chapter (Phase 13): one of the ids in Bark Id ("ch1_guards_lattice|ch2_guards_searchhour")
        /// for this chapter, otherwise the chapter's first eavesdrop in SO_Barks.
        /// </summary>
        private BarkData BarkFor(int chapter)
        {
            if (_barks == null) return null;
            foreach (string id in (_barkId ?? "").Split('|', ','))
            {
                BarkData listed = _barks.Find(id.Trim());
                if (listed != null && listed.Chapter == chapter) return listed;
            }
            return _barks.Rows.FirstOrDefault(b => b.Chapter == chapter && !string.IsNullOrWhiteSpace(b.ClueId));
        }

        private bool GuardHere()
        {
            // Chapter 5: two nobles in the Throne Hall, no guards (an empty speaker list means the talkers are always there).
            if (_speakers == null || _speakers.Length == 0) return true;
            foreach (GuardAI guard in _speakers)
            {
                if (guard == null || !guard.isActiveAndEnabled) continue;
                bool waiting = guard.IsStationary || guard.WaitingAt != null;
                if (waiting && (guard.transform.position - transform.position).sqrMagnitude <= _range * _range) return true;
            }
            return false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.42f, 0.12f, 0.18f, 0.5f); // Burgundy
            Gizmos.DrawWireSphere(transform.position, _range);
        }
    }
}
