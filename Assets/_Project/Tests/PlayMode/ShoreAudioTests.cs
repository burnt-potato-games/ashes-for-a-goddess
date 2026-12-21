// AI-assisted: Codex, 20.12.2026, verify wading ambience through entry and exit. Reviewer pending.
using System.Collections;
using Ashes.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    public class ShoreAudioTests
    {
        // AI-assisted: Codex, 21.12.2026, verify print pooling, orientation, fade and outdoor gust assets. Reviewer pending.
        [UnityTest]
        public IEnumerator SandPrintsStayInPlaceAndFade()
        {
            Assert.AreEqual(3, SoundBank.Variants(SoundIds.SandGust).Length);
            var actor = new GameObject("Sand test");
            try
            {
                var trail = actor.AddComponent<SandTrail>();
                Vector3 normal = new Vector3(0, 1, .2f).normalized;
                trail.Stamp(Vector3.zero, normal, Vector3.forward, true, false, 1f);
                var root = GameObject.Find("Sahra sand prints").transform;
                var mark = root.GetChild(0).GetComponent<SpriteRenderer>();
                Assert.IsTrue(mark.flipX);
                Assert.IsNotNull(mark.sprite);
                Assert.IsNotNull(mark.sharedMaterial);
                Assert.Greater(Vector3.Dot(-mark.transform.forward, normal), .999f);
                Vector3 at = mark.transform.position;
                actor.transform.position = Vector3.right * 10;
                yield return null;
                Assert.AreEqual(at, mark.transform.position);
                Assert.AreEqual(1f, SandTrail.Opacity(2));
                Assert.AreEqual(.5f, SandTrail.Opacity(5.5f), .001f);
                Assert.AreEqual(0f, SandTrail.Opacity(9));
                for (int i = 0; i < 44; i++)
                    trail.Stamp(Vector3.right * i, Vector3.up, Vector3.forward, false, true, 0f);
                Assert.AreEqual(40, root.childCount);
                actor.SetActive(false);
                Assert.IsFalse(mark.enabled);
            }
            finally { Object.Destroy(actor); }
        }

        [UnityTest]
        public IEnumerator StationaryWadingFadesOutOnExitAndReusesLoop()
        {
            var actor = new GameObject("Shore audio test");
            try
            {
                actor.transform.position = new Vector3(500, 0, 500);
                var steps = actor.AddComponent<Footsteps>();
                steps.SetUp(Footsteps.Walker.Sahra);
                yield return null;
                Assert.AreEqual("Wind_Loop", actor.GetComponent<AudioSource>().clip.name);
                for (int i = 0; i < 5; i++)
                {
                    steps.ReportWaterContact();
                    yield return null;
                }
                var ripple = System.Array.Find(actor.GetComponents<AudioSource>(),
                    s => s.clip.name == "Ripples_Surf_Loop");
                Assert.IsNotNull(ripple);
                Assert.IsTrue(ripple.loop);
                Assert.Greater(ripple.volume, 0f);
                yield return new WaitForSeconds(.5f);
                Assert.AreEqual(0f, ripple.volume);
                yield return new WaitForSeconds(.8f);
                Assert.AreEqual(GameAudio.AmbienceVolume * 2.5f, actor.GetComponent<AudioSource>().volume, .01f);
                steps.ReportWaterContact();
                yield return null;
                Assert.Greater(ripple.volume, 0f);
                Assert.AreEqual(2, actor.GetComponents<AudioSource>().Length);
            }
            finally { Object.Destroy(actor); }
        }
    }
}
