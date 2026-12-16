// AI-assisted: Claude Code, 04.12.2026, the kit's journal book "What I have learned": clues sealed in wax with their glyph, id line and NEW tag, filter tabs, the chapter page with its moons and verse; the book opens, the ribbon drops, seals stamp, moons light one by one (Phase 15 Celestial step 9). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, a paper sound when A or D turns the journal's page (polish list B6). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, A and D play the journal's own page sound again (Merve 15.12). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// On UI_RumorJournal (Ashes &gt; UI &gt; Build Journal Book). RumorJournalView opens and closes it and hands it the
    /// journal; A / D (← / →) change the filter tab, W / S (↑ / ↓) scroll the clues. Unscaled time throughout.
    /// </summary>
    public class JournalBookView : MonoBehaviour
    {
        public const int RowsShown = 4;
        public const int MaxTabs = 5;
        public const float MetaLeft = 76f; // the id line starts after the seal (the builder uses the same)

        public enum Seal { Violet, Ruby, Amber, Teal }

        [Header("Book")]
        [SerializeField] private RectTransform _book;
        [SerializeField] private CanvasGroup _bookGroup;
        [SerializeField] private RectTransform _ribbon;
        [Header("Left page")]
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _sub;
        [SerializeField] private RectTransform _tabs;
        [SerializeField] private GameObject _tabTemplate;
        [SerializeField] private RectTransform _rows;
        [SerializeField] private GameObject _rowTemplate;
        [SerializeField] private TMP_Text _empty;
        [SerializeField] private TMP_Text _more;
        [Header("Right page")]
        [SerializeField] private CanvasGroup _chapterGroup;
        [SerializeField] private TMP_Text _chapterLabel;
        [SerializeField] private TMP_Text _chapterTitle;
        [SerializeField] private TMP_Text _nights;
        [SerializeField] private Image[] _moons = new Image[7];
        [SerializeField] private Image _moonGlow;
        [SerializeField] private TMP_Text _verse;
        [SerializeField] private TMP_Text _status;
        [Header("Art")]
        [SerializeField] private Sprite[] _seals = new Sprite[4];
        [SerializeField] private Sprite[] _icons = new Sprite[0];
        [SerializeField] private Sprite _moonFull;
        [SerializeField] private Sprite _moonHalf;
        [SerializeField] private Sprite _moonNew;
        [SerializeField] private Sprite _moonBlood;
        [SerializeField] private Sprite _tabOn;
        [SerializeField] private Sprite _tabOff;

        private static readonly Color TabInk = new Color32(0x4A, 0x1A, 0x0A, 0xFF);
        private static readonly Color TabLit = new Color32(0xFB, 0xE6, 0xA8, 0xFF);

        private readonly List<GameObject> _shownRows = new List<GameObject>();
        private readonly List<GameObject> _shownTabs = new List<GameObject>();
        private List<ClueData> _found = new List<ClueData>();
        private List<ClueData> _catalog = new List<ClueData>();
        private List<string> _filters = new List<string>();
        private ICollection<string> _seen;
        private int _filter;
        private int _first;
        private int _currentMoon = -1;
        private Coroutine _opening;
        private Coroutine _pulse;

        public int Filter => _filter;
        public int FirstRow => _first;
        public IReadOnlyList<string> Filters => _filters;
        public int RowCount => _shownRows.Count;
        public bool Opening => _opening != null;

        // ------------------------------------------------------------------ rules (static, tested in Edit Mode)

        /// <summary>The wax colour for how the clue was learned: talk violet, overheard ruby, the dance amber, found teal.</summary>
        public static Seal SealFor(ClueSource source)
        {
            switch (source)
            {
                case ClueSource.Eavesdrop: return Seal.Ruby;
                case ClueSource.DanceReward: return Seal.Amber;
                case ClueSource.Object: return Seal.Teal;
                default: return Seal.Violet;
            }
        }

        private static readonly (string word, string icon)[] Keywords =
        {
            ("blade", "Dagger"), ("knife", "Dagger"), ("dagger", "Dagger"), ("sword", "Dagger"),
            ("gate", "Gate"), ("candle", "Candle"), ("fountain", "Fountain"), ("lantern", "Lantern"),
            ("bell", "Bell"), ("temple", "Pylon"), ("zenith", "Pylon"), ("letter", "Letter"), ("note", "Letter"),
            ("feather", "Feather"), ("blossom", "Blossom"), ("wine", "Jar"), ("anklet", "Anklet"), ("coin", "Coin"),
            ("cord", "Cord"), ("phoenix", "Phoenix"), ("ember", "Ember"), ("fire", "Ember"), ("chamber", "Lock"),
            ("locked", "Lock"), ("dance", "Dance"), ("moon", "Moon"), ("night", "Moon"), ("watch", "Eye"), ("seen", "Eye"),
        };

        /// <summary>The glyph for a clue: the first thing its words name (blade, gate, candle…), else how it was learned.</summary>
        public static string IconFor(ClueData clue)
        {
            if (clue == null) return "Scroll";
            string text = ((clue.JournalText ?? "") + " " + (clue.Subject ?? "")).ToLowerInvariant();
            foreach ((string word, string icon) in Keywords) if (text.Contains(word)) return icon;
            switch (clue.Source)
            {
                case ClueSource.Eavesdrop: return "Ear";
                case ClueSource.DanceReward: return "Dance";
                case ClueSource.Object: return "Hand";
                default: return "Speak";
            }
        }

        /// <summary>How it was learned, for the id line: "From Nura", "Overheard", "At the dance", "Found".</summary>
        public static string SourceWords(ClueData clue)
        {
            switch (clue.Source)
            {
                case ClueSource.Eavesdrop: return "Overheard";
                case ClueSource.DanceReward: return "At the dance";
                case ClueSource.Object: return "Found";
                default: return string.IsNullOrWhiteSpace(clue.Holder) ? "Heard" : "From " + clue.Holder.Trim();
            }
        }

        /// <summary>The id line under a clue, as in the kit: "C1-02  Overheard · Guards at the lattice screen".</summary>
        public static string MetaLine(ClueData clue, int numberInChapter)
        {
            string id = "C" + clue.Chapter + "-" + numberInChapter.ToString("00");
            string where = clue.Source == ClueSource.Talk || string.IsNullOrWhiteSpace(clue.Holder) ? "" : " · " + clue.Holder.Trim();
            return id + "  " + SourceWords(clue) + where;
        }

        /// <summary>The tab a clue belongs to: who said it (talk), or how it was learned.</summary>
        public static string GroupOf(ClueData clue)
        {
            switch (clue.Source)
            {
                case ClueSource.Eavesdrop: return "Overheard";
                case ClueSource.DanceReward: return "The dance";
                case ClueSource.Object: return "Found";
                default: return string.IsNullOrWhiteSpace(clue.Holder) ? "Heard" : clue.Holder.Trim();
            }
        }

        /// <summary>The tabs: "All" first, then each group in the order its first clue was found (at most MaxTabs in all).</summary>
        public static List<string> FilterKeys(IEnumerable<ClueData> found)
        {
            var keys = new List<string> { "All" };
            foreach (ClueData clue in found)
            {
                string group = GroupOf(clue);
                if (!keys.Contains(group) && keys.Count < MaxTabs) keys.Add(group);
            }
            return keys;
        }

        public static bool Matches(ClueData clue, string key) => key == "All" || GroupOf(clue) == key;

        /// <summary>The kit's moon for chapter c in a book open at chapter current: lived chapters by their moon, tonight blood red, the rest dark.</summary>
        public static string MoonKind(int chapter, int current)
        {
            if (chapter == current) return "Blood";
            if (chapter > current) return "New";
            int phase = LongCount.MoonOf(chapter);
            return phase == 0 ? "New" : phase == 4 || phase == 3 || phase == 5 ? "Full" : "Half";
        }

        /// <summary>The line under the title: "CHAPTER I · NIGHT I OF XXX".</summary>
        public static string SubLine(int chapter) => "CHAPTER " + CrescentLayout.Roman(chapter) + " · NIGHT " + CrescentLayout.Roman(LongCount.NightOf(chapter)) + " OF XXX";

        /// <summary>The clues needed line with a diamond per clue of the chapter (found ◆, missing ◇).</summary>
        public static string Status(int found, int total, int required)
        {
            string pips = "<size=150%>" + string.Join(" ", Enumerable.Range(0, Mathf.Max(total, found)).Select(i => i < found ? "◆" : "◇")) + "</size>";
            string words = required <= 0 ? found + " of " + total + " found"
                : found >= required ? "You know enough. The night may fall."
                : found + " of " + required + " clues needed";
            return pips + "\n<size=80%>" + words + "</size>";
        }

        // ------------------------------------------------------------------ showing

        /// <summary>Fills both pages. seen = clue ids already looked at (the others carry NEW).</summary>
        public void Show(ClueJournal journal, ChapterInfo info, int chapter, ICollection<string> seen)
        {
            _seen = seen;
            _found = journal.FoundIn(chapter).AsEnumerable().Reverse().ToList(); // newest first
            _catalog = journal.CluesIn(chapter).ToList();
            _filters = FilterKeys(_found);
            _filter = Mathf.Clamp(_filter, 0, _filters.Count - 1);
            if (_title != null) _title.text = "What I have learned";
            if (_sub != null) _sub.text = SubLine(chapter);
            BuildTabs();
            BuildRows(false);

            if (_chapterLabel != null) _chapterLabel.text = "CHAPTER " + CrescentLayout.Roman(chapter);
            if (_chapterTitle != null) _chapterTitle.text = info.Title;
            if (_nights != null) _nights.text = LongCount.Remaining(chapter);
            if (_verse != null) _verse.text = string.IsNullOrWhiteSpace(info.Verse) ? info.Question : info.Verse.Replace("|", "\n");
            if (_status != null) _status.text = Status(_found.Count, _catalog.Count, info.RequiredClues);
            _currentMoon = -1;
            for (int i = 0; i < _moons.Length; i++)
            {
                if (_moons[i] == null) continue;
                string kind = MoonKind(i + 1, chapter);
                _moons[i].sprite = kind == "Blood" ? _moonBlood : kind == "Full" ? _moonFull : kind == "Half" ? _moonHalf : _moonNew;
                if (kind == "Blood") _currentMoon = i;
            }
        }

        /// <summary>The opening: the book rises and settles, the ribbon drops, the tabs, seals and moons follow.</summary>
        public void PlayOpen()
        {
            if (!isActiveAndEnabled) return;
            if (_opening != null) StopCoroutine(_opening);
            _opening = StartCoroutine(Open());
            if (_pulse == null) _pulse = StartCoroutine(PulseMoon());
        }

        private void OnDisable()
        {
            _opening = null;
            _pulse = null;
        }

        public void ChangeFilter(int direction)
        {
            if (_filters.Count <= 1) return;
            Sfx.Ui(SoundIds.JournalTab); // Merve 15.12: "journal opening sfx old one was better": the journal's own tab sound, not the pause page
            _filter = (_filter + direction + _filters.Count) % _filters.Count;
            _first = 0;
            BuildTabs();
            BuildRows(true);
        }

        public void SelectFilter(int index)
        {
            if (index < 0 || index >= _filters.Count || index == _filter) return;
            Sfx.Ui(SoundIds.JournalTab);
            _filter = index;
            _first = 0;
            BuildTabs();
            BuildRows(true);
        }

        public void Scroll(int direction)
        {
            int count = _found.Count(c => Matches(c, _filters[_filter]));
            int first = Mathf.Clamp(_first + direction, 0, Mathf.Max(0, count - RowsShown));
            if (first == _first) return;
            Sfx.Ui(SoundIds.JournalScroll, 0.7f);
            _first = first;
            BuildRows(true);
        }

        private void BuildTabs()
        {
            foreach (GameObject t in _shownTabs) if (t != null) Destroy(t);
            _shownTabs.Clear();
            if (_tabTemplate == null || _tabs == null) return;
            for (int i = 0; i < _filters.Count; i++)
            {
                GameObject tab = Instantiate(_tabTemplate, _tabs);
                tab.name = "Tab " + _filters[i];
                tab.SetActive(true);
                bool on = i == _filter;
                string label = _filters[i] == "All" ? "All " + _found.Count : _filters[i];
                var text = tab.GetComponentInChildren<TMP_Text>();
                text.text = label;
                text.color = on ? TabLit : TabInk;
                var image = tab.GetComponent<Image>();
                image.sprite = on ? _tabOn : _tabOff;
                int index = i;
                var button = tab.GetComponent<Button>();
                if (button != null) button.onClick.AddListener(() => SelectFilter(index));
                if (button != null) UISoundHook.Set(button, SoundIds.UiHover, null); // SelectFilter plays the tab sound
                _shownTabs.Add(tab);
            }
        }

        private void BuildRows(bool animate)
        {
            foreach (GameObject r in _shownRows) if (r != null) Destroy(r);
            _shownRows.Clear();
            List<ClueData> list = _found.Where(c => Matches(c, _filters[_filter])).ToList();
            if (_empty != null) _empty.gameObject.SetActive(list.Count == 0);
            if (_empty != null) _empty.text = "Nothing yet. Listen to the palace: its people, its guards, its walls.";
            int shown = 0;
            for (int i = _first; i < list.Count && shown < RowsShown; i++, shown++)
            {
                ClueData clue = list[i];
                GameObject row = Instantiate(_rowTemplate, _rows);
                row.name = "Clue " + clue.Id;
                row.SetActive(true);
                var rect = (RectTransform)row.transform;
                rect.anchoredPosition = new Vector2(0f, -shown * rect.sizeDelta.y);
                Fill(row, clue);
                _shownRows.Add(row);
                if (animate) StartCoroutine(RowIn(row, 0.06f * shown, false));
            }
            if (_more != null)
            {
                bool up = _first > 0, down = _first + RowsShown < list.Count;
                _more.text = up && down ? "▲ ▼  W · S" : up ? "▲  W" : down ? "▼  S" : "";
            }
        }

        // By the texture's name, so it works whether the icon was imported as one sprite or as a sheet ("T_Icon_Eye_0").
        private Sprite IconSprite(string icon) => _icons.FirstOrDefault(s => s != null && s.texture != null && s.texture.name == "T_Icon_" + icon);

        private void Fill(GameObject row, ClueData clue)
        {
            Transform t = row.transform;
            var seal = t.Find("Seal").GetComponent<Image>();
            seal.sprite = _seals[(int)SealFor(clue.Source)];
            var glyph = t.Find("Seal/Glyph").GetComponent<Image>();
            string icon = IconFor(clue);
            glyph.sprite = IconSprite(icon) ?? IconSprite("Scroll");
            t.Find("Text").GetComponent<TMP_Text>().text = RumorJournalView.LetterParts(clue).body;
            int number = _catalog.IndexOf(clue) + 1;
            t.Find("Meta").GetComponent<TMP_Text>().text = MetaLine(clue, Mathf.Max(1, number));
            bool isNew = _seen == null || !_seen.Contains(clue.Id);
            t.Find("Meta/New").gameObject.SetActive(isNew);
            var meta = (RectTransform)t.Find("Meta");
            meta.offsetMin = new Vector2(MetaLeft + (isNew ? 62f : 0f), meta.offsetMin.y); // the NEW tag sits before the id
        }

        // ------------------------------------------------------------------ motion

        private IEnumerator Open()
        {
            Vector2 bookRest = _book.anchoredPosition;
            Vector2 ribbonRest = _ribbon != null ? _ribbon.anchoredPosition : Vector2.zero;
            foreach (GameObject row in _shownRows) Hide(row);
            foreach (GameObject tab in _shownTabs) tab.transform.localScale = Vector3.zero;
            foreach (Image moon in _moons) if (moon != null) moon.rectTransform.localScale = Vector3.zero;
            if (_chapterGroup != null) _chapterGroup.alpha = 0f;
            for (int i = 0; i < _shownRows.Count; i++) StartCoroutine(RowIn(_shownRows[i], 0.42f + 0.1f * i, true));
            const float seconds = 1.6f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = CelestialEase.Celestial.Evaluate(Mathf.Clamp01(t / 0.55f));
                _bookGroup.alpha = k;
                _book.anchoredPosition = bookRest + new Vector2(0f, -26f * (1f - k));
                _book.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, k);
                if (_ribbon != null)
                {
                    float r = Mathf.Clamp01((t - 0.3f) / 0.5f);
                    _ribbon.anchoredPosition = ribbonRest + new Vector2(0f, 90f * (1f - CelestialEase.Ember.Evaluate(r)));
                }
                for (int i = 0; i < _shownTabs.Count; i++)
                {
                    float p = Mathf.Clamp01((t - 0.3f - 0.05f * i) / 0.35f);
                    _shownTabs[i].transform.localScale = Vector3.one * (p <= 0f ? 0f : CelestialEase.Ember.Evaluate(p));
                }
                if (_chapterGroup != null) _chapterGroup.alpha = CelestialEase.Celestial.Evaluate(Mathf.Clamp01((t - 0.35f) / 0.5f));
                for (int i = 0; i < _moons.Length; i++)
                {
                    if (_moons[i] == null) continue;
                    float p = Mathf.Clamp01((t - 0.6f - 0.08f * i) / 0.35f);
                    _moons[i].rectTransform.localScale = Vector3.one * (p <= 0f ? 0f : CelestialEase.Ember.Evaluate(p));
                }
                yield return null;
            }
            _bookGroup.alpha = 1f;
            _book.anchoredPosition = bookRest;
            _book.localScale = Vector3.one;
            if (_ribbon != null) _ribbon.anchoredPosition = ribbonRest;
            foreach (GameObject tab in _shownTabs) if (tab != null) tab.transform.localScale = Vector3.one;
            foreach (Image moon in _moons) if (moon != null) moon.rectTransform.localScale = Vector3.one;
            if (_chapterGroup != null) _chapterGroup.alpha = 1f;
            _opening = null;
        }

        private static void Hide(GameObject row)
        {
            var group = row.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = 0f;
        }

        // A row rises in; a NEW clue's wax seal stamps down (Ember ease, a little shake), its glyph then glows in.
        private IEnumerator RowIn(GameObject row, float delay, bool stamp)
        {
            if (row == null) yield break;
            var group = row.GetComponent<CanvasGroup>();
            var rect = (RectTransform)row.transform;
            Vector2 rest = rect.anchoredPosition;
            var seal = (RectTransform)row.transform.Find("Seal");
            var glyph = row.transform.Find("Seal/Glyph").GetComponent<Image>();
            bool isNew = row.transform.Find("Meta/New").gameObject.activeSelf;
            if (group != null) group.alpha = 0f;
            for (float t = 0f; t < delay; t += Time.unscaledDeltaTime) yield return null;
            if (stamp && isNew && row != null) Sfx.Ui(SoundIds.JournalNewSeal, 0.7f);
            const float seconds = 0.6f;
            for (float t = 0f; t < seconds && row != null; t += Time.unscaledDeltaTime)
            {
                float k = CelestialEase.Celestial.Evaluate(Mathf.Clamp01(t / 0.4f));
                if (group != null) group.alpha = k;
                rect.anchoredPosition = rest + new Vector2(0f, -14f * (1f - k));
                if (stamp && isNew)
                {
                    float s = Mathf.Clamp01(t / 0.35f);
                    seal.localScale = Vector3.one * Mathf.LerpUnclamped(1.7f, 1f, CelestialEase.Ember.Evaluate(s));
                    seal.localEulerAngles = new Vector3(0f, 0f, (1f - s) * -18f);
                    glyph.color = new Color(1f, 0.85f, 0.77f, 0.92f * Mathf.Clamp01((t - 0.3f) / 0.3f));
                }
                yield return null;
            }
            if (row == null) yield break;
            if (group != null) group.alpha = 1f;
            rect.anchoredPosition = rest;
            seal.localScale = Vector3.one;
            seal.localEulerAngles = Vector3.zero;
            glyph.color = new Color(1f, 0.85f, 0.77f, 0.92f);
        }

        // Tonight's blood moon glows softly while the book is open.
        private IEnumerator PulseMoon()
        {
            float phase = 0f;
            while (true)
            {
                phase += Time.unscaledDeltaTime / 2.4f;
                if (_moonGlow != null && _currentMoon >= 0 && _moons[_currentMoon] != null)
                {
                    _moonGlow.rectTransform.position = _moons[_currentMoon].rectTransform.position;
                    float k = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f);
                    _moonGlow.color = new Color(1f, 0.45f, 0.5f, Mathf.Lerp(0.15f, 0.55f, k) * (_bookGroup != null ? _bookGroup.alpha : 1f));
                    _moonGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.15f, k);
                }
                yield return null;
            }
        }
    }
}
