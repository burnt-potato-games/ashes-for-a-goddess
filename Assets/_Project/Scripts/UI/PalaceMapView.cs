// AI-assisted: Codex, 18.12.2026, location-aware desert and palace pages with mouse and keyboard navigation. Reviewer: pending.
// AI-assisted: Claude Code, 04.12.2026, the Celestial palace map (M): the kit's chart of Sama'zar with our rooms on its pins, "you are here", sealed places with their reason on a parchment (Phase 15 Celestial step 6c). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the Crimson Zenith is open by day, shut at night and open for the festival (polish list C4). Reviewed by: pending.
using System;
using System.Collections;
using System.Collections.Generic;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Level;
using Ashes.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ashes.UI
{
    // AI-assisted: Codex, 19.12.2026, render the compass through the same RawImage path as the map. Reviewer: pending.
    internal static class MapCompassRose
    {
        public static Texture2D Draw()
        {
            const int size = 252;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
            {
                name = "Compass rose", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            var pixels = new Color32[size * size];
            Color32 gold = new Color32(245, 207, 135, 255), bronze = new Color32(168, 111, 54, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - size / 2) / 2, dy = (y + 0.5f - size / 2) / 2;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dx, dy);
                int ray = Mathf.RoundToInt(angle * 4 / Mathf.PI);
                float offset = angle - ray * Mathf.PI / 4;
                float along = r * Mathf.Cos(offset), across = r * Mathf.Sin(offset);
                float reach = ray % 2 == 0 ? 62 : 35;
                Color32 ink = default;
                if (r >= 52 && r <= 54 || r >= 42 && r <= 43) ink = gold;
                if (r >= 45 && r <= 50 && Mathf.Abs(Mathf.Sin(angle * 16)) < 0.32f) ink = bronze;
                if (Mathf.Abs(across) < 10 * (1 - along / reach))
                    ink = across < 0 ? gold : ray == 0 ? new Color32(220, 78, 38, 255) : bronze;
                if (r < 7) ink = r > 4 ? gold : new Color32(98, 31, 24, 255);
                pixels[y * size + x] = ink;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }

    /// <summary>The places on the palace map (the kit's eight pins, given our rooms).</summary>
    public enum MapPlace
    {
        RooftopTerrace,
        ThroneHall,
        CrimsonZenith,
        KingsChamber,
        GardenOfDusk,
        DancersQuarters,
        CityGate,
        LanternHouse,
        CarriageRoad,
        Landmark,
    }

    /// <summary>
    /// UI_PalaceMap (Celestial kit 10_Components/09_PalaceMap). M in exploration opens and closes it (Esc closes too);
    /// Sahra stands still and the cursor is free while it is open. The kit's chart and constellation routes, a pin per
    /// place (open gold, sealed grey, "you are here" glowing), labels in Cinzel; hovering a sealed pin shows why on the
    /// kit's parchment.
    /// </summary>
    public class PalaceMapView : MonoBehaviour
    {
        [Serializable]
        public class Pin
        {
            public MapPlace Place;
            public Image Image;
            public TMP_Text Label;
            public RectTransform Rect;
            [NonSerialized] public string Name;
            [NonSerialized] public Vector3 World;
            [NonSerialized] public float Scale = 0.7f;
            [NonSerialized] public Image Chip;
        }

        [SerializeField] private GameObject _panel;
        [SerializeField] private Pin[] _pins = new Pin[0];
        [SerializeField] private Sprite _pinOpen;
        [SerializeField] private Sprite _pinSealed;
        [SerializeField] private Sprite _pinHere;
        [SerializeField] private Image _hereGlow;
        [SerializeField] private RectTransform _notice;
        [SerializeField] private TMP_Text _noticeText;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private float _hereRange = 45f;

        private InputAction _toggle;
        private InputAction _close;
        private PlayerInputRouter _input;
        private PlayerMovement _player;
        private Coroutine _pulse;
        private CursorLockMode _cursorBefore;
        private bool _cursorVisibleBefore;

        public bool IsOpen => _panel != null && _panel.activeSelf;

        /// <summary>The place shown as "you are here" (null when Sahra is nowhere known).</summary>
        public MapPlace? Here { get; private set; }

        // ------------------------------------------------------------------ rules

        public static string LabelOf(MapPlace place)
        {
            switch (place)
            {
                case MapPlace.RooftopTerrace: return "ROOFTOP TERRACE";
                case MapPlace.ThroneHall: return "THRONE HALL";
                case MapPlace.CrimsonZenith: return "CRIMSON ZENITH";
                case MapPlace.KingsChamber: return "KING'S CHAMBER";
                case MapPlace.GardenOfDusk: return "GARDEN OF DUSK";
                case MapPlace.DancersQuarters: return "DANCERS' QUARTERS";
                case MapPlace.CityGate: return "GUARD POST · CITY GATE";
                case MapPlace.CarriageRoad: return "CARRIAGE ROAD";
                default: return "LANTERN HOUSE";
            }
        }

        /// <summary>
        /// Why a place is sealed now, or null when it is open. The King's Chamber opens only when its zone does (Chapters 3
        /// and 6, at night); the City Gate while its door is locked; the temple for the festival (Chapter 7); the Lantern
        /// House lies beyond the walls.
        /// </summary>
        public static string SealedReason(MapPlace place, int chapter, bool kingsChamberOpen, bool gateLocked, bool zenithOpen = false)
        {
            switch (place)
            {
                case MapPlace.KingsChamber:
                    return kingsChamberOpen ? null : "The King's Chamber is sealed. No dancer enters unless the king sends for her.";
                case MapPlace.CityGate:
                    return gateLocked ? "The City Gate is barred. The guards let no one out of Sama'zar." : null;
                case MapPlace.CrimsonZenith:
                    return chapter >= 7 || zenithOpen ? null : ZenithShutLine;
                case MapPlace.LanternHouse:
                    return "The Lantern House lies beyond the palace walls.";
                default:
                    return null;
            }
        }

        /// <summary>Shown when the Crimson Zenith's doors are shut (map and door).</summary>
        public const string ZenithShutLine = "The Crimson Zenith is shut for the night. Its doors open at dawn for prayer, and wide for the Festival of the Long Flame.";

        /// <summary>
        /// Merve 14.12 "crimson zenith was not actually sealed though... should we seal it? add some doors to the entrance?":
        /// its doors (ZenithDoors) stand open by day for the court's prayers, are shut at night, and stay open for the festival (Chapter 7).
        /// </summary>
        public static bool ZenithOpenByRule(int chapter, DayPhase phase) => chapter >= 7 || phase == DayPhase.Day;

        /// <summary>The King's Chamber's default rule (RestrictedZone): open in Chapters 3 and 6 at night and in the key scene.</summary>
        public static bool KingsChamberOpenByRule(int chapter, DayPhase phase)
        {
            return (chapter == 3 || chapter == 6) && (phase == DayPhase.Night || phase == DayPhase.KeyScene);
        }

        /// <summary>The map place of a room.</summary>
        public static MapPlace? PlaceOf(RoomId room)
        {
            switch (room)
            {
                case RoomId.DancersQuarters: return MapPlace.DancersQuarters;
                case RoomId.GardenOfDusk:
                case RoomId.GardenOfDawn: return MapPlace.GardenOfDusk;
                case RoomId.GuardPost:
                case RoomId.CityGate: return MapPlace.CityGate;
                case RoomId.ThroneHall: return MapPlace.ThroneHall;
                case RoomId.KingsChamber: return MapPlace.KingsChamber;
                case RoomId.RooftopTerrace: return MapPlace.RooftopTerrace;
                case RoomId.Temple: return MapPlace.CrimsonZenith;
                default: return null;
            }
        }

        // ------------------------------------------------------------------ the level picture (Merve 10.12)

        /// <summary>The part of the level on the map picture: x from left to right, y is world z (north up).</summary>
        public static readonly Rect WorldArea = new Rect(-135f, -445f, 320f, 540f);

        /// <summary>The palace bounds for the detailed page.</summary>
        public static readonly Rect InsetArea = new Rect(-42f, -425f, 96f, 158f);

        // AI-assisted: Codex, 19.12.2026, orient each page along the route from its entrance. Reviewer: pending.
        public static readonly Vector2 MainSize = new Vector2(816f, 816f * 540f / 320f);
        // AI-assisted: Codex, 19.12.2026, center both pages and the caravan route. Reviewer: pending.
        private const float CaravanZ = -89f;
        public static readonly Vector2 MainCenter = new Vector2(0f, -64f);
        public static readonly Vector2 InsetSize = new Vector2(816f * 96f / 158f, 816f), InsetCenter = new Vector2(0f, -64f);

        private static Quaternion Orientation(Rect area) =>
            Quaternion.Euler(0f, 0f, area == WorldArea ? 90f : area == InsetArea ? 180f : 0f);

        /// <summary>Where a world spot sits on a map panel (chart px from its centre).</summary>
        public static Vector2 ToMap(Vector3 world, Rect area, Vector2 center, Vector2 size)
        {
            var delta = new Vector2((world.x - area.center.x) / area.width * size.x, (world.z - area.center.y) / area.height * size.y);
            if (area == WorldArea)
                delta.y = (world.z - CaravanZ) * size.y * 0.5f /
                    (world.z < CaravanZ ? CaravanZ - area.yMin : area.yMax - CaravanZ);
            return center + (Vector2)(Orientation(area) * delta);
        }

        public static bool Inside(Vector3 world, Rect area) => area.Contains(new Vector2(world.x, world.z));

        /// <summary>Where a place is when the level has no MAP markers (the prefab on its own, tests).</summary>
        public static Vector3? WorldOf(MapPlace place)
        {
            switch (place)
            {
                case MapPlace.ThroneHall: return new Vector3(1.6f, -56f, -361f);
                case MapPlace.KingsChamber: return new Vector3(2.4f, -49f, -393.3f);
                case MapPlace.DancersQuarters: return new Vector3(26.3f, -56f, -413f);
                case MapPlace.GardenOfDusk: return new Vector3(1f, -63f, -325.2f);
                case MapPlace.CrimsonZenith: return new Vector3(163.7f, -54.6f, 57.5f);
                case MapPlace.CityGate: return new Vector3(0.4f, -58f, -232.6f);
                case MapPlace.CarriageRoad: return new Vector3(-114f, -66.3f, -89f);
                default: return null;
            }
        }

        /// <summary>
        /// The label for one of Merve's MAP markers: a note in brackets goes, the apostrophe of "Dancers'" is added and the
        /// typo "TEMPLE OF LAST THE SPRING" reads "TEMPLE OF THE LAST SPRING".
        /// </summary>
        public static string MarkerLabel(string objectName)
        {
            string s = objectName;
            int bracket = s.IndexOf('(');
            if (bracket >= 0) s = s.Substring(0, bracket);
            s = s.Trim().ToUpperInvariant();
            if (s.StartsWith("MAP_")) s = RoomName(s.Substring(4)).ToUpperInvariant();
            if (s == "TEMPLE OF LAST THE SPRING") s = "TEMPLE OF THE LAST SPRING";
            if (s == "DANCERS QUARTERS") s = "DANCERS' QUARTERS";
            return s;
        }

        /// <summary>The map place (with its sealed rule) a marker stands for, or Landmark for the rest.</summary>
        public static MapPlace PlaceOfMarker(string label)
        {
            switch (label)
            {
                case "KING'S CHAMBER": return MapPlace.KingsChamber;
                case "THE CRIMSON ZENITH": return MapPlace.CrimsonZenith;
                case "GATE OF SAMA'ZAR":
                case "GATES OF SAMA'ZAR": return MapPlace.CityGate;
                case "THRONE HALL": return MapPlace.ThroneHall;
                case "GARDEN OF DUSK": return MapPlace.GardenOfDusk;
                case "DANCERS' QUARTERS": return MapPlace.DancersQuarters;
                case "CARAVAN REST": return MapPlace.CarriageRoad;
                default: return MapPlace.Landmark;
            }
        }

        /// <summary>"Room_HallOfDancers" → "Hall Of Dancers"; one name ("Room_Zafir") → "Zafir's Room".</summary>
        public static string RoomName(string objectName)
        {
            string s = objectName.StartsWith("Room_") ? objectName.Substring(5) : objectName;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '_') { sb.Append(' '); continue; }
                if (i > 0 && char.IsUpper(c) && s[i - 1] != '_' && !char.IsUpper(s[i - 1])) sb.Append(' ');
                sb.Append(c);
            }
            string name = sb.ToString();
            return name.Contains(" ") ? name : name + "'s Room";
        }

        /// <summary>
        /// Puts each label beside its pin where it covers no other label or pin: below, above, right, left, then further
        /// out. Returns the label centres. Pins are (position, size) boxes; labels are sizes.
        /// </summary>
        public static Vector2[] PlaceLabels(Vector2[] pins, Vector2[] labelSizes, Vector2 pinSize)
        {
            var placed = new List<Rect>();
            foreach (Vector2 p in pins) placed.Add(new Rect(p.x - pinSize.x * 0.5f, p.y, pinSize.x, pinSize.y));
            var result = new Vector2[pins.Length];
            for (int i = 0; i < pins.Length; i++)
            {
                Vector2 s = labelSizes[i], p = pins[i];
                Vector2[] tries =
                {
                    new Vector2(0, -s.y * 0.5f - 4), new Vector2(0, pinSize.y + s.y * 0.5f + 4),
                    new Vector2(pinSize.x * 0.5f + s.x * 0.5f + 6, pinSize.y * 0.45f), new Vector2(-pinSize.x * 0.5f - s.x * 0.5f - 6, pinSize.y * 0.45f),
                    new Vector2(0, -s.y * 1.5f - 8), new Vector2(0, pinSize.y + s.y * 1.5f + 8),
                    new Vector2(pinSize.x * 0.5f + s.x * 0.5f + 6, pinSize.y * 0.45f - s.y - 4), new Vector2(-pinSize.x * 0.5f - s.x * 0.5f - 6, pinSize.y * 0.45f - s.y - 4),
                    new Vector2(pinSize.x * 0.5f + s.x * 0.5f + 6, pinSize.y * 0.45f + s.y + 4), new Vector2(-pinSize.x * 0.5f - s.x * 0.5f - 6, pinSize.y * 0.45f + s.y + 4),
                };
                Vector2 best = p + tries[0];
                foreach (Vector2 t in tries)
                {
                    Vector2 c = p + t;
                    var r = new Rect(c - s * 0.5f, s);
                    bool free = true;
                    foreach (Rect o in placed) if (o.Overlaps(r)) { free = false; break; }
                    if (free) { best = c; break; }
                }
                placed.Add(new Rect(best - s * 0.5f, s));
                result[i] = best;
            }
            return result;
        }

        private bool _built;
        private Image _hereMarker, _desertTab, _palaceTab;
        private GameObject _desertFrame, _palaceFrame, _palaceOutline;
        private RectTransform _compass;
        private Texture2D _roseTexture;
        private readonly List<Pin> _mapped = new List<Pin>();
        public bool PalacePage { get; private set; }
        private RectTransform _hereTag;

        private static readonly Color32 InkColour = new Color32(0x3A, 0x22, 0x0E, 0xFF);
        private static readonly Color32 SealedInk = new Color32(0x6E, 0x62, 0x5A, 0xFF);

        // Puts the level picture and the palace close-up on the chart, a pin per MAP marker (palace markers in the close-up),
        // and the "you are here" marker; the kit's made-up routes go. Without MAP markers the prefab's pins move to their
        // places instead. Nothing happens if the picture is missing.
        private void BuildLevelLayer()
        {
            _built = true;
            var picture = Resources.Load<Texture2D>("Map/T_PalaceMap");
            Transform chart = _panel != null ? _panel.transform.Find("Chart") : null;
            if (picture == null || chart == null) return;
            Transform routes = chart.Find("Routes");
            if (routes != null) routes.gameObject.SetActive(false);
            int at = routes != null ? routes.GetSiblingIndex() + 1 : 1;

            RawImage main = Panel(chart, "LevelMap", MainCenter, MainSize, picture, new Rect(0, 0, 1, 1), at);
            // Share the same seam as ToMap. Each side fills half the chart before rotation.
            float split = (CaravanZ - WorldArea.yMin) / WorldArea.height;
            main.uvRect = new Rect(0, 0, 1, split);
            main.rectTransform.sizeDelta = new Vector2(MainSize.x, MainSize.y * 0.5f);
            main.rectTransform.anchoredPosition = Vector2.down * (MainSize.y * 0.25f);
            RawImage north = Instantiate(main, main.transform.parent);
            north.name = "NorthernDesert";
            north.uvRect = new Rect(0, split, 1, 1 - split);
            north.rectTransform.anchoredPosition = -main.rectTransform.anchoredPosition;
            Rect uv = new Rect((InsetArea.x - WorldArea.x) / WorldArea.width, (InsetArea.y - WorldArea.y) / WorldArea.height,
                InsetArea.width / WorldArea.width, InsetArea.height / WorldArea.height);
            RawImage close = Panel(chart, "PalaceInset", InsetCenter, InsetSize, picture, uv, main.transform.parent.GetSiblingIndex() + 1);
            int above = close.transform.parent.GetSiblingIndex() + 1;

            main.transform.parent.localRotation = Orientation(WorldArea);
            close.transform.parent.localRotation = Orientation(InsetArea);
            Vector2 a = ToMap(new Vector3(InsetArea.xMin, 0, InsetArea.yMin), WorldArea, MainCenter, MainSize);
            Vector2 b = ToMap(new Vector3(InsetArea.xMax, 0, InsetArea.yMax), WorldArea, MainCenter, MainSize);
            RectTransform box = Box(chart, "InsetFrame", (a + b) * 0.5f, Vector2.Max(a, b) - Vector2.Min(a, b), new Color(0.55f, 0.2f, 0.08f, 0.95f), 3f, above);
            _desertFrame = main.transform.parent.gameObject;
            _palaceFrame = close.transform.parent.gameObject;
            _palaceOutline = box.gameObject;
            Image palaceLink = box.gameObject.AddComponent<Image>();
            palaceLink.color = new Color(0.5f, 0.24f, 0.06f, 0.05f);
            Button openPalace = box.gameObject.AddComponent<Button>();
            openPalace.targetGraphic = palaceLink;
            openPalace.onClick.AddListener(() => ShowPage(true));
            TMP_Text template = null;
            foreach (Pin pin in _pins) if (pin.Label != null) { template = pin.Label; break; }
            if (template == null) return;
            BuildCompass(chart, template);
            _desertTab = PageButton(chart, template, false);
            _palaceTab = PageButton(chart, template, true);
            Pin model = _pins.Length > 0 ? _pins[0] : null;
            var markers = new List<(string label, Vector3 world)>();
            GameObject mapRoot = GameObject.Find("MARKERS/MAP");
            if (mapRoot != null)
            {
                var seen = new HashSet<string>();
                foreach (Transform t in mapRoot.transform)
                {
                    string label = MarkerLabel(t.name);
                    if (label.Length > 0 && seen.Add(label)) markers.Add((label, t.position));
                }
            }
            var pins = _mapped;
            if (markers.Count > 0 && model != null && model.Image != null)
            {
                foreach (Pin old in _pins)
                {
                    if (old.Image != null) old.Image.gameObject.SetActive(false);
                    if (old.Label != null) old.Label.gameObject.SetActive(false);
                }
                var keep = new List<Pin>(_pins);
                foreach (var m in markers)
                {
                    var pin = new Pin { Place = PlaceOfMarker(m.label), Name = m.label, World = m.world };
                    pin.Image = Instantiate(model.Image, chart);
                    pin.Image.name = "Pin_" + m.label.Replace(" ", "");
                    pin.Image.gameObject.SetActive(true);
                    var trigger = pin.Image.GetComponent<EventTrigger>();
                    if (trigger != null) DestroyImmediate(trigger);
                    pin.Rect = pin.Image.rectTransform;
                    pin.Label = Instantiate(template, chart);
                    pin.Label.name = "Label_" + m.label.Replace(" ", "");
                    pin.Label.gameObject.SetActive(true);
                    AddHover(pin);
                    keep.Add(pin);
                    pins.Add(pin);
                }
                _pins = keep.ToArray();
            }
            else
            {
                foreach (Pin pin in _pins)
                {
                    Vector3? world = WorldOf(pin.Place);
                    if (pin.Image != null) pin.Image.gameObject.SetActive(world != null);
                    if (pin.Label != null) pin.Label.gameObject.SetActive(world != null);
                    if (world == null) continue;
                    pin.World = world.Value;
                    pins.Add(pin);
                }
            }

            // Pin positions (palace pins in the close-up, smaller), then labels where nothing covers them.
            foreach (bool inset in new[] { false, true })
            {
                var group = pins.FindAll(p => Inside(p.World, InsetArea) == inset);
                if (group.Count == 0) continue;
                float scale = inset ? 0.55f : 0.62f;
                var spots = new Vector2[group.Count];
                var sizes = new Vector2[group.Count];
                for (int i = 0; i < group.Count; i++)
                {
                    Pin pin = group[i];
                    spots[i] = inset ? ToMap(pin.World, InsetArea, InsetCenter, InsetSize) : ToMap(pin.World, WorldArea, MainCenter, MainSize);
                    pin.Scale = scale;
                    if (pin.Rect != null) pin.Rect.anchoredPosition = spots[i];
                    pin.Label.text = pin.Name ?? LabelOf(pin.Place);
                    pin.Label.fontSize = 19f;
                    pin.Label.fontStyle |= FontStyles.Bold;
                    pin.Label.alignment = TextAlignmentOptions.Center;
                    pin.Label.enableWordWrapping = false;
                    pin.Label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    Vector2 pref = pin.Label.GetPreferredValues(pin.Label.text);
                    sizes[i] = new Vector2(pref.x + 18f, pref.y + 6f);
                    pin.Label.rectTransform.sizeDelta = sizes[i];
                }
                Vector2[] spotsOut = PlaceLabels(spots, sizes, new Vector2(52.5f * scale / 0.7f, 70.7f * scale / 0.7f));
                for (int i = 0; i < group.Count; i++)
                {
                    float limit = (inset ? InsetSize.x : MainSize.y) * 0.5f - sizes[i].x * 0.5f - 8f;
                    if (limit > 0) spotsOut[i].x = Mathf.Clamp(spotsOut[i].x, -limit, limit);
                    group[i].Label.rectTransform.anchoredPosition = spotsOut[i];
                    group[i].Chip = Chip(group[i].Label, sizes[i]);
                }
            }

            // "You are here": a glowing pin at Sahra's real spot with a tag, and a glow in the close-up when she is in the palace.
            _hereMarker = new GameObject("YouAreHere", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _hereMarker.transform.SetParent(chart, false);
            _hereMarker.sprite = _pinHere;
            _hereMarker.SetNativeSize();
            _hereMarker.rectTransform.sizeDelta *= 0.8f;
            _hereMarker.rectTransform.pivot = new Vector2(0.5f, 0.21f);
            _hereMarker.raycastTarget = false;
            TMP_Text tag = Instantiate(template, _hereMarker.transform);
            tag.name = "Tag";
            tag.gameObject.SetActive(true); // the template may be one of the hidden prefab labels
            tag.text = "YOU ARE HERE";
            tag.fontSize = 15f;
            tag.fontStyle |= FontStyles.Bold;
            tag.alignment = TextAlignmentOptions.Center;
            tag.enableWordWrapping = false;
            tag.color = new Color32(0xFF, 0xF1, 0xC8, 0xFF);
            tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tag.rectTransform.pivot = new Vector2(0.5f, 0f);
            Vector2 tagSize = tag.GetPreferredValues(tag.text) + new Vector2(18f, 6f);
            tag.rectTransform.sizeDelta = tagSize;
            tag.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            var tagBack = Plain(tag.transform.parent, "TagBack", Vector2.zero, tagSize, new Color(0.48f, 0.12f, 0.06f, 0.92f), tag.transform.GetSiblingIndex());
            tagBack.rectTransform.anchorMin = tagBack.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tagBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            tagBack.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            _hereTag = tag.rectTransform;
            if (_hereGlow != null)
            {
                _hereGlow.rectTransform.sizeDelta = new Vector2(150f, 150f);

            }
            if (_notice != null) _notice.SetAsLastSibling();
        }

        // A dark backing with a gold edge, and the picture (or part of it) on it.
        private static RawImage Panel(Transform chart, string name, Vector2 center, Vector2 size, Texture picture, Rect uv, int index)
        {
            Image back = Plain(chart, name + "_Frame", center, size + new Vector2(14f, 14f), new Color(0.86f, 0.68f, 0.32f, 1f), index);
            Image inner = Plain(back.transform, "Rim", Vector2.zero, size + new Vector2(6f, 6f), new Color(0.16f, 0.1f, 0.05f, 1f), 0);
            var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(back.transform, false);
            image.texture = picture;
            image.uvRect = uv;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        private static Image Plain(Transform parent, string name, Vector2 at, Vector2 size, Color colour, int index)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.transform.SetSiblingIndex(Mathf.Min(index, parent.childCount - 1));
            image.color = colour;
            image.raycastTarget = false;
            image.rectTransform.anchoredPosition = at;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        // An empty frame drawn with four strips.
        private static RectTransform Box(Transform parent, string name, Vector2 at, Vector2 size, Color colour, float width, int index)
        {
            var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(parent, false);
            box.SetSiblingIndex(index);
            box.anchoredPosition = at;
            box.sizeDelta = size;
            Vector2 h = size * 0.5f;
            Plain(box, "Top", new Vector2(0, h.y), new Vector2(size.x, width), colour, 0);
            Plain(box, "Bottom", new Vector2(0, -h.y), new Vector2(size.x, width), colour, 0);
            Plain(box, "Right", new Vector2(h.x, 0), new Vector2(width, size.y), colour, 0);
            Plain(box, "Left", new Vector2(-h.x, 0), new Vector2(width, size.y), colour, 0);
            return box;
        }

        // A parchment chip with a thin ink edge behind a label, so it reads on sand, stone and water.
        private static Image Chip(TMP_Text label, Vector2 size)
        {
            Transform parent = label.transform.parent;
            int index = label.transform.GetSiblingIndex();
            Image edge = Plain(parent, label.name + "_Edge", label.rectTransform.anchoredPosition, size + new Vector2(4f, 4f), new Color(0.36f, 0.22f, 0.1f, 0.9f), index);
            Image chip = Plain(edge.transform, "Chip", Vector2.zero, size, new Color(0.98f, 0.92f, 0.77f, 0.95f), 0);
            return edge;
        }

        // Moves the "you are here" marker and glows to Sahra's spot; hidden when she is off the map.
        private void BuildCompass(Transform chart, TMP_Text template)
        {
            // The former static north arrow is baked into the chart background.
            if (chart.Find("Background") is Transform background)
                background.gameObject.SetActive(false);
            var rose = new GameObject("Compass", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            rose.texture = _roseTexture = MapCompassRose.Draw();
            rose.raycastTarget = false;
            _compass = rose.rectTransform;
            _compass.SetParent(chart, false);
            _compass.sizeDelta = new Vector2(126, 126);
            foreach (char direction in "NESW")
            {
                TMP_Text letter = Instantiate(template, _compass);
                letter.gameObject.SetActive(true);
                letter.name = letter.text = direction.ToString();
                letter.fontSize = 20;
                letter.fontStyle = FontStyles.Bold;
                letter.characterSpacing = 0;
                letter.color = direction == 'N' ? new Color32(255, 224, 154, 255) : new Color32(202, 164, 101, 255);
                letter.raycastTarget = false;
                letter.alignment = TextAlignmentOptions.Center;
                letter.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                letter.rectTransform.sizeDelta = new Vector2(36, 32);
                letter.rectTransform.anchoredPosition = Quaternion.Euler(0, 0, -90 * (letter.transform.GetSiblingIndex())) * Vector3.up * 78;
            }
        }

        private Image PageButton(Transform chart, TMP_Text template, bool palace)
        {
            Image face = Plain(chart, palace ? "PalaceTab" : "DesertTab",
                new Vector2(palace ? 143f : -143f, 400f), new Vector2(274f, 54f), Color.clear, chart.childCount);
            face.raycastTarget = true;
            Button button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(() => ShowPage(palace));
            TMP_Text caption = Instantiate(template, face.transform);
            caption.gameObject.SetActive(true);
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = caption.rectTransform.offsetMax = Vector2.zero;
            caption.alignment = TextAlignmentOptions.Center;
            caption.fontSize = 23f;
            caption.fontStyle = FontStyles.Bold;
            caption.characterSpacing = 3f;
            caption.text = palace ? "PALACE    [D]" : "[A]    DESERT";
            caption.raycastTarget = false;
            return face;
        }

        public void ShowPage(bool palace)
        {
            if (_desertFrame == null) return;
            if (IsOpen && palace != PalacePage) Sfx.Ui(SoundIds.UiClick);
            PalacePage = palace;
            if (_notice != null) _notice.gameObject.SetActive(false);
            _desertFrame.SetActive(!palace);
            _palaceOutline.SetActive(!palace);
            _palaceFrame.SetActive(palace);
            if (_compass != null)
            {
                _compass.anchoredPosition = new Vector2((palace ? InsetSize.x : MainSize.y) / 2 + 128, -372);
                _compass.localRotation = Orientation(palace ? InsetArea : WorldArea);
                foreach (Transform letter in _compass) letter.localRotation = Quaternion.Inverse(_compass.localRotation);
            }
            foreach (Image tab in new[] { _desertTab, _palaceTab })
            {
                bool selected = (tab == _palaceTab) == palace;
                Color gold = new Color32(245, 211, 142, 255), ink = new Color32(50, 29, 34, 255);
                tab.color = selected ? gold : ink;
                TMP_Text text = tab.GetComponentInChildren<TMP_Text>(true);
                text.color = selected ? Color.black : gold;
            }
            foreach (Pin pin in _mapped)
            {
                bool show = Inside(pin.World, InsetArea) == palace;
                if (pin.Image != null) pin.Image.gameObject.SetActive(show);
                if (pin.Label != null) pin.Label.gameObject.SetActive(show);
                if (pin.Chip != null) pin.Chip.gameObject.SetActive(show);
            }
            PlaceHere();
        }

        private void PlaceHere()
        {
            if (_hereMarker == null) return;
            Rect area = PalacePage ? InsetArea : WorldArea;
            bool visible = _player != null && Inside(_player.transform.position, area);
            _hereMarker.gameObject.SetActive(visible);
            if (_hereGlow != null) _hereGlow.gameObject.SetActive(visible);
            if (!visible) return;
            Vector2 point = ToMap(_player.transform.position, area, PalacePage ? InsetCenter : MainCenter, PalacePage ? InsetSize : MainSize);
            if (_hereGlow != null)
            {
                _hereGlow.rectTransform.anchoredPosition = point;
                _hereGlow.transform.SetAsLastSibling();
            }
            _hereMarker.rectTransform.anchoredPosition = point;
            _hereMarker.transform.SetAsLastSibling();
            if (_notice != null) _notice.SetAsLastSibling();
        }

        private void Awake()
        {
            _toggle = new InputAction("OpenMap", InputActionType.Button, "<Keyboard>/m");
            _toggle.performed += _ => Toggle();
            _close = new InputAction("CloseMap", InputActionType.Button, "<Keyboard>/escape");
            _close.performed += _ => Close();
            if (_panel != null) _panel.SetActive(false);
            if (_notice != null) _notice.gameObject.SetActive(false);
            foreach (Pin pin in _pins) AddHover(pin);
        }

        private void OnEnable() => _toggle.Enable();

        private void OnDisable()
        {
            _toggle.Disable();
            if (IsOpen) Close();
        }

        private void OnDestroy()
        {
            if (_roseTexture != null) Destroy(_roseTexture);
            _toggle?.Dispose();
            _close?.Dispose();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (_panel == null || IsOpen || WardrobeView.IsOpen) return;
            if (_input == null) _input = FindAnyObjectByType<PlayerInputRouter>();
            if (_input != null && _input.Mode != InputMode.Exploration) return; // not in talks, the dance or the pause menu
            RumorJournalView journal = FindAnyObjectByType<RumorJournalView>();
            if (journal != null && journal.IsOpen) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerMovement>();
            PalacePage = _player != null && Inside(_player.transform.position, InsetArea);
            Refresh();
            _panel.SetActive(true);
            Sfx.Ui(SoundIds.MapOpen);
            if (Here != null) Sfx.Ui(SoundIds.MapYouAreHere, 0.6f);
            _close.Enable();
            if (_player != null) _player.SetGameplayInputEnabled(false);
            if (ToastView.Instance != null) ToastView.Instance.Suspend(true);
            _cursorBefore = Cursor.lockState;
            _cursorVisibleBefore = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (_pulse != null) StopCoroutine(_pulse);
            _pulse = StartCoroutine(Pulse());
        }

        public void Close()
        {
            if (_panel == null || !IsOpen) return;
            Sfx.Ui(SoundIds.MapClose);
            _panel.SetActive(false);
            _close.Disable();
            if (_notice != null) _notice.gameObject.SetActive(false);
            if (_player != null) _player.SetGameplayInputEnabled(true);
            if (ToastView.Instance != null) ToastView.Instance.Suspend(false);
            Cursor.lockState = _cursorBefore;
            Cursor.visible = _cursorVisibleBefore;
            _pulse = null;
        }

        /// <summary>Sets every pin from the game's state (sealed or open, and where Sahra is).</summary>
        public void Refresh()
        {
            GameManager game = GameManager.Instance;
            int chapter = game != null && game.Flow != null && game.Flow.IsRunning ? game.Flow.Chapter : 1;
            DayPhase phase = game != null && game.Flow != null ? game.Flow.Phase : DayPhase.Day;
            RestrictedZone zone = FindKingsChamber();
            bool kingsOpen = zone != null ? zone.IsOpen : KingsChamberOpenByRule(chapter, phase);
            bool gateLocked = false;
            foreach (LockedDoor door in FindObjectsByType<LockedDoor>(FindObjectsSortMode.None)) gateLocked |= door.IsLocked;
            if (!_built) BuildLevelLayer();
            bool levelMap = _hereMarker != null;
            Here = FindHere(chapter, zone);
            if (_title != null) _title.text = "SAMA'ZAR · NIGHT " + CrescentLayout.Roman(LongCount.NightOf(chapter));

            foreach (Pin pin in _pins)
            {
                bool sealedNow = SealedReason(pin.Place, chapter, kingsOpen, gateLocked, ZenithOpenByRule(chapter, phase)) != null;
                bool here = !levelMap && Here == pin.Place;
                if (pin.Image != null)
                {
                    pin.Image.sprite = here ? _pinHere : sealedNow ? _pinSealed : _pinOpen;
                    pin.Image.SetNativeSize();
                    pin.Image.rectTransform.sizeDelta *= pin.Scale > 0f ? pin.Scale : 0.7f;
                    pin.Image.rectTransform.pivot = new Vector2(0.5f, here ? 0.21f : 0.04f); // the "here" art has its pulse ring below the pin
                }
                if (pin.Label != null)
                {
                    pin.Label.text = (pin.Name ?? LabelOf(pin.Place)) + (here ? "  ·  <size=80%>YOU ARE HERE</size>" : "");
                    pin.Label.color = levelMap ? (sealedNow ? new Color32(0x6E, 0x62, 0x5A, 0xFF) : new Color32(0x3A, 0x22, 0x0E, 0xFF)) // ink on the parchment
                        : sealedNow ? new Color32(0x8A, 0x84, 0x96, 0xFF) : here ? new Color32(0xFB, 0xE6, 0xA8, 0xFF) : new Color32(0xF6, 0xED, 0xD2, 0xF0);
                }
                if (here && _hereGlow != null && pin.Rect != null) _hereGlow.rectTransform.anchoredPosition = pin.Rect.anchoredPosition;
            }
            if (levelMap) ShowPage(PalacePage);
            else if (_hereGlow != null) _hereGlow.gameObject.SetActive(Here != null);
        }

        private static RestrictedZone FindKingsChamber()
        {
            foreach (RestrictedZone z in FindObjectsByType<RestrictedZone>(FindObjectsSortMode.None)) if (z.Room == RoomId.KingsChamber) return z;
            return null;
        }

        // The room of the nearest known spot within range: MapLocation markers first, else the fountain, the throne,
        // Sahra's own room and the King's Chamber (inside its zone counts at once).
        private MapPlace? FindHere(int chapter, RestrictedZone kingsZone)
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerMovement>();
            if (_player == null) return null;
            if (kingsZone != null && kingsZone.SahraInside) return MapPlace.KingsChamber;
            Vector3 at = _player.transform.position;
            var anchors = new List<(Vector3 position, MapPlace place)>();
            foreach (MapLocation marker in FindObjectsByType<MapLocation>(FindObjectsSortMode.None))
            {
                MapPlace? place = PlaceOf(marker.Room);
                if (place != null) anchors.Add((marker.transform.position, place.Value));
            }
            if (anchors.Count == 0)
            {
                Add(anchors, GameObject.Find("Fountain"), MapPlace.GardenOfDusk);
                Add(anchors, GameObject.Find("ThroneSpot"), MapPlace.ThroneHall);
                Add(anchors, GameObject.Find("DanceFloor"), MapPlace.ThroneHall);
                PlayerSpawnPoint room = PlayerSpawnPoint.For(chapter);
                if (room != null) anchors.Add((room.transform.position, MapPlace.DancersQuarters));
                if (kingsZone != null) anchors.Add((kingsZone.transform.position, MapPlace.KingsChamber));
            }
            return NearestPlace(at, anchors, _hereRange);
        }

        /// <summary>The place of the nearest anchor within range, or null.</summary>
        public static MapPlace? NearestPlace(Vector3 at, IEnumerable<(Vector3 position, MapPlace place)> anchors, float range)
        {
            MapPlace? best = null;
            float bestDistance = range;
            foreach (var a in anchors)
            {
                float d = Vector3.Distance(at, a.position);
                if (d < bestDistance) { bestDistance = d; best = a.place; }
            }
            return best;
        }

        private static void Add(List<(Vector3, MapPlace)> list, GameObject go, MapPlace place)
        {
            if (go != null) list.Add((go.transform.position, place));
        }

        // ------------------------------------------------------------------ sealed notice and the "here" glow

        private void AddHover(Pin pin)
        {
            if (pin.Image == null) return;
            pin.Image.raycastTarget = true;
            var trigger = pin.Image.gameObject.GetComponent<EventTrigger>() ?? pin.Image.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => ShowNotice(pin));
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { if (_notice != null) _notice.gameObject.SetActive(false); });
            trigger.triggers.Add(enter);
            trigger.triggers.Add(exit);
        }

        /// <summary>Shows why a pin is sealed on the parchment next to it (nothing for open places).</summary>
        public void ShowNotice(Pin pin)
        {
            if (_notice == null || pin == null) return;
            GameManager game = GameManager.Instance;
            int chapter = game != null && game.Flow != null && game.Flow.IsRunning ? game.Flow.Chapter : 1;
            DayPhase phase = game != null && game.Flow != null ? game.Flow.Phase : DayPhase.Day;
            RestrictedZone zone = FindKingsChamber();
            bool kingsOpen = zone != null ? zone.IsOpen : KingsChamberOpenByRule(chapter, phase);
            bool gateLocked = false;
            foreach (LockedDoor door in FindObjectsByType<LockedDoor>(FindObjectsSortMode.None)) gateLocked |= door.IsLocked;
            string reason = SealedReason(pin.Place, chapter, kingsOpen, gateLocked, ZenithOpenByRule(chapter, phase));
            Sfx.Ui(reason != null ? SoundIds.MapPinSealed : SoundIds.MapPinHover, 0.6f);
            _notice.gameObject.SetActive(reason != null);
            if (reason == null) return;
            if (_noticeText != null) _noticeText.text = "<color=#7A2A2A><b>SEALED</b></color>\n" + reason;
            Vector2 p = pin.Rect != null ? pin.Rect.anchoredPosition : Vector2.zero;
            // Beside the pin (right if there is room, else left), kept on the chart, clear of the pin and its label.
            _notice.anchoredPosition = NoticeAt(p);
        }

        /// <summary>Where the sealed parchment goes for a pin at p (canvas px): right of the pin and its label if it fits, else left.</summary>
        public static Vector2 NoticeAt(Vector2 p)
        {
            const float halfWidth = 280f, labelHalf = 125f, edge = 960f - halfWidth; // the longest labels are about 250 px
            float right = Mathf.Min(p.x + labelHalf + halfWidth + 20f, edge);
            float x = right - halfWidth >= p.x + labelHalf ? right : Mathf.Max(p.x - labelHalf - halfWidth - 20f, -edge);
            return new Vector2(x, Mathf.Clamp(p.y, -360f, 360f));
        }

        private IEnumerator Pulse()
        {
            while (IsOpen)
            {
                Keyboard keys = Keyboard.current;
                if (keys != null && keys.aKey.wasPressedThisFrame) ShowPage(false);
                if (keys != null && keys.dKey.wasPressedThisFrame) ShowPage(true);
                if (_hereGlow != null) _hereGlow.color = new Color(1f, 0.75f, 0.4f, 0.35f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f)));
                yield return null;
            }
        }
    }
}
