// AI-assisted: Claude Code, 04.12.2026, the Celestial palace map (M): the kit's chart of Sama'zar with our rooms on its pins, "you are here", sealed places with their reason on a parchment (Phase 15 Celestial step 6c). Reviewed by: pending.
using System;
using System.Collections;
using System.Collections.Generic;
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
        public static string SealedReason(MapPlace place, int chapter, bool kingsChamberOpen, bool gateLocked)
        {
            switch (place)
            {
                case MapPlace.KingsChamber:
                    return kingsChamberOpen ? null : "The King's Chamber is sealed. No dancer enters unless the king sends for her.";
                case MapPlace.CityGate:
                    return gateLocked ? "The City Gate is barred. The guards let no one out of Sama'zar." : null;
                case MapPlace.CrimsonZenith:
                    return chapter >= 7 ? null : "The temple of the Crimson Zenith opens for the Festival of the Long Flame.";
                case MapPlace.LanternHouse:
                    return "The Lantern House lies beyond the palace walls.";
                default:
                    return null;
            }
        }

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
        public static readonly Rect WorldArea = new Rect(-190f, -450f, 320f, 390f);

        /// <summary>The palace close-up on the right of the map.</summary>
        public static readonly Rect InsetArea = new Rect(-25f, -430f, 80f, 100f);

        public static readonly Vector2 MainCenter = new Vector2(-190f, -20f), MainSize = new Vector2(940f * 320f / 390f, 940f);
        public static readonly Vector2 InsetCenter = new Vector2(560f, 30f), InsetSize = new Vector2(416f, 520f);

        /// <summary>Where a world spot sits on a map panel (chart px from its centre).</summary>
        public static Vector2 ToMap(Vector3 world, Rect area, Vector2 center, Vector2 size)
        {
            return center + new Vector2((world.x - area.center.x) / area.width * size.x, (world.z - area.center.y) / area.height * size.y);
        }

        public static bool Inside(Vector3 world, Rect area) => area.Contains(new Vector2(world.x, world.z));

        /// <summary>Where a place is in the level, or null when it is not on this map (the rooftop, the Lantern House).</summary>
        public static Vector3? WorldOf(MapPlace place)
        {
            switch (place)
            {
                case MapPlace.ThroneHall: return new Vector3(2.2f, -55f, -360.6f);
                case MapPlace.KingsChamber: return new Vector3(2.3f, -49f, -396f);
                case MapPlace.DancersQuarters: return new Vector3(26.8f, -56f, -411.2f);
                case MapPlace.GardenOfDusk: return new Vector3(25f, -60f, -293f);
                case MapPlace.CrimsonZenith: return new Vector3(0f, -71.7f, -195f);
                case MapPlace.CityGate: return new Vector3(0f, -75.7f, -152.8f);
                case MapPlace.CarriageRoad: return new Vector3(-113.5f, -65.8f, -89.1f);
                default: return null;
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
                if (i > 0 && char.IsUpper(c) && s[i - 1] != '_') sb.Append(' ');
                sb.Append(c);
            }
            string name = sb.ToString();
            return name.Contains(" ") ? name : name + "'s Room";
        }

        private bool _built;
        private Image _hereMarker, _insetHere;
        private TMP_Text _roomTip;

        // Puts the level picture, the palace close-up with a dot per Room_ marker, the carriage pin and the "you are here"
        // marker on the chart; the kit's made-up routes go. Pins move to their real places. Nothing if the picture is missing.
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
            Rect inset = new Rect((InsetArea.x - WorldArea.x) / WorldArea.width, (InsetArea.y - WorldArea.y) / WorldArea.height,
                InsetArea.width / WorldArea.width, InsetArea.height / WorldArea.height);
            RawImage close = Panel(chart, "PalaceInset", InsetCenter, InsetSize, picture, inset, main.transform.parent.GetSiblingIndex() + 1);

            // A frame on the main map showing which part the close-up is.
            Vector2 a = ToMap(new Vector3(InsetArea.xMin, 0, InsetArea.yMin), WorldArea, MainCenter, MainSize);
            Vector2 b = ToMap(new Vector3(InsetArea.xMax, 0, InsetArea.yMax), WorldArea, MainCenter, MainSize);
            var box = new GameObject("InsetFrame", typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(chart, false);
            box.SetSiblingIndex(close.transform.parent.GetSiblingIndex() + 1);
            box.anchoredPosition = (a + b) * 0.5f;
            box.sizeDelta = b - a;
            Vector2 half = (b - a) * 0.5f;
            foreach (var (pos, size) in new[] { (new Vector2(0, half.y), new Vector2(b.x - a.x, 3)), (new Vector2(0, -half.y), new Vector2(b.x - a.x, 3)),
                                                (new Vector2(half.x, 0), new Vector2(3, b.y - a.y)), (new Vector2(-half.x, 0), new Vector2(3, b.y - a.y)) })
            {
                var side = new GameObject("Side", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                side.transform.SetParent(box, false);
                side.color = new Color(0.55f, 0.36f, 0.12f, 0.95f);
                side.raycastTarget = false;
                side.rectTransform.anchoredPosition = pos;
                side.rectTransform.sizeDelta = size;
            }

            TMP_Text template = null;
            foreach (Pin pin in _pins) if (pin.Label != null) { template = pin.Label; break; }
            if (template != null)
            {
                TMP_Text heading = Instantiate(template, chart);
                heading.name = "InsetTitle";
                heading.text = "THE PALACE";
                heading.alignment = TextAlignmentOptions.Center;
                heading.rectTransform.anchoredPosition = InsetCenter + new Vector2(0f, InsetSize.y * 0.5f + 26f);
                heading.color = new Color32(0xFB, 0xE6, 0xA8, 0xFF);
            }

            // The carriage pin, made like the others.
            Pin gate = null;
            foreach (Pin pin in _pins) if (pin.Place == MapPlace.CityGate) gate = pin;
            if (gate != null && gate.Image != null && gate.Label != null)
            {
                var carriage = new Pin { Place = MapPlace.CarriageRoad };
                carriage.Image = Instantiate(gate.Image, chart);
                carriage.Image.name = "Pin_CarriageRoad";
                carriage.Rect = carriage.Image.rectTransform;
                carriage.Label = Instantiate(gate.Label, chart);
                carriage.Label.name = "Label_CarriageRoad";
                var trigger = carriage.Image.GetComponent<EventTrigger>();
                if (trigger != null) DestroyImmediate(trigger);
                var list = new List<Pin>(_pins) { carriage };
                _pins = list.ToArray();
                AddHover(carriage);
            }

            // Pins to their real places, labels on their right so close places don't cover each other.
            foreach (Pin pin in _pins)
            {
                Vector3? world = WorldOf(pin.Place);
                bool shown = world != null;
                if (pin.Image != null) pin.Image.gameObject.SetActive(shown);
                if (pin.Label != null) pin.Label.gameObject.SetActive(shown);
                if (!shown) continue;
                Vector2 p = ToMap(world.Value, WorldArea, MainCenter, MainSize);
                if (pin.Rect != null) pin.Rect.anchoredPosition = p;
                if (pin.Label != null)
                {
                    bool left = pin.Place == MapPlace.KingsChamber; // the Dancers' Quarters pin sits just right of it
                    pin.Label.alignment = left ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
                    pin.Label.rectTransform.pivot = new Vector2(left ? 1f : 0f, 0.5f);
                    pin.Label.rectTransform.anchoredPosition = p + new Vector2(left ? -20f : 20f, 22f);
                    pin.Label.fontSize = Mathf.Min(pin.Label.fontSize, 20f);
                    pin.Label.text = LabelOf(pin.Place);
                    Readable(pin.Label);
                }
            }

            // A dot for each of Merve's Room_ markers in the close-up; the name shows on hover.
            int dotAt = close.transform.parent.GetSiblingIndex() + 1;
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Room_") || !Inside(t.position, InsetArea)) continue;
                var dot = new GameObject("Dot_" + t.name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                dot.transform.SetParent(chart, false);
                dot.transform.SetSiblingIndex(dotAt);
                dot.sprite = _pinOpen;
                dot.SetNativeSize();
                dot.color = Color.white;
                dot.rectTransform.sizeDelta *= 0.42f;
                dot.rectTransform.pivot = new Vector2(0.5f, 0.04f);
                dot.rectTransform.anchoredPosition = ToMap(t.position, InsetArea, InsetCenter, InsetSize);
                string name = RoomName(t.name);
                var trigger = dot.gameObject.AddComponent<EventTrigger>();
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enter.callback.AddListener(_ => ShowRoomTip(dot.rectTransform.anchoredPosition, name));
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => { if (_roomTip != null) _roomTip.gameObject.SetActive(false); if (_tipChip != null) _tipChip.gameObject.SetActive(false); });
                trigger.triggers.Add(enter);
                trigger.triggers.Add(exit);
            }

            if (template != null)
            {
                _roomTip = Instantiate(template, chart);
                _roomTip.name = "RoomTip";
                _roomTip.alignment = TextAlignmentOptions.Center;
                _roomTip.fontSize = 20f;
                _roomTip.color = new Color32(0x3A, 0x22, 0x0E, 0xFF);
                _roomTip.fontStyle = FontStyles.Bold;

                _roomTip.raycastTarget = false;
                _roomTip.gameObject.SetActive(false);
            }

            // "You are here": the glowing pin at Sahra's real spot (and a glow in the close-up when she is in the palace).
            _hereMarker = new GameObject("YouAreHere", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _hereMarker.transform.SetParent(chart, false);
            _hereMarker.sprite = _pinHere;
            _hereMarker.SetNativeSize();
            _hereMarker.rectTransform.sizeDelta *= 0.7f;
            _hereMarker.rectTransform.pivot = new Vector2(0.5f, 0.21f);
            _hereMarker.raycastTarget = false;
            if (_hereGlow != null)
            {
                _insetHere = Instantiate(_hereGlow, chart);
                _insetHere.name = "InsetHereGlow";
                _insetHere.rectTransform.sizeDelta = new Vector2(70f, 70f);
                _insetHere.raycastTarget = false;
            }
            if (_notice != null) _notice.SetAsLastSibling();
        }

        // A dark backing with a gold edge, and the picture (or part of it) on it.
        private static RawImage Panel(Transform chart, string name, Vector2 center, Vector2 size, Texture picture, Rect uv, int index)
        {
            var back = new GameObject(name + "_Frame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            back.transform.SetParent(chart, false);
            back.transform.SetSiblingIndex(index);
            back.color = new Color(0.86f, 0.68f, 0.32f, 1f);
            back.raycastTarget = false;
            back.rectTransform.anchoredPosition = center;
            back.rectTransform.sizeDelta = size + new Vector2(8f, 8f);
            var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(back.transform, false);
            image.texture = picture;
            image.uvRect = uv;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        // A small parchment chip behind a label (dark ink on it), so it reads on sand and on rock.
        private static Image Readable(TMP_Text label)
        {
            label.fontStyle |= FontStyles.Bold;
            var chip = new GameObject(label.name + "_Chip", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            chip.transform.SetParent(label.transform.parent, false);
            chip.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
            chip.color = new Color(0.97f, 0.9f, 0.73f, 0.85f);
            chip.raycastTarget = false;
            FitChip(chip, label);
            return chip;
        }

        private static void FitChip(Image chip, TMP_Text label)
        {
            Vector2 size = label.GetPreferredValues(label.text);
            RectTransform r = label.rectTransform;
            chip.rectTransform.pivot = r.pivot;
            float pad = r.pivot.x < 0.25f ? -8f : r.pivot.x > 0.75f ? 8f : 0f;
            chip.rectTransform.anchoredPosition = r.anchoredPosition + new Vector2(pad, -2f);
            chip.rectTransform.sizeDelta = new Vector2(size.x + 16f, size.y + 6f);
        }

        private Image _tipChip;

        private void ShowRoomTip(Vector2 at, string text)
        {
            if (_roomTip == null) return;
            _roomTip.text = text;
            _roomTip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _roomTip.rectTransform.anchoredPosition = at + new Vector2(0f, 48f);
            if (_tipChip == null) _tipChip = Readable(_roomTip);
            FitChip(_tipChip, _roomTip);
            _tipChip.transform.SetAsLastSibling();
            _roomTip.transform.SetAsLastSibling();
            _tipChip.gameObject.SetActive(true);
            _roomTip.gameObject.SetActive(true);
        }

        // Moves the "you are here" marker and glows to Sahra's spot; hidden when she is off the map.
        private void PlaceHere()
        {
            if (_hereMarker == null) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerMovement>();
            bool onMap = _player != null && Inside(_player.transform.position, WorldArea);
            _hereMarker.gameObject.SetActive(onMap);
            if (_hereGlow != null) _hereGlow.gameObject.SetActive(onMap);
            if (onMap)
            {
                Vector2 p = ToMap(_player.transform.position, WorldArea, MainCenter, MainSize);
                _hereMarker.rectTransform.anchoredPosition = p;
                if (_hereGlow != null) _hereGlow.rectTransform.anchoredPosition = p;
                _hereMarker.transform.SetAsLastSibling();
                if (_notice != null) _notice.SetAsLastSibling();
            }
            bool inPalace = _player != null && Inside(_player.transform.position, InsetArea);
            if (_insetHere != null)
            {
                _insetHere.gameObject.SetActive(inPalace);
                if (inPalace) _insetHere.rectTransform.anchoredPosition = ToMap(_player.transform.position, InsetArea, InsetCenter, InsetSize);
            }
        }

        // ------------------------------------------------------------------ life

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
            Refresh();
            _panel.SetActive(true);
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
                bool sealedNow = SealedReason(pin.Place, chapter, kingsOpen, gateLocked) != null;
                bool here = !levelMap && Here == pin.Place;
                if (pin.Image != null)
                {
                    pin.Image.sprite = here ? _pinHere : sealedNow ? _pinSealed : _pinOpen;
                    pin.Image.SetNativeSize();
                    pin.Image.rectTransform.sizeDelta *= 0.7f;
                    pin.Image.rectTransform.pivot = new Vector2(0.5f, here ? 0.21f : 0.04f); // the "here" art has its pulse ring below the pin
                }
                if (pin.Label != null)
                {
                    pin.Label.text = LabelOf(pin.Place) + (here ? "  ·  <size=80%>YOU ARE HERE</size>" : "");
                    pin.Label.color = levelMap ? (sealedNow ? new Color32(0x6E, 0x62, 0x5A, 0xFF) : new Color32(0x3A, 0x22, 0x0E, 0xFF)) // ink on the parchment
                        : sealedNow ? new Color32(0x8A, 0x84, 0x96, 0xFF) : here ? new Color32(0xFB, 0xE6, 0xA8, 0xFF) : new Color32(0xF6, 0xED, 0xD2, 0xF0);
                }
                if (here && _hereGlow != null && pin.Rect != null) _hereGlow.rectTransform.anchoredPosition = pin.Rect.anchoredPosition;
            }
            if (levelMap) PlaceHere();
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
            string reason = SealedReason(pin.Place, chapter, kingsOpen, gateLocked);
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
                if (_hereGlow != null) _hereGlow.color = new Color(1f, 0.75f, 0.4f, 0.35f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f)));
                yield return null;
            }
        }
    }
}
