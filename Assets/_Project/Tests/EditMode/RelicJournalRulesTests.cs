// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the Celestial Relic Viewer journal: a clue as a signed letter, the diamonds (Phase 15 Celestial step 6b). Reviewed by: pending.
using Ashes.Data;
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class RelicJournalRulesTests
    {
        [Test]
        public void AClue_BecomesALetter_SignedByWhoSaidIt()
        {
            var nura = new ClueData { JournalText = "Nura: Zafir never misses a dance, and he is never there after it.", Holder = "Nura" };
            (string body, string signer) = RumorJournalView.LetterParts(nura);
            Assert.AreEqual("Zafir never misses a dance, and he is never there after it.", body);
            Assert.AreEqual("Nura", signer);

            var guards = new ClueData { JournalText = "Two guards: someone saw a blade under Zafir's silks.", Holder = "Guards at the lattice screen" };
            Assert.AreEqual("Two guards", RumorJournalView.LetterParts(guards).signer, "the speaker the line names");
            Assert.AreEqual("Someone saw a blade under Zafir's silks.", RumorJournalView.LetterParts(guards).body, "starts with a capital");

            var plain = new ClueData { JournalText = "The north gate opens an hour after the last bell.", Holder = "Captain Idris" };
            (string b, string s) = RumorJournalView.LetterParts(plain);
            Assert.AreEqual("The north gate opens an hour after the last bell.", b);
            Assert.AreEqual("Captain Idris", s, "no 'Speaker:' opening: the holder signs");
        }

        [Test]
        public void Diamonds_ShowFoundAndMissing_WithTheOpenLetterInGold()
        {
            string pips = RumorJournalView.Pips(2, 6, 1);
            Assert.AreEqual(2, CountOf(pips, "◆"), "two found");
            Assert.AreEqual(4, CountOf(pips, "◇"), "four missing");
            StringAssert.Contains("<color=#FBE6A8>◆</color>", pips, "the open letter is gold");
        }

        private static int CountOf(string text, string part)
        {
            int n = 0, i = 0;
            while ((i = text.IndexOf(part, i, System.StringComparison.Ordinal)) >= 0) { n++; i += part.Length; }
            return n;
        }
    }
}
