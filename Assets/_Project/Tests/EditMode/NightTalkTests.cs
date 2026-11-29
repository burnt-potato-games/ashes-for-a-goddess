// AI-assisted: Claude Code, 24.11.2026, Edit Mode tests for the night rule: side characters don't hold conversations at night, they send Sahra to the Throne Hall (Merve 24.11). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Data;
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class NightTalkTests
    {
        private static SceneCard Scene(string nightLine) => new SceneCard { Id = "Ch1_NuraDay", NightLine = nightLine };

        [Test]
        public void ByDay_SideCharactersTalk()
        {
            Assert.IsNull(ConversationController.NightRefusal(DayPhase.Day, false, Scene("Go to the hall.")));
        }

        [Test]
        public void AtNight_SideCharactersSayTheirNightLine_OrTheGenericOne()
        {
            Assert.AreEqual("Go to the hall.", ConversationController.NightRefusal(DayPhase.Night, false, Scene(" Go to the hall. ")));
            Assert.AreEqual(ConversationController.GenericNightLine, ConversationController.NightRefusal(DayPhase.Night, false, Scene("")));
            Assert.AreEqual(ConversationController.GenericNightLine, ConversationController.NightRefusal(DayPhase.Night, false, null));
        }

        [Test]
        public void AfterTheDance_SideCharactersSendSahraToRest()
        {
            Assert.AreEqual(ConversationController.LateNightLine, ConversationController.NightRefusal(DayPhase.KeyScene, false, Scene("Go to the hall.")));
            Assert.AreEqual(ConversationController.LateNightLine, ConversationController.NightRefusal(DayPhase.Ending, false, Scene("Go to the hall.")));
        }

        [Test]
        public void TheKeyScene_KeepsItsOwnRules()
        {
            foreach (DayPhase phase in new[] { DayPhase.Day, DayPhase.Night, DayPhase.KeyScene, DayPhase.Ending })
                Assert.IsNull(ConversationController.NightRefusal(phase, true, Scene("x")), phase.ToString());
        }

        [Test]
        public void ScenesCsv_NightLineColumn_IsImported()
        {
            string csv = "Id,Chapter,Place,Time,GoalText,Facts,TurnLimit,Characters,Opener,RepeatLine,NightLine\n" +
                         "Ch1_NuraDay,1,Dancers' Quarters,Day,g,f,5,Nura,Hello,Later.,\"Why are you still here? Go, little star.\"\n";
            List<SceneCard> scenes = DataImport.Scenes(csv, "Scene,Id\n", new List<string>());
            Assert.AreEqual("Why are you still here? Go, little star.", scenes[0].NightLine);
        }
    }
}
