// AI-assisted: Claude Code, 05.12.2026, Edit Mode checks for Merve's 05.12 UI notes: a line spammed with E is shown once (repeat cooldown), and upper-casing does not give a dotted İ. Reviewed by: pending.
using System.Globalization;
using Ashes.Core;
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class UiPolishTests
    {
        [Test] public void SameLine_WhileShowing_IsDropped() => Assert.IsTrue(ToastRules.IsRepeat("Go and rest.", "Go and rest.", new string[0], "", -100f, 10f));
        [Test] public void SameLine_Waiting_IsDropped() => Assert.IsTrue(ToastRules.IsRepeat("Go and rest.", "", new[] { "Go and rest." }, "", -100f, 10f));
        [Test] public void SameLine_SoonAfter_IsDropped() => Assert.IsTrue(ToastRules.IsRepeat("Go and rest.", "", new string[0], "Go and rest.", 9f, 10f));
        [Test] public void SameLine_Later_Shows() => Assert.IsFalse(ToastRules.IsRepeat("Go and rest.", "", new string[0], "Go and rest.", 1f, 10f));
        [Test] public void OtherLine_Shows() => Assert.IsFalse(ToastRules.IsRepeat("New clue", "Go and rest.", new string[0], "Go and rest.", 9f, 10f));

        [Test]
        public void UpperCase_NoDottedI_EvenOnTurkishWindows()
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                GameCulture.UseInvariant();
                Assert.AreEqual("HISTORY", "History".ToUpper());
            }
            finally { CultureInfo.CurrentCulture = before; }
        }
    }
}
