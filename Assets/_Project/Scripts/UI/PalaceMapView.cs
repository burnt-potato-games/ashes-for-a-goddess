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
            Here = FindHere(chapter, zone);
            if (_title != null) _title.text = "SAMA'ZAR · NIGHT " + CrescentLayout.Roman(LongCount.NightOf(chapter));

            foreach (Pin pin in _pins)
            {
                bool sealedNow = SealedReason(pin.Place, chapter, kingsOpen, gateLocked) != null;
                bool here = Here == pin.Place;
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
                    pin.Label.color = sealedNow ? new Color32(0x8A, 0x84, 0x96, 0xFF) : here ? new Color32(0xFB, 0xE6, 0xA8, 0xFF) : new Color32(0xF6, 0xED, 0xD2, 0xF0);
                }
                if (here && _hereGlow != null && pin.Rect != null) _hereGlow.rectTransform.anchoredPosition = pin.Rect.anchoredPosition;
            }
            if (_hereGlow != null) _hereGlow.gameObject.SetActive(Here != null);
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
