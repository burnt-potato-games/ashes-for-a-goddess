// AI-assisted: Codex, 18.12.2026, route titled speakers to their recorded voice before falling back to a body. Reviewer: pending.
// AI-assisted: Claude Code, 07.12.2026, the text box in the middle of the screen for what people say outside conversations (Merve 06.12: barks and eavesdropped talk in the middle, the top right only for announcements and clues). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's voice lines, Sahra's too; one voice per passer-by. Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, Phase 19 Audio pass: sound cues here (murmur under NPC lines, click to go on, door creak and shut, lock turning). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// One spoken line at a time, at the bottom middle of the screen: the speaker's name in gold, the words in
    /// cream. Built in code on the first line (no prefab, no scene object). Waits under conversations, full-screen
    /// moments and the pause menu.
    /// </summary>
    public class SpeechView : MonoBehaviour
    {
        private static SpeechView _instance;

        private readonly Queue<string> _queue = new Queue<string>();
        private Canvas _canvas;
        private CanvasGroup _group;
        private TMP_Text _speaker;
        private GameObject _plate;
        private TMP_Text _line;
        private Coroutine _running;
        private string _last = "";
        private float _lastAt = -100f;

        /// <summary>The line on screen now (empty when none).</summary>
        public static string Current { get; private set; } = "";

        /// <summary>Shows what someone says: "Name: words" or a line of narration with their words in it.</summary>
        public static void Say(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            if (!Application.isPlaying || ToastView.Instance == null)
            {
                Debug.Log("[Ashes Speech] " + line);
                return;
            }
            if (_instance == null) _instance = Build();
            _instance.Enqueue(line.Trim());
        }

        /// <summary>The name of the passer-by Sahra talks to now ("P_Noble_3_F"): whose voice speaks. Null = by the speaker's name.</summary>
        public static string Body;

        /// <summary>Drops the line on screen and the ones waiting (Sahra walked away).</summary>
        public static void Clear()
        {
            if (_instance == null) return;
            _instance.StopAllCoroutines();
            Ashes.Audio.Sfx.StopMurmur();
            _instance._running = null;
            _instance._queue.Clear();
            _instance._group.alpha = 0f;
            Current = "";
        }

        /// <summary>Hidden while the journal or the map is open.</summary>
        public static void Suspend(bool suspended)
        {
            if (_instance != null) _instance._canvas.enabled = !suspended;
        }

        private void OnDestroy()
        {
            if (_instance != this) return;
            _instance = null;
            Current = "";
        }

        private void Enqueue(string line)
        {
            if (ToastRules.IsRepeat(line, Current, _queue, _last, _lastAt, Time.unscaledTime)) return;
            _last = line;
            _lastAt = Time.unscaledTime;
            _queue.Enqueue(line);
            if (_running == null) _running = StartCoroutine(Run());
        }

        private static bool Wait => PauseMenu.GamePaused || ToastView.FullScreenMomentShowing() || Ashes.Gameplay.ConversationController.AnyOpen;

        private IEnumerator Run()
        {
            while (_queue.Count > 0)
            {
                while (Wait) yield return null;
                Current = _queue.Dequeue();
                SpeechRules.Split(Current, out string speaker, out string words);
                _speaker.text = speaker;
                _plate.SetActive(speaker.Length > 0);
                _line.text = words;
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_group.transform);
                float seconds = SpeechRules.Seconds(words);
                // Phase 19 (Merve 11.12: murmurs on every NPC line, one sentence too): the speaker murmurs while the
                // line is read; Sahra herself does not (she is the player).
                // Merve 11.12: her voice lines, also Sahra's own; a passer-by keeps one voice of the body that speaks.
                string person = SpeechRules.VoiceId(speaker);
                if (person != "Sahra" && !string.IsNullOrEmpty(Body) && !Ashes.Audio.AudioRules.HasOwnLines(person)) person = Body;
                if (speaker.Length > 0 && (person != "Sahra" || Ashes.Audio.AudioRules.HasOwnLines("Sahra")))
                    Ashes.Audio.Sfx.Murmur(Ashes.Audio.AudioRules.VoiceFor(person, Ashes.Audio.AudioRules.IsFemale(person)), person,
                        Mathf.Clamp(seconds * 0.75f, 1.2f, 6f));
                for (float t = 0f; t < seconds;)
                {
                    bool hold = Wait;
                    _group.alpha = hold ? 0f : Mathf.Min(Mathf.Clamp01(t / 0.2f), Mathf.Clamp01((seconds - t) / 0.25f));
                    yield return null;
                    if (!hold) t += Time.unscaledDeltaTime;
                }
                _group.alpha = 0f;
            }
            Current = "";
            _running = null;
        }

        private static SpeechView Build()
        {
            var root = new GameObject("UI_Speech", typeof(Canvas), typeof(CanvasScaler));
            var view = root.AddComponent<SpeechView>();
            view._canvas = root.GetComponent<Canvas>();
            view._canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas toast = ToastView.Instance.GetComponentInParent<Canvas>();
            view._canvas.sortingOrder = toast != null ? toast.sortingOrder : 20;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Merve 07.12: the square frame of the conversation screen, not the announcements' plate; the name sits on its own small frame.
            var box = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var rect = (RectTransform)box.transform;
            rect.SetParent(root.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 110f); // clear of the film bars
            rect.sizeDelta = new Vector2(860f, 150f);
            view._group = box.GetComponent<CanvasGroup>();
            view._group.alpha = 0f;
            view._group.blocksRaycasts = false;
            var layout = box.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(56, 56, 34, 26);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            ConversationView talk = FindFirstObjectByType<ConversationView>(FindObjectsInactive.Include);
            Image kit = talk != null ? talk.DialogueBox : null;
            var plate = box.GetComponent<Image>();
            Frame(plate, kit);
            if (kit == null) { Rule(rect, 1f); Rule(rect, 0f); }

            var name = new GameObject("NamePlate", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            name.GetComponent<LayoutElement>().ignoreLayout = true;
            var nameRect = (RectTransform)name.transform;
            nameRect.SetParent(rect, false);
            nameRect.anchorMin = nameRect.anchorMax = new Vector2(0f, 1f);
            nameRect.anchoredPosition = new Vector2(160f, 2f);
            nameRect.sizeDelta = new Vector2(240f, 50f);
            Frame(name.GetComponent<Image>(), kit);
            view._plate = name;
            view._speaker = Text(nameRect, "Speaker", ToastView.Instance.TagFont, 20f, new Color(0.79f, 0.64f, 0.36f)); // Old gold
            RectTransform words = view._speaker.rectTransform;
            words.anchorMin = Vector2.zero;
            words.anchorMax = Vector2.one;
            words.offsetMin = new Vector2(14f, 0f);
            words.offsetMax = new Vector2(-14f, 0f);
            view._speaker.enableAutoSizing = true;
            view._speaker.fontSizeMin = 13f;
            view._speaker.fontSizeMax = 20f;
            view._line = Text(rect, "Line", ToastView.Instance.LineFont, 27f, new Color(0.945f, 0.89f, 0.784f)); // Moon cream
            view._line.enableAutoSizing = true;
            view._line.fontSizeMin = 17f;
            view._line.fontSizeMax = 27f;
            return view;
        }

        private static void Frame(Image image, Image kit)
        {
            image.raycastTarget = false;
            if (kit == null) { image.color = new Color(0.1f, 0.05f, 0.1f, 0.88f); return; } // Night plum
            image.sprite = kit.sprite;
            image.material = kit.material;
            image.type = kit.type;
            image.color = kit.color;
            image.pixelsPerUnitMultiplier = kit.pixelsPerUnitMultiplier;
        }

        private static void Rule(RectTransform box, float y)
        {
            var go = new GameObject("Rule", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)go.transform;
            rect.SetParent(box, false);
            rect.anchorMin = new Vector2(0f, y);
            rect.anchorMax = new Vector2(1f, y);
            rect.sizeDelta = new Vector2(0f, 2f);
            var image = go.GetComponent<Image>();
            image.color = new Color(0.79f, 0.64f, 0.36f, 0.9f);
            image.raycastTarget = false;
        }

        private static TMP_Text Text(RectTransform box, string name, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(box, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
    }

    /// <summary>Plain rules for spoken lines (Edit Mode testable).</summary>
    public static class SpeechRules
    {
        private static readonly Regex Named = new Regex(@"^(?<who>\p{Lu}[\p{L}' ]{1,28})(, from the fire)?: (?<words>.+)$", RegexOptions.Singleline);

        /// <summary>"Vashir: \"Take her.\"" is spoken; a line of narration is not.</summary>
        public static bool IsSpoken(string line) => !string.IsNullOrWhiteSpace(line) && Named.IsMatch(line.Trim());

        public static string VoiceId(string speaker) => speaker switch
        {
            // AI-assisted: Codex, 21.12.2026, keep the same voice through the name reveal. Reviewer pending.
            Ashes.Core.QuestRules.Stranger => "Zafir",
            "You" => "Sahra",
            "Captain Idris" => "Idris",
            "King Vashir" => "Vashir",
            _ => speaker
        };

        public static void Split(string line, out string speaker, out string words)
        {
            Match m = Named.Match((line ?? "").Trim());
            speaker = m.Success ? m.Groups["who"].Value : "";
            words = m.Success ? m.Groups["words"].Value.Trim() : (line ?? "").Trim();
            // The box already says who speaks: no quote marks around the whole line.
            if (m.Success && words.Length > 2 && words[0] == '"' && words[words.Length - 1] == '"' && words.Count(c => c == '"') == 2) words = words.Substring(1, words.Length - 2);
        }

        /// <summary>Reading time: about 17 letters a second, at least 2.4 s.</summary>
        public static float Seconds(string words) => Mathf.Clamp(1f + (words ?? "").Length / 17f, 2.4f, 8f);
    }
}
