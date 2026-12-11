// AI-assisted: Claude Code, 01.12.2026, Chapter 7 The Pyre (level-design §10): six soul embers in the ghost palace; each replays a line Sahra really said in its chapter and one piece of Zafir's confession from the fire; with the last one the night ends (no guards, no fail state, any order). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using System.Linq;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>Plain rules for the soul embers (Edit Mode testable).</summary>
    public static class EmberRules
    {
        public const int Count = 6;
        public const int Chapter = 7;

        public static string Flag(int ember) => "ember_" + ember;

        /// <summary>The goal line while gathering: "Gather the six embers of her soul (2 / 6)".</summary>
        public static string Goal(int gathered) => "Gather the six embers of her soul (" + gathered + " / " + Count + ")";

        public static bool AllGathered(int gathered) => gathered >= Count;

        /// <summary>The memory line: what Sahra said in that chapter, or the ember's own words when nothing was saved.</summary>
        public static string Memory(string said, string fallback) => string.IsNullOrWhiteSpace(said) ? fallback : "You: \"" + said.Trim() + "\"";

        /// <summary>Zafir's confession from the fire, one piece per ember (pre-written; check against the Master Lore; the generated version comes later).</summary>
        public static readonly string[] Confession =
        {
            "Zafir, from the fire: \"I took your knife back so you'd keep coming after me. That was the plan. Then it wasn't.\"",
            "Zafir, from the fire: \"Every rehearsal I told myself I was watching a mark. I was watching you.\"",
            "Zafir, from the fire: \"I recommended you to the king. I thought it would get me closer to him. It got him closer to you.\"",
            "Zafir, from the fire: \"The letters went to the ones who sent me. I never wrote your name in them. Not once.\"",
            "Zafir, from the fire: \"I mended your cord with my own hands. You should have run the moment you saw it.\"",
            "Zafir, from the fire: \"Come back out, Little Ember. You promised. Burn the whole sky down if you have to.\"",
        };
    }

    /// <summary>P_SoulEmber (Chapter 7 only; ChapterDressing hides it otherwise). Walk into it to gather it.</summary>
    [RequireComponent(typeof(Collider))]
    public class SoulEmber : MonoBehaviour
    {
        [SerializeField, Range(1, 6)] private int _ember = 1;
        [Tooltip("Whose memory: the chapter whose line Sahra said (1 the knife, 2 the rehearsal, 3 the dances, 4 the letters, 5 the cord, 6 the fall).")]
        [SerializeField, Range(1, 6)] private int _chapter = 1;
        [SerializeField] private string _title = "The knife";
        [SerializeField, TextArea] private string _fallbackMemory = "";

        private static bool _playing;

        public void Configure(int ember, int chapter, string title, string fallback)
        {
            _ember = ember; _chapter = chapter; _title = title; _fallbackMemory = fallback;
        }

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (_playing || other.GetComponentInParent<PlayerMovement>() == null) return;
            GameManager game = GameManager.Instance;
            if (game == null || !game.Flow.IsRunning || game.Flow.Chapter != EmberRules.Chapter || game.HasFlag(EmberRules.Flag(_ember))) return;
            StartCoroutine(Replay(game));
        }

        private IEnumerator Replay(GameManager game)
        {
            _playing = true;
            game.SetFlag(EmberRules.Flag(_ember));
            game.State.PlayerLines.TryGetValue(_chapter, out string said);
            Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.EmberPickup, transform.position);
            ToastView.Show("Ember: " + _title);
            yield return new WaitForSeconds(2.5f);
            SpeechView.Say(EmberRules.Memory(said, _fallbackMemory));
            yield return new WaitForSeconds(4f);
            SpeechView.Say(EmberRules.Confession[Mathf.Clamp(_ember - 1, 0, EmberRules.Confession.Length - 1)]);
            yield return new WaitForSeconds(4.5f);
            foreach (Transform child in transform) child.gameObject.SetActive(false);
            int gathered = Enumerable.Range(1, EmberRules.Count).Count(i => game.HasFlag(EmberRules.Flag(i)));
            _playing = false;
            if (EmberRules.AllGathered(gathered))
            {
                if (DayNightManager.Instance != null) { if (StoryQuests.Instance != null) StoryQuests.Instance.BeginPyre(); else { DayNightManager.Instance.SetGoalOverride(null); DayNightManager.Instance.Advance(); } }
            }
            else if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride(EmberRules.Goal(gathered));
        }
    }
}
