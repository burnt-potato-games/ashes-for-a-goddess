// AI-assisted: Claude Code, 09.12.2026, Edit Mode tests: Zafir's Affection is saved after a talk and loaded into a new brain, so the Epilogue video picks the right route. Reviewed by: pending.
using Ashes.Core;
using Ashes.Data;
using Ashes.Dialogue;
using Ashes.Gameplay;
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class ZafirAffectionSaveTests
    {
        [Test]
        public void Save_WritesZafirsAffection_AndEpilogueFollowsIt()
        {
            var state = new AshesSaveData();
            var brain = new NPCBrain(TestData.Zafir());
            brain.Set(NPCBrain.Affection, 72);

            ConversationController.SaveRouteValue(state, brain);

            Assert.AreEqual(72, state.Values["Zafir"][NPCBrain.Affection]);
            Assert.AreEqual(StoryVideo.EpilogueRomance, StoryVideo.EpilogueFor(state));
        }

        [Test]
        public void Load_GivesANewBrainTheSavedAffection()
        {
            var state = new AshesSaveData();
            var first = new NPCBrain(TestData.Zafir());
            first.Set(NPCBrain.Affection, 64);
            ConversationController.SaveRouteValue(state, first);

            var second = new NPCBrain(TestData.Zafir());
            ConversationController.LoadRouteValue(state, second);

            Assert.AreEqual(64, second.Get(NPCBrain.Affection));
        }

        [Test]
        public void Load_WithoutASavedValue_KeepsTheCardStart()
        {
            var brain = new NPCBrain(TestData.Zafir());
            int start = brain.Get(NPCBrain.Affection);

            ConversationController.LoadRouteValue(new AshesSaveData(), brain);

            Assert.AreEqual(start, brain.Get(NPCBrain.Affection));
        }

        [Test]
        public void Save_IgnoresOtherCharacters()
        {
            CharacterCard card = TestData.Zafir();
            card.Id = "Nura";
            var state = new AshesSaveData();

            ConversationController.SaveRouteValue(state, new NPCBrain(card));

            Assert.IsFalse(state.Values.ContainsKey("Zafir"));
            Assert.IsFalse(state.Values.ContainsKey("Nura"));
        }
    }
}
