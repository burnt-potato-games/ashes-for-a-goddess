// AI-assisted: Claude Code, 25.11.2026, Edit Mode tests for Sahra's outfits: the wardrobe's next dress, the rule for when she may change, and the outfit kept in the save and its checkpoint copy (Merve 25.11). Reviewed by: pending.
using Ashes.Core;
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class OutfitTests
    {
        [Test]
        public void Wardrobe_GoesToTheNextDress_AndWraps()
        {
            Assert.AreEqual(2, OutfitRules.Owned(3, false), "the king's silks come in Chapter 4");
            Assert.AreEqual(3, OutfitRules.Owned(3, true));
            Assert.AreEqual(1, OutfitRules.Next(0, 2));
            Assert.AreEqual(0, OutfitRules.Next(1, 2));
            Assert.AreEqual(0, OutfitRules.Valid(5, 2), "a broken save shows the first dress");
        }

        [Test]
        public void ChooseScreen_StepsOnlyThroughHerOwnDresses()
        {
            Assert.AreEqual(1, Ashes.UI.WardrobeView.Step(0, -1, 3, 2), "the gift dress is not hers yet");
            Assert.AreEqual(0, Ashes.UI.WardrobeView.Step(1, 1, 3, 2));
            Assert.AreEqual(2, Ashes.UI.WardrobeView.Step(1, 1, 3, 3));
        }

        [Test]
        public void GiftDress_IsTheThirdOutfit()
        {
            var sahra = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Prefabs/Player/P_Sahra_VRoid.prefab");
            if (sahra == null) Assert.Ignore("P_Sahra_VRoid not built yet.");
            Assert.AreEqual(3, sahra.GetComponent<SahraOutfits>().Count);
            Assert.IsNotNull(sahra.transform.Find("Model_GiftDress"));
            Assert.IsNull(sahra.transform.Find("Model_Silks"));
        }

        [Test]
        public void NoChanging_WhileChased_Tailing_Dancing_OrTalking()
        {
            Assert.IsTrue(OutfitRules.CanChange(0f, false, false, false));
            Assert.IsFalse(OutfitRules.CanChange(12f, false, false, false));
            Assert.IsFalse(OutfitRules.CanChange(0f, true, false, false));
            Assert.IsFalse(OutfitRules.CanChange(0f, false, true, false));
            Assert.IsFalse(OutfitRules.CanChange(0f, false, false, true));
        }

        [Test]
        public void Outfit_IsSaved_AndKeptInTheCheckpointCopy()
        {
            var state = new AshesSaveData { Outfit = 1 };
            Assert.AreEqual(1, state.Clone().Outfit);
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(state);
            Assert.AreEqual(1, Newtonsoft.Json.JsonConvert.DeserializeObject<AshesSaveData>(json).Outfit);
        }
    }
}
