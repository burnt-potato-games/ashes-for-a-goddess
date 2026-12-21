// AI-assisted: Claude Code, 09.12.2026, Edit Mode tests for the story videos: which Epilogue plays, and that the three clips are in Resources (Phase 14). Reviewed by: pending.
// AI-assisted: Codex, 19.12.2026, verify imported story soundtracks. Review pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Video;

namespace Ashes.Tests
{
    public class StoryVideoTests
    {
        private static AshesSaveData WithZafirAffection(int affection)
        {
            var state = new AshesSaveData();
            state.Values["Zafir"] = new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase) { { "affection", affection } };
            return state;
        }

        [Test]
        public void Epilogue_IsComrade_WithoutASave()
        {
            Assert.AreEqual(StoryVideo.EpilogueComrade, StoryVideo.EpilogueFor(null));
        }

        [Test]
        public void Epilogue_IsComrade_WhenZafirHasNoSavedAffection()
        {
            Assert.AreEqual(StoryVideo.EpilogueComrade, StoryVideo.EpilogueFor(new AshesSaveData()));
        }

        [Test]
        public void Epilogue_IsComrade_Below60()
        {
            Assert.AreEqual(StoryVideo.EpilogueComrade, StoryVideo.EpilogueFor(WithZafirAffection(59)));
        }

        [Test]
        public void Epilogue_IsRomance_At60AndAbove()
        {
            Assert.AreEqual(StoryVideo.EpilogueRomance, StoryVideo.EpilogueFor(WithZafirAffection(60)));
            Assert.AreEqual(StoryVideo.EpilogueRomance, StoryVideo.EpilogueFor(WithZafirAffection(100)));
        }

        [TestCase(StoryVideo.Prologue)]
        [TestCase(StoryVideo.EpilogueRomance)]
        [TestCase(StoryVideo.EpilogueComrade)]
        public void Clip_IsInResources(string path)
        {
            VideoClip clip = Resources.Load<VideoClip>(path);
            Assert.IsNotNull(clip, "Missing video: Resources/" + path);
            Assert.AreEqual(1, clip.audioTrackCount, path);
            Assert.AreEqual(path == StoryVideo.Prologue ? 52.6 : 48.0, clip.length, 0.15, path);
        }
    }
}
