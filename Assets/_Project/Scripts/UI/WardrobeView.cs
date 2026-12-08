// AI-assisted: Claude Code, 08.12.2026, the wardrobe's choose screen (Merve 08.12: "a small UI, so when we interact with the wardrobe it opens a choose screen out of our 3 dresses"): a card with a picture per dress, arrows or mouse, E or Enter wears it, Esc leaves. Reviewed by: pending.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>Built in code in the conversation screen's frames. The pictures are Resources/Wardrobe/Dress_1..3.</summary>
    public class WardrobeView : MonoBehaviour
    {
        private static readonly Color Gold = new Color(0.79f, 0.64f, 0.36f), Cream = new Color(0.945f, 0.89f, 0.784f), Plum = new Color(0.1f, 0.05f, 0.1f, 0.94f);
        private const float CardWidth = 330f, CardHeight = 620f, Gap = 60f;

        private sealed class Card : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
        {
            public Action Over, Click;
            public RectTransform Rect;
            public Image Glow;
            public bool Open;
            public void OnPointerEnter(PointerEventData e) => Over?.Invoke();
            public void OnPointerClick(PointerEventData e) => Click?.Invoke();
        }

        private readonly List<Card> _cards = new List<Card>();
        private CanvasGroup _group;
        private Action<int> _done;
        private int _at;
        private float _openedAt;

        public static bool IsOpen { get; private set; }

        /// <summary>The next dress that can be worn in this direction (wraps around, skips the ones not hers yet).</summary>
        public static int Step(int at, int direction, int count, int owned)
        {
            owned = Mathf.Clamp(owned, 1, Mathf.Max(1, count));
            return ((at + direction) % owned + owned) % owned;
        }

        /// <summary>Opens the screen; "done" gets the dress chosen, or -1 when she leaves it as it is.</summary>
        public static WardrobeView Open(string[] names, int owned, int wearing, Action<int> done)
        {
            var go = new GameObject("UI_Wardrobe", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            var view = go.AddComponent<WardrobeView>();
            view._done = done;
            view.Build(names, owned, wearing);
            IsOpen = true;
            return view;
        }

        private void OnDestroy() => IsOpen = false;

        private void Build(string[] names, int owned, int wearing)
        {
            _openedAt = Time.unscaledTime;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;

            ConversationView talk = FindFirstObjectByType<ConversationView>(FindObjectsInactive.Include);
            Image kit = talk != null ? talk.DialogueBox : null;
            TMP_FontAsset line = ToastView.Instance != null ? ToastView.Instance.LineFont : null, tag = ToastView.Instance != null ? ToastView.Instance.TagFont : null;

            RectTransform dim = Box(transform, "Dim", Vector2.zero, Vector2.zero);
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.015f, 0.05f, 0.82f);

            Text(transform, "WARDROBE", tag, 42f, Gold, new Vector2(0f, 430f), new Vector2(900f, 60f));
            Text(transform, "Arrows or mouse to look   ·   E or Enter to wear   ·   Esc to leave", line, 24f, Cream, new Vector2(0f, -440f), new Vector2(1200f, 40f));

            float left = -(names.Length - 1) * 0.5f * (CardWidth + Gap);
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                bool open = i < owned;
                RectTransform rect = Box(transform, "Card_" + (i + 1), new Vector2(left + i * (CardWidth + Gap), 0f), new Vector2(CardWidth, CardHeight));
                var card = rect.gameObject.AddComponent<Card>();
                card.Rect = rect;
                card.Open = open;
                card.Over = () => { if (open) _at = index; };
                card.Click = () => { if (open) Finish(index); };

                RectTransform glow = Box(rect, "Glow", Vector2.zero, new Vector2(CardWidth + 8f, CardHeight + 8f));
                card.Glow = glow.gameObject.AddComponent<Image>();
                card.Glow.color = Gold;
                card.Glow.raycastTarget = false;
                RectTransform back = Box(rect, "Back", Vector2.zero, new Vector2(CardWidth, CardHeight));
                back.gameObject.AddComponent<Image>().color = Plum;

                var picture = Resources.Load<Texture2D>("Wardrobe/Dress_" + (i + 1));
                if (picture != null)
                {
                    RectTransform at = Box(rect, "Picture", new Vector2(0f, 38f), new Vector2(CardWidth - 12f, CardHeight - 88f));
                    var raw = at.gameObject.AddComponent<RawImage>();
                    raw.texture = picture;
                    raw.raycastTarget = false;
                    float want = at.sizeDelta.x / at.sizeDelta.y, have = (float)picture.width / picture.height; // filled, not stretched
                    raw.uvRect = have > want ? new Rect((1f - want / have) * 0.5f, 0f, want / have, 1f) : new Rect(0f, (1f - have / want) * 0.5f, 1f, have / want);
                    Rect all = raw.uvRect;
                    raw.uvRect = new Rect(all.x + all.width * 0.05f, all.y + all.height * 0.05f, all.width * 0.9f, all.height * 0.9f); // a little closer
                    raw.color = open ? Color.white : new Color(0.35f, 0.32f, 0.38f, 1f);
                }

                RectTransform plate = Box(rect, "Plate", new Vector2(0f, -CardHeight * 0.5f + 42f), new Vector2(CardWidth - 12f, 72f));
                var frame = plate.gameObject.AddComponent<Image>();
                frame.raycastTarget = false;
                if (kit != null)
                {
                    frame.sprite = kit.sprite;
                    frame.material = kit.material;
                    frame.type = kit.type;
                    frame.color = kit.color;
                    frame.pixelsPerUnitMultiplier = kit.pixelsPerUnitMultiplier;
                }
                else frame.color = Plum;
                string title = open ? char.ToUpperInvariant(names[i][0]) + names[i].Substring(1) : "Not yours yet";
                Text(plate, title, line, 27f, open ? Cream : new Color(0.6f, 0.55f, 0.5f), new Vector2(0f, i == wearing ? 9f : 0f), new Vector2(CardWidth - 66f, 36f));
                if (i == wearing) Text(plate, "wearing", line, 18f, Gold, new Vector2(0f, -17f), new Vector2(CardWidth - 40f, 24f));
                _cards.Add(card);
            }
            _at = Mathf.Clamp(wearing, 0, Mathf.Max(0, Mathf.Min(owned, names.Length) - 1));
        }

        private void Update()
        {
            _group.alpha = Mathf.MoveTowards(_group.alpha, 1f, Time.unscaledDeltaTime * 5f);
            for (int i = 0; i < _cards.Count; i++)
            {
                bool on = i == _at;
                _cards[i].Glow.color = new Color(Gold.r, Gold.g, Gold.b, on ? 1f : 0.25f);
            }
            Keyboard keys = Keyboard.current;
            if (keys == null || Time.unscaledTime - _openedAt < 0.2f) return; // the E that opened it doesn't choose
            int owned = _cards.FindAll(c => c.Open).Count;
            if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) _at = Step(_at, -1, _cards.Count, owned);
            else if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) _at = Step(_at, 1, _cards.Count, owned);
            else if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) Finish(_at);
            else if (keys.escapeKey.wasPressedThisFrame) Finish(-1);
        }

        /// <summary>Wears this dress (or -1: leaves) and closes the screen.</summary>
        public void Finish(int choice)
        {
            Action<int> done = _done;
            if (done == null) return;
            _done = null;
            Destroy(gameObject);
            done(choice);
        }

        private static RectTransform Box(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Text(Transform parent, string words, TMP_FontAsset font, float size, Color color, Vector2 at, Vector2 box)
        {
            var text = Box(parent, "Text", at, box).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = words;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = size * 0.6f;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
        }
    }
}
