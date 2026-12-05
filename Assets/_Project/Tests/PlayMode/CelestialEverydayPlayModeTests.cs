// AI-assisted: Claude Code, 04.12.2026, Play Mode tests for the Celestial everyday UI: the HUD goal line announces with its rule and glint, the Suspicion bar glides, the interact prompt pops in with its keycap, the conversation's pieces rise in, the dance board's notes, hits and misses; optional screenshots (Phase 15 Celestial step 8). Reviewed by: pending.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Ashes.Player;
using Ashes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ashes.Tests
{
    /// <summary>Needs Ashes &gt; UI &gt; Build Celestial Everyday UI. Set ASHES_SHOT_DIR for screenshots (ASHES_SHOWCASE_DIR for a backdrop).</summary>
    public class CelestialEverydayPlayModeTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly List<Object> _made = new List<Object>();
        private Camera _camera;
        private RenderTexture _rt;

        private class FakeTarget : IInteractable
        {
            public string GetInteractPrompt() => "Talk";
            public bool CanInteract(GameObject interactor) => true;
            public void Interact(GameObject interactor) { }
            public void SetInteractionFocus(bool focused) { }
            public Vector3 PromptPosition => Vector3.zero;
        }

        [SetUp]
        public void SetUp()
        {
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _camera = new GameObject("ShotCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.05f, 0.04f, 0.08f);
            _camera.targetTexture = _rt;
            _made.Add(_camera.gameObject);
            string inputs = System.Environment.GetEnvironmentVariable("ASHES_SHOWCASE_DIR");
            string day = string.IsNullOrEmpty(inputs) ? null : Path.Combine(inputs, "scene_day.png");
            if (day == null || !File.Exists(day)) return;
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(day));
            _made.Add(tex);
            var bg = new GameObject("Backdrop", typeof(Canvas));
            _made.Add(bg);
            ToCamera(bg, -100);
            var raw = new GameObject("Picture", typeof(RectTransform), typeof(RawImage));
            raw.transform.SetParent(bg.transform, false);
            var r = (RectTransform)raw.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            raw.GetComponent<RawImage>().texture = tex;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); }
        }

        private void ToCamera(GameObject go, int order)
        {
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = order;
        }

        private GameObject Make(string path, bool toCamera = true)
        {
            GameObject go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            _made.Add(go);
            if (toCamera) ToCamera(go, go.GetComponent<Canvas>().sortingOrder);
            return go;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        private void Shot(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("ASHES_SHOT_DIR");
            if (string.IsNullOrEmpty(folder)) return;
            Canvas.ForceUpdateCanvases();
            _camera.Render();
            RenderTexture.active = _rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        [UnityTest]
        public IEnumerator Hud_AnnouncesTheGoal_AndTheSuspicionBarGlides()
        {
            GameObject hud = Make("Assets/_Project/UI/UI_HUD.prefab");
            yield return null;
            GoalLineView goal = hud.GetComponent<GoalLineView>();
            goal.Show("Why does the other dancer carry a blade?", "Day 1 · Morning");
            Image rule = (Image)typeof(GoalLineView).GetField("_rule", Private).GetValue(goal);
            Assert.IsTrue(goal.Announcing, "a new goal is announced");
            yield return Wait(0.15f);
            Assert.Less(rule.fillAmount, 0.5f, "the rule draws in from the left");
            yield return Wait(GoalLineView.AnnounceSeconds);
            Assert.IsFalse(goal.Announcing);
            Assert.AreEqual(1f, rule.fillAmount, 1e-3f);
            Image moon = (Image)typeof(GoalLineView).GetField("_moonImage", Private).GetValue(goal);
            StringAssert.Contains("MoonPhase4Lit", moon.sprite.name, "Chapter 1's full moon from the Long Count");
            goal.Show("Why does the other dancer carry a blade?", "Day 1 · Morning");
            Assert.IsFalse(goal.Announcing, "the same goal again is not announced");

            SuspicionView eye = hud.GetComponentInChildren<SuspicionView>(true);
            typeof(SuspicionView).GetMethod("OnWatched", Private).Invoke(eye, new object[] { true });
            typeof(SuspicionView).GetMethod("OnChanged", Private).Invoke(eye, new object[] { 0.55f });
            yield return Wait(0.08f);
            Assert.Greater(eye.Shown, 0f);
            Assert.Less(eye.Shown, 0.55f, "the bar glides, it does not jump");
            yield return Wait(SuspicionView.GlideSeconds + 0.3f);
            Assert.AreEqual(0.55f, eye.Shown, 1e-3f);
            Assert.AreEqual(2, hud.GetComponentsInChildren<KeyHintButton>(true).Length, "Tab: Journal and M: Palace Map");
            yield return Wait(0.5f);
            Shot("Celestial_HUD");
        }

        [UnityTest]
        public IEnumerator Prompt_PopsInWithItsKeycap_AndFadesOut()
        {
            GameObject prompt = Make("Assets/_Project/UI/UI_InteractPrompt.prefab", false);
            prompt.transform.position = Vector3.zero;
            prompt.transform.rotation = Quaternion.identity;
            _camera.transform.position = new Vector3(0f, 0f, -0.5f); // in front of the backdrop (1 m)
            _camera.orthographic = true;
            _camera.orthographicSize = 0.36f;
            InteractPromptView view = prompt.GetComponent<InteractPromptView>();
            var target = new FakeTarget();
            typeof(InteractPromptView).GetMethod("Show", Private).Invoke(view, new object[] { target });
            var label = (TMP_Text)typeof(InteractPromptView).GetField("_label", Private).GetValue(view);
            var key = (TMP_Text)typeof(InteractPromptView).GetField("_keyText", Private).GetValue(view);
            var group = (CanvasGroup)typeof(InteractPromptView).GetField("_group", Private).GetValue(view);
            Assert.AreEqual("Talk", label.text, "the key has its own keycap");
            Assert.AreEqual("E", key.text);
            yield return Wait(0.1f);
            Assert.Less(group.alpha, 1f, "pops in");
            yield return Wait(InteractPromptView.PopSeconds);
            Assert.AreEqual(1f, group.alpha, 1e-3f);
            Shot("Celestial_Prompt");
            typeof(InteractPromptView).GetMethod("Show", Private).Invoke(view, new object[] { null });
            yield return Wait(InteractPromptView.FadeSeconds + 0.1f);
            var panel = (GameObject)typeof(InteractPromptView).GetField("_panel", Private).GetValue(view);
            Assert.IsFalse(panel.activeSelf, "fades out, then hides");
            Assert.AreEqual("E: Talk", InteractPromptView.LabelFor("Talk", false), "the plain look keeps \"E: Talk\"");
        }

        [UnityTest]
        public IEnumerator Conversation_PiecesRiseIn_WithGemReplies()
        {
            GameObject ui = Make("Assets/_Project/UI/UI_Conversation.prefab");
            ConversationView view = ui.GetComponent<ConversationView>();
            yield return null;
            void Text(string field, string value) => ((TMP_Text)typeof(ConversationView).GetField(field, Private).GetValue(view)).text = value;
            Text("_titleText", "Chapter I · The Garden of Dusk");
            Text("_goalText", "Why does the other dancer carry a blade?");
            Text("_turnsText", "Turns left: 9");
            Text("_nameText", "Nura");
            Text("_lineText", "You are the new one, then. Keep your eyes low in the Throne Hall, and never stand where Zafir can see your hands.");
            Text("_hintText", "Nura glances toward the lattice screen.");
            var portraits = (List<Sprite>)typeof(ConversationView).GetField("_portraits", Private).GetValue(view);
            var portrait = (Image)typeof(ConversationView).GetField("_portrait", Private).GetValue(view);
            if (portraits.Count > 0) portrait.sprite = portraits.Find(s => s.name.Contains("Nura")) ?? portraits[0];
            var labels = (TMP_Text[])typeof(ConversationView).GetField("_replyLabels", Private).GetValue(view);
            string[] replies = { "Who is Zafir?", "Why should I hide my hands?", "I can look after myself." };
            for (int i = 0; i < 3; i++) labels[i].text = (i + 1) + "  " + replies[i];
            var root = (GameObject)typeof(ConversationView).GetField("_root", Private).GetValue(view);
            root.SetActive(true);
            CelestialRiseIn[] rising = root.GetComponentsInChildren<CelestialRiseIn>();
            Assert.GreaterOrEqual(rising.Length, 6, "heading, turns, portrait, text box and three replies rise in");
            yield return null;
            Assert.IsTrue(System.Array.Exists(rising, r => r.Playing));
            var buttons = (Button[])typeof(ConversationView).GetField("_replyButtons", Private).GetValue(view);
            foreach (Button b in buttons) Assert.IsNotNull(b.GetComponent<CrescentMenuItem>(), "replies are gem buttons");
            yield return Wait(1.3f);
            Assert.IsFalse(System.Array.Exists(rising, r => r.Playing), "all in place");
            UnityEngine.EventSystems.EventSystem es = new GameObject("ES", typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>();
            _made.Add(es.gameObject);
            es.SetSelectedGameObject(buttons[1].gameObject);
            yield return Wait(0.5f);
            Shot("Celestial_Conversation");
        }

        [UnityTest]
        public IEnumerator Dance_BoardRisesIn_NotesLight_HitsFlare_MissesSink()
        {
            GameObject ui = Make("Assets/_Project/UI/UI_Dance.prefab");
            DanceScreenView view = ui.GetComponent<DanceScreenView>();
            view.Open(1);
            yield return Wait(1.5f);
            Image far = view.MakeNote(1);
            far.rectTransform.anchoredPosition = new Vector2(DanceScreenView.LaneX(1), DanceScreenView.NoteY(1.1f, 1.6f));
            view.Approach(far, 1.1f);
            Image near = view.MakeNote(3);
            near.rectTransform.anchoredPosition = new Vector2(DanceScreenView.LaneX(3), DanceScreenView.NoteY(0.1f, 1.6f));
            view.Approach(near, 0.1f);
            Assert.AreNotEqual(far.sprite, near.sprite, "a note near the line lights up");
            Image mid = view.MakeNote(2);
            mid.rectTransform.anchoredPosition = new Vector2(DanceScreenView.LaneX(2), DanceScreenView.NoteY(0.6f, 1.6f));
            Image hit = view.MakeNote(4);
            hit.rectTransform.anchoredPosition = new Vector2(DanceScreenView.LaneX(4), DanceScreenView.HitLineY);
            view.SetScore(92);
            view.Judge(hit, 4, true);
            yield return Wait(0.1f);
            Shot("Celestial_Dance");
            yield return Wait(0.4f);
            Assert.IsTrue(hit == null, "a hit flares, then goes");
            view.Judge(mid, 2, false);
            yield return Wait(0.6f);
            Assert.IsTrue(mid == null, "a miss sinks, then goes");
            Assert.AreEqual("92%", DanceScreenView.ScoreLine(92));
            yield return view.Close();
        }
    }
}
#endif
