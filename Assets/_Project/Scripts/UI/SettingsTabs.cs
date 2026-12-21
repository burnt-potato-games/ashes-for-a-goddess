// AI-assisted: Codex, 18.12.2026, separate Display tab for window mode. Reviewer: pending.
// AI-assisted: Codex, 18.12.2026, toggle windowed and borderless modes with native Unity resolution persistence. Reviewer: pending.
// AI-assisted: Claude Code, 15.12.2026, the Settings page in three tabs (Audio: master, music, sound effects, voices; Graphics: quality and brightness; AI: online or offline), built at run time from the page's own pieces (polish list B8). Reviewed by: pending.
using System;
using System.Collections.Generic;
using Ashes.Audio;
using Ashes.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>The three tabs of the Settings page.</summary>
    public enum SettingsTab { Audio, Graphics, Display, AI }

    /// <summary>
    /// Added by PauseMenu to its Settings page (Merve 14.12: "Graphics and Audio settings tabs, separate Music / Sound
    /// effects / Voice"). The prefab keeps its built pieces (master volume, the AI radios); this copies them for the new
    /// sliders and radios and lays the page out in tabs, so UI_PauseMenu itself does not change.
    /// </summary>
    public class SettingsTabs : MonoBehaviour
    {
        /// <summary>Layout on the 1920×1080 crescent canvas (centre y, top down), inside the panel's gold frame.</summary>
        public const float TabsY = 262f, RuleY = 300f, FirstRowY = 344f, RowStep = 100f, SliderDrop = 50f;

        private static readonly Color GoldHi = new Color32(0xFB, 0xE6, 0xA8, 0xFF);
        private static readonly Color Pale = new Color32(0xE8, 0xDC, 0xC4, 0xFF);
        private static readonly Color Dim = new Color32(0x9A, 0x8C, 0x74, 0xFF);

        private readonly struct Level
        {
            public readonly Slider Slider;
            public readonly Image Fill;
            public readonly TMP_Text Value;
            public readonly Func<float> Get;
            public readonly Action<float> Set;
            public readonly Func<float, string> Label;
            public readonly float Min, Max;

            public Level(Slider slider, TMP_Text value, Func<float> get, Action<float> set, Func<float, string> label, float min = 0f, float max = 1f)
            {
                Slider = slider;
                Fill = slider != null ? FindChild(slider.transform, "Fill")?.GetComponent<Image>() : null;
                Value = value;
                Get = get;
                Set = set;
                Label = label;
                Min = min;
                Max = max;
            }
        }

        private readonly List<Level> _levels = new List<Level>();
        private readonly Dictionary<SettingsTab, GameObject> _panels = new Dictionary<SettingsTab, GameObject>();
        private readonly Dictionary<SettingsTab, Button> _tabButtons = new Dictionary<SettingsTab, Button>();
        private Button _fullscreen;
        private Image _fullscreenRadio;
        private bool _lastFullscreen;

        private void LateUpdate()
        {
            if (_fullscreen != null && _fullscreen.gameObject.activeInHierarchy && _lastFullscreen != Screen.fullScreen)
                RefreshDisplay();
        }

        private void RefreshDisplay()
        {
            _lastFullscreen = Screen.fullScreen;
            if (_fullscreenRadio != null) _fullscreenRadio.sprite = _lastFullscreen ? _radioOn : _radioOff;
        }

        private static void ToggleDisplay()
        {
            Resolution monitor = Screen.currentResolution;
            bool window = Screen.fullScreen;
            Screen.SetResolution(window ? Mathf.RoundToInt(monitor.width * 0.8f) : monitor.width,
                window ? Mathf.RoundToInt(monitor.height * 0.8f) : monitor.height,
                window ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
            Sfx.Ui(SoundIds.UiClick);
        }

        private readonly List<Button> _qualityButtons = new List<Button>();
        private readonly List<Image> _qualityRadios = new List<Image>();
        private Button _online, _offline;
        private Sprite _radioOn, _radioOff;
        private float _trackPad;
        private SettingsTab _tab = SettingsTab.Audio;

        /// <summary>The tab on show.</summary>
        public SettingsTab Tab => _tab;

        /// <summary>A tab was picked (PauseMenu rebuilds its keyboard order).</summary>
        public event Action TabChanged;

        /// <summary>The headings of the tabs, in order.</summary>
        public static string TabLabel(SettingsTab tab) => tab == SettingsTab.Audio ? "AUDIO" : tab == SettingsTab.Graphics ? "GRAPHICS" : tab == SettingsTab.Display ? "DISPLAY" : "AI";

        /// <summary>The fill of a track for a slider value 0..1 (the track's ends are padding).</summary>
        public static float FillFor(float value01, float trackPad) => trackPad + Mathf.Clamp01(value01) * (1f - 2f * trackPad);

        /// <summary>Lays the page out. master = the built volume slider; online / offline = the built AI radios.</summary>
        public void Build(Slider master, TMP_Text masterValue, Button online, Button offline, Sprite radioOn, Sprite radioOff, float trackPad)
        {
            _online = online;
            _offline = offline;
            _radioOn = radioOn;
            _radioOff = radioOff;
            _trackPad = trackPad;
            Transform page = transform;
            TMP_Text masterLabel = FindChild(page, "VolumeLabel")?.GetComponent<TMP_Text>();
            Transform rule = FindChild(page, "Rule");
            Transform aiLabel = FindChild(page, "AILabel");
            Transform status = FindChild(page, "Status");

            // Tabs, made from the Online radio (its text button) with the radio ring hidden.
            float tabX = ColumnX(online) - 186f;
            foreach (SettingsTab tab in new[] { SettingsTab.Audio, SettingsTab.Graphics, SettingsTab.Display, SettingsTab.AI })
            {
                Button b = Instantiate(online, page);
                b.name = "Tab_" + tab;
                b.onClick.RemoveAllListeners();
                Transform ring = FindChild(b.transform, "Radio");
                if (ring != null) ring.gameObject.SetActive(false);
                TMP_Text t = b.GetComponentInChildren<TMP_Text>(true);
                if (t != null)
                {
                    t.text = TabLabel(tab);
                    t.alignment = TextAlignmentOptions.Center;
                    t.rectTransform.offsetMin = Vector2.zero;
                    t.rectTransform.offsetMax = Vector2.zero;
                    t.characterSpacing = 2f;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    if (masterLabel != null) t.font = masterLabel.font;
                    t.fontSize = 17f;
                }
                var r = (RectTransform)b.transform;
                float w = tab switch
                {
                    SettingsTab.Audio => 88f,
                    SettingsTab.Graphics => 120f,
                    SettingsTab.Display => 108f,
                    _ => 56f
                };
                r.sizeDelta = new Vector2(w, 46f);
                r.anchoredPosition = new Vector2(tabX + w * 0.5f, -TabsY);
                tabX += w;
                SettingsTab chosen = tab;
                b.onClick.AddListener(() => Show(chosen, true));
                b.gameObject.AddComponent<TabOnSelect>().Set(this, chosen);
                _tabButtons[tab] = b;
            }
            if (rule != null) SetY(rule, RuleY);

            GameObject audioPanel = Panel(page, "AudioPanel", SettingsTab.Audio);
            GameObject graphicsPanel = Panel(page, "GraphicsPanel", SettingsTab.Graphics);
            GameObject displayPanel = Panel(page, "DisplayPanel", SettingsTab.Display);
            GameObject aiPanel = Panel(page, "AIPanel", SettingsTab.AI);

            // Audio: the built master row first, then copies of it.
            if (masterLabel != null) { masterLabel.transform.SetParent(audioPanel.transform, false); masterLabel.text = "MASTER"; SetY(masterLabel.transform, FirstRowY); }
            if (masterValue != null) { masterValue.transform.SetParent(audioPanel.transform, false); SetY(masterValue.transform, FirstRowY); }
            if (master != null) { master.transform.SetParent(audioPanel.transform, false); SetY(master.transform, FirstRowY + SliderDrop); }
            AddRow(audioPanel.transform, masterLabel, masterValue, master, "MUSIC", 1, () => GameSettings.Music, v => GameSettings.Music = v, GameSettings.VolumeLabel);
            AddRow(audioPanel.transform, masterLabel, masterValue, master, "SOUND EFFECTS", 2, () => GameSettings.Effects, v => GameSettings.Effects = v, GameSettings.VolumeLabel);
            AddRow(audioPanel.transform, masterLabel, masterValue, master, "VOICES", 3, () => GameSettings.Voice, v => GameSettings.Voice = v, GameSettings.VolumeLabel);

            // Graphics: the quality levels as radios, then brightness.
            TMP_Text quality = masterLabel != null ? Instantiate(masterLabel, graphicsPanel.transform) : null;
            if (quality != null) { quality.name = "QualityLabel"; quality.text = "QUALITY"; SetY(quality.transform, FirstRowY); }
            string[] names = QualitySettings.names;
            for (int q = 0; q < names.Length && online != null; q++)
            {
                Button b = Instantiate(online, graphicsPanel.transform);
                b.name = "Quality_" + q;
                b.onClick.RemoveAllListeners();
                TMP_Text t = b.GetComponentInChildren<TMP_Text>(true);
                if (t != null) t.text = names[q];
                SetY(b.transform, FirstRowY + 48f + 52f * q);
                int level = q;
                b.onClick.AddListener(() => { GameSettings.Quality = level; Sfx.Ui(SoundIds.UiClick); });
                _qualityButtons.Add(b);
                Transform ring = FindChild(b.transform, "Radio");
                _qualityRadios.Add(ring != null ? ring.GetComponent<Image>() : null);
            }
            float brightY = FirstRowY + 48f + 52f * names.Length + 22f;
            if (online != null)
            {
                _fullscreen = Instantiate(online, displayPanel.transform);
                _fullscreen.name = "BorderlessFullscreen";
                _fullscreen.onClick = new Button.ButtonClickedEvent();
                _fullscreen.onClick.AddListener(ToggleDisplay);
                TMP_Text caption = _fullscreen.GetComponentInChildren<TMP_Text>(true);
                if (caption != null) caption.text = "FULLSCREEN";
                Transform ring = FindChild(_fullscreen.transform, "Radio");
                _fullscreenRadio = ring != null ? ring.GetComponent<Image>() : null;
                SetY(_fullscreen.transform, FirstRowY + 54f);
                if (masterLabel != null)
                {
                    TMP_Text heading = Instantiate(masterLabel, displayPanel.transform);
                    heading.text = "WINDOW MODE";
                    SetY(heading.transform, FirstRowY);
                }
            }
            AddRow(graphicsPanel.transform, masterLabel, masterValue, master, "BRIGHTNESS", 0, () => GameSettings.Brightness, v => GameSettings.Brightness = v,
                GameSettings.BrightnessLabel, GameSettings.MinBrightness, GameSettings.MaxBrightness, brightY);

            // AI: the built radios and status, moved up under the tabs.
            if (aiLabel != null) { aiLabel.SetParent(aiPanel.transform, false); SetY(aiLabel, FirstRowY); }
            if (online != null) { online.transform.SetParent(aiPanel.transform, false); SetY(online.transform, FirstRowY + 50f); }
            if (offline != null) { offline.transform.SetParent(aiPanel.transform, false); SetY(offline.transform, FirstRowY + 104f); }
            if (status != null) { status.SetParent(aiPanel.transform, false); SetY(status, FirstRowY + 162f); }

            Show(SettingsTab.Audio, false);
        }

        /// <summary>Shows one tab (sound = picked by the player).</summary>
        public void Show(SettingsTab tab, bool sound)
        {
            if (sound && tab != _tab) Sfx.Ui(SoundIds.JournalTab);
            _tab = tab;
            foreach (KeyValuePair<SettingsTab, GameObject> p in _panels) p.Value.SetActive(p.Key == tab);
            foreach (KeyValuePair<SettingsTab, Button> p in _tabButtons)
            {
                bool on = p.Key == tab;
                ColorBlock c = p.Value.colors;
                c.normalColor = on ? GoldHi : Dim;
                c.highlightedColor = c.selectedColor = GoldHi;
                p.Value.colors = c;
                TMP_Text t = p.Value.GetComponentInChildren<TMP_Text>(true);
                if (t != null) t.fontStyle = on ? FontStyles.Bold | FontStyles.Underline : FontStyles.Normal;
            }
            Refresh();
            TabChanged?.Invoke();
        }

        /// <summary>Next / previous tab (Q and E, or Left and Right on a tab).</summary>
        public void Step(int direction)
        {
            int n = Enum.GetValues(typeof(SettingsTab)).Length;
            Show((SettingsTab)(((int)_tab + direction + n) % n), true);
        }

        /// <summary>The controls of the tab on show, top to bottom, the tab buttons first.</summary>
        public List<Selectable> Controls()
        {
            var list = new List<Selectable>();
            if (_tabButtons.TryGetValue(_tab, out Button tabButton)) list.Add(tabButton);
            switch (_tab)
            {
                case SettingsTab.Audio:
                    foreach (Level l in _levels) if (l.Slider != null && l.Slider.transform.IsChildOf(_panels[SettingsTab.Audio].transform)) list.Add(l.Slider);
                    break;
                case SettingsTab.Graphics:
                    list.AddRange(_qualityButtons);
                    foreach (Level l in _levels) if (l.Slider != null && l.Slider.transform.IsChildOf(_panels[SettingsTab.Graphics].transform)) list.Add(l.Slider);
                    break;
                case SettingsTab.Display:
                    if (_fullscreen != null) list.Add(_fullscreen);
                    break;
                case SettingsTab.AI:
                    if (_online != null) list.Add(_online);
                    if (_offline != null) list.Add(_offline);
                    break;
            }
            return list;
        }

        /// <summary>The tab buttons (Left / Right walk them).</summary>
        public IEnumerable<Button> TabButtons => _tabButtons.Values;

        /// <summary>Reads the settings into the controls.</summary>
        public void Refresh()
        {
            foreach (Level l in _levels)
            {
                float v = l.Get();
                float k = Mathf.InverseLerp(l.Min, l.Max, v);
                if (l.Slider != null) l.Slider.SetValueWithoutNotify(k);
                if (l.Fill != null) l.Fill.fillAmount = FillFor(k, _trackPad);
                if (l.Value != null) l.Value.text = l.Label(v);
            }
            RefreshDisplay();
            int current = GameSettings.Quality;
            for (int q = 0; q < _qualityRadios.Count; q++)
                if (_qualityRadios[q] != null) _qualityRadios[q].sprite = q == current ? _radioOn : _radioOff;
        }

        private GameObject Panel(Transform page, string name, SettingsTab tab)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(page, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            _panels[tab] = go;
            return go;
        }

        private void AddRow(Transform parent, TMP_Text labelModel, TMP_Text valueModel, Slider sliderModel, string heading, int row,
            Func<float> get, Action<float> set, Func<float, string> label, float min = 0f, float max = 1f, float y = -1f)
        {
            if (sliderModel == null) return;
            float top = y >= 0f ? y : FirstRowY + RowStep * row;
            if (labelModel != null)
            {
                TMP_Text l = Instantiate(labelModel, parent);
                l.name = heading + "Label";
                l.text = heading;
                SetY(l.transform, top);
            }
            TMP_Text value = valueModel != null ? Instantiate(valueModel, parent) : null;
            if (value != null) { value.name = heading + "Value"; SetY(value.transform, top); }
            Slider s = Instantiate(sliderModel, parent);
            s.name = heading + "Slider";
            s.onValueChanged.RemoveAllListeners();
            SetY(s.transform, top + SliderDrop);
            s.minValue = 0f;
            s.maxValue = 1f;
            var level = new Level(s, value, get, set, label, min, max);
            s.onValueChanged.AddListener(k => { level.Set(Mathf.Lerp(level.Min, level.Max, k)); Refresh(); });
            _levels.Add(level);
        }

        /// <summary>Puts the master row in the list too (it keeps PauseMenu's own handler for the master volume).</summary>
        public void AddMaster(Slider master, TMP_Text value)
        {
            if (master == null) return;
            _levels.Insert(0, new Level(master, value, () => GameSettings.Volume, v => GameSettings.Volume = v, GameSettings.VolumeLabel));
        }

        private static float ColumnX(Component model) => ((RectTransform)model.transform).anchoredPosition.x;

        private static void SetY(Transform t, float y)
        {
            var r = (RectTransform)t;
            r.anchoredPosition = new Vector2(r.anchoredPosition.x, -y);
        }

        private static Transform FindChild(Transform root, string name)
        {
            if (root == null) return null;
            foreach (Transform c in root.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }
    }
}

namespace Ashes.UI
{
    /// <summary>A settings tab shows as soon as the keys walk onto it (Left / Right along the tabs).</summary>
    public class TabOnSelect : MonoBehaviour, UnityEngine.EventSystems.ISelectHandler
    {
        private SettingsTabs _tabs;
        private SettingsTab _tab;

        public void Set(SettingsTabs tabs, SettingsTab tab) { _tabs = tabs; _tab = tab; }

        public void OnSelect(UnityEngine.EventSystems.BaseEventData eventData)
        {
            if (_tabs != null && _tabs.Tab != _tab) _tabs.Show(_tab, true);
        }
    }
}
