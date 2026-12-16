// AI-assisted: Claude Code, 24.11.2026, the nightly dance in the Throne Hall: a 4-lane rhythm game timed on the audio clock (dspTime + PlayScheduled, or real time without a song), its own small screen in the UI kit look, the result feeds Vashir's favor or suspicion and the reward clue, then the night moves on (Phase 11) (Celestial notice kind, the Celestial Night Survived results: Phase 15, 04.12.2026; the Celestial dance screen UI_Dance and the reward after the results plate starts: Phase 15 step 8). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, the Judged event (the court claps or boos at once). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, dance song loudness (DanceSongs.Level). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the dance song plays through the mixer's Music group. Reviewed by Merve Özal.
using System;
using System.Collections;
using System.Collections.Generic;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Data;
using Ashes.Player;
using Ashes.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.Gameplay
{
    /// <summary>
    /// P_DanceMinigame (under the Throne Hall's DanceStage). Begin() takes over the input (Dance map: ← ↑ ↓ →),
    /// plays the chart "Night&lt;chapter&gt;" from SO_DanceCharts (a placeholder chart when there is none), grades it
    /// with <see cref="DanceGrader"/>, applies the result and calls DayNightManager.Advance (night → after the dance).
    /// </summary>
    public class DanceMinigame : MonoBehaviour
    {
        [SerializeField] private DanceChartTable _charts;
        [SerializeField] private AudioSource _music;
        [SerializeField] private TMP_FontAsset _headingFont;
        [SerializeField] private TMP_FontAsset _bodyFont;
        [SerializeField] private Sprite _noteSprite;
        [SerializeField] private Sprite _frameSprite;
        [Tooltip("Seconds a note takes to fall from the top to the line.")]
        [SerializeField, Min(0.5f)] private float _fallSeconds = 1.6f;
        [SerializeField] private string _favorCharacter = "Vashir";
        [SerializeField] private string _rewardHolder = "Nobles in the Throne Hall";
        [Tooltip("Celestial dance screen (UI_Dance). Empty = the plain screen built in code.")]
        [SerializeField] private DanceScreenView _screenPrefab;

        private static readonly Color Gold = new Color32(0xC9, 0xA2, 0x5B, 0xFF);
        private static readonly Color Cream = new Color32(0xF1, 0xE3, 0xC8, 0xFF);
        private static readonly Color Panel = new Color32(0x1A, 0x0B, 0x16, 0xD0);
        private static readonly string[] Arrows = { "←", "↑", "↓", "→" };
        private const float LaneWidth = 120f, HitY = -300f, TopY = 420f;

        public static bool Dancing { get; private set; }

        /// <summary>The dance ended with this outcome (before the night moves on).</summary>
        public static event Action<DanceOutcome> Finished;

        /// <summary>The song is over and the court has made up its mind (before the night's plate; Finished comes after it).</summary>
        public static event Action<DanceOutcome> Judged;

        private DanceGrader _grader;
        private PlayerInputRouter _router;
        private double _start;
        private bool _useDsp;
        private GameObject _ui;
        private RectTransform _laneRoot;
        private TMP_Text _score;
        private readonly Dictionary<int, Image> _notes = new Dictionary<int, Image>();
        private readonly Image[] _laneFlash = new Image[4];
        private DanceScreenView _view;

        public void Begin(PlayerMovement player)
        {
            if (Dancing) return;
            StartCoroutine(Run(player));
        }

        private static IEnumerator FadeSong(AudioSource song, float seconds)
        {
            float from = song.volume;
            for (float t = 0f; t < seconds && song.isPlaying; t += Time.unscaledDeltaTime)
            {
                song.volume = from * (1f - t / seconds);
                yield return null;
            }
            song.Stop();
            song.volume = from;
        }

        private float Now() => (float)((_useDsp ? AudioSettings.dspTime : Time.realtimeSinceStartupAsDouble) - _start);

        private IEnumerator Run(PlayerMovement player)
        {
            Dancing = true;
            GameManager game = GameManager.Instance;
            int chapter = game != null && game.Flow.IsRunning ? game.Flow.Chapter : 1;
            DanceChart chart = _charts != null ? _charts.Find("Night" + chapter) : null;
            // Phase 19: a chart without its own song dances to the night's song from the mastered pack, notes on its beat.
            float songOffset = 0f;
            if (chart == null || chart.Song == null)
            {
                ClueData songReward = game != null ? System.Linq.Enumerable.FirstOrDefault(game.Journal.Catalog, c => c.Chapter == chapter && c.Source == ClueSource.DanceReward) : null;
                DanceChart onSong = DanceSongs.Chart(chapter, chart, songReward != null ? songReward.Id : "");
                if (onSong != null)
                {
                    chart = onSong;
                    songOffset = DanceSongs.ForChapter(chapter).FirstBeat;
                }
            }
            if (chart == null || chart.Notes.Count == 0)
            {
                // Placeholder until Tuana's chart: 30 s + 3 s per night (level-design), the chapter's dance-reward clue.
                ClueData reward = game != null ? System.Linq.Enumerable.FirstOrDefault(game.Journal.Catalog, c => c.Chapter == chapter && c.Source == ClueSource.DanceReward) : null;
                chart = DanceGrader.PlaceholderChart("Night" + chapter, 100f, 27f + 3f * chapter, reward != null ? reward.Id : "");
            }
            _grader = new DanceGrader(chart);
            _grader.Judged += OnJudged;

            _router = FindFirstObjectByType<PlayerInputRouter>();
            Interactor interactor = FindFirstObjectByType<Interactor>();
            if (player != null) player.SetGameplayInputEnabled(false);
            if (interactor != null) interactor.enabled = false;
            if (_router != null) { _router.SetMode(InputMode.Dance); _router.DanceLanePressed += OnLane; }
            BuildUi(chapter);
            StartDancers(player, chapter);

            if (chart.Song != null && _music == null)
            {
                _music = gameObject.AddComponent<AudioSource>();
                _music.playOnAwake = false;
                _music.spatialBlend = 0f;
                Ashes.Audio.AudioMixing.Route(_music, Ashes.Audio.MixGroup.Music);
            }
            _useDsp = chart.Song != null && _music != null;
            if (_useDsp)
            {
                _start = AudioSettings.dspTime + 0.1;
                _music.clip = chart.Song;
                _music.loop = false;
                _music.volume = GameAudio.MusicVolume * DanceSongs.Level(chart.Song.name);
                // beat 0 = the first note's time; the song starts earlier by the time before its first beat
                _music.PlayScheduled(_start + DanceGrader.LeadIn - songOffset);
            }
            else _start = Time.realtimeSinceStartupAsDouble;
            Sfx.Ui(SoundIds.DanceCountdown); // the lead-in before the first note

            while (!_grader.Finished || Now() < _grader.EndTime + 0.3f)
            {
                float t = Now();
                _grader.Expire(t);
                DrawNotes(t);
                yield return null;
            }

            if (_router != null) _router.DanceLanePressed -= OnLane;
            StopDancers();
            if (_useDsp) StartCoroutine(FadeSong(_music, 1.5f)); // the song fades out instead of cutting off
            DanceOutcome outcome = DanceGrader.Outcome(chart, _grader.Accuracy);
            Judged?.Invoke(outcome);
            NightSurvivedView survived = NightSurvivedView.Instance;
            if (survived != null)
            {
                // Celestial Night Survived (Phase 15): the lanes go, the results plate tells the night; a key continues.
                if (_view != null) yield return _view.Close(); // the Celestial board fades and settles first
                Destroy(_ui);
                // The plate starts first (it is showing from its first line), so the reward clue's notice waits until it closes.
                Coroutine plate = survived.StartCoroutine(survived.Play(LongCount.NightOf(chapter), OutcomeLine(outcome, chapter), _grader.Accuracy)); // the night of the Long Count (Ch2 = night IX)
                Apply(game, outcome, chart, showLine: false);
                yield return plate;
            }
            else
            {
                ShowResult(outcome);
                Apply(game, outcome, chart, showLine: true);
                yield return new WaitForSecondsRealtime(3f);
            }

            if (_ui != null) Destroy(_ui);
            _notes.Clear();
            if (_router != null) _router.SetMode(InputMode.Exploration);
            if (player != null) player.SetGameplayInputEnabled(true);
            if (interactor != null) interactor.enabled = true;
            Dancing = false;
            Finished?.Invoke(outcome);
            if (DayNightManager.Instance != null) DayNightManager.Instance.Advance(); // night → after the dance (checkpoint, guards resume)
        }

        private void OnLane(int lane)
        {
            if (_grader == null) return;
            _grader.Press(lane, Now());
            if (_sahra != null) _sahra.Step(lane);
            if (_partner != null) _partner.Step(lane == 1 ? 4 : lane == 4 ? 1 : lane); // her mirror
            if (_view != null) { _view.Press(lane); return; }
            if (lane >= 1 && lane <= 4 && _laneFlash[lane - 1] != null) StartCoroutine(Flash(_laneFlash[lane - 1]));
        }

        private void OnJudged(int note, bool hit)
        {
            if (!hit && _sahra != null) _sahra.Stumble();
            if (!hit) Sfx.Ui(SoundIds.DanceMiss, 0.7f);
            else
            {
                // Within 80 ms of the beat sounds "perfect"; each hit is also one of Sahra's dance steps.
                bool perfect = note >= 0 && note < _grader.Count && Mathf.Abs(Now() - _grader.Times[note]) < 0.08f;
                Sfx.Ui(perfect ? SoundIds.DanceHitPerfect : SoundIds.DanceHitGood, 0.7f);
                Sfx.Play(SoundIds.StepSahraDance, 0.5f);
            }
            if (_notes.TryGetValue(note, out Image image))
            {
                if (_view != null) _view.Judge(image, _grader.Lanes[note], hit); // flares or sinks, then goes
                else Destroy(image.gameObject);
                _notes.Remove(note);
            }
            int percent = Mathf.RoundToInt(100f * _grader.Hits / Mathf.Max(1, _grader.Hits + _grader.Misses));
            if (_view != null) _view.SetScore(percent);
            else if (_score != null) _score.text = percent + "%";
        }

        // ------------------------------------------------------------------ the dancers (Merve 08.12: every key is a step; in the duet Zafir dances with her)
        private const int DuetChapter = 5;
        private CourtDance _sahra, _partner;
        private Unity.Cinemachine.CinemachineCamera _camera;
        private Vector3 _middle;

        private void StartDancers(PlayerMovement player, int chapter)
        {
            if (player == null) return;
            Transform sahra = player.transform;
            TalkableNPC[] people = FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            TalkableNPC king = Array.Find(people, n => n.CharacterId == "Vashir" && n.gameObject.activeInHierarchy);
            if (king != null && Vector3.Distance(king.transform.position, sahra.position) < 25f) NpcWalk.Face(sahra, king.transform.position);
            _middle = sahra.position;
            _sahra = CourtDance.On(sahra.gameObject);
            _sahra.Begin(false);
            TalkableNPC zafir = chapter == DuetChapter ? Array.Find(people, n => n.CharacterId == "Zafir") : null;
            if (zafir != null)
            {
                Vector3 beside = sahra.position + sahra.right * 1.5f;
                zafir.gameObject.SetActive(true);
                Ashes.Level.Teleport.To(zafir.transform, Ashes.Level.NPCSpawnPoint.FloorBelow(beside, zafir.transform), sahra.rotation);
                _partner = CourtDance.On(zafir.gameObject);
                _partner.Begin(false);
                _middle += sahra.right * 0.75f;
            }
            if (_camera == null)
            {
                var go = new GameObject("DanceCamera");
                go.transform.SetParent(transform, false);
                _camera = go.AddComponent<Unity.Cinemachine.CinemachineCamera>();
                _camera.Priority = 110;
                Unity.Cinemachine.LensSettings lens = _camera.Lens;
                lens.FieldOfView = 40f;
                _camera.Lens = lens;
            }
            if (_light == null)
            {
                _light = new GameObject("DanceLight").AddComponent<Light>();
                _light.transform.SetParent(transform, false);
                _light.type = LightType.Spot;
                _light.color = new Color(1f, 0.82f, 0.58f);
                _light.intensity = 60f;
                _light.range = 12f;
                _light.spotAngle = 55f;
                _light.innerSpotAngle = 25f;
            }
            _light.transform.position = _middle + sahra.forward * 3f + Vector3.up * 4.5f;
            _light.transform.LookAt(_middle + Vector3.up * 0.9f);
            _light.gameObject.SetActive(true);
            _cameraYaw = sahra.eulerAngles.y;
            _camera.gameObject.SetActive(true);
            Film();
            _camera.PreviousStateIsValid = false;
        }

        private float _cameraYaw;
        private Light _light; // the hall's eyes are on her

        // In front of the dancers, swinging slowly; they stand left of the middle, the board is on the right.
        private void Film()
        {
            float yaw = _cameraYaw + 22f * Mathf.Sin(Time.time * 0.25f);
            Vector3 look = _middle + Vector3.up * 1.05f;
            Vector3 ray = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * (_partner != null ? 5.4f : 4.6f) + Vector3.up * 0.6f;
            Vector3 at = StoryCinema.Clear(look, ray);
            Vector3 ahead = (look - at).normalized;
            look += Vector3.Cross(Vector3.up, ahead) * 0.95f;
            _camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at));
        }

        private void LateUpdate()
        {
            if (_camera != null && _camera.gameObject.activeSelf) Film();
        }

        private void StopDancers()
        {
            if (_sahra != null) _sahra.End();
            if (_partner != null) _partner.End();
            _sahra = _partner = null;
            if (_camera != null) _camera.gameObject.SetActive(false);
            if (_light != null) _light.gameObject.SetActive(false);
        }

        /// <summary>What the hall does after the dance.</summary>
        public static string OutcomeLine(DanceOutcome outcome)
        {
            switch (outcome)
            {
                case DanceOutcome.Great: return "The hall falls silent, then roars. Vashir watches you over his cup.";
                case DanceOutcome.Fine: return "A polite murmur. You kept time; no one will remember it.";
                default: return "A stumble. Vashir's eyes narrow. The court will talk.";
            }
        }

        /// <summary>What is said after the dance; alone with the king (Chapters 3 and 6) there is no hall (Merve 06.12).</summary>
        public static string OutcomeLine(DanceOutcome outcome, int chapter)
        {
            if (chapter != 3 && chapter != 6) return OutcomeLine(outcome);
            switch (outcome)
            {
                case DanceOutcome.Great: return "Silence. Then Vashir sets down his cup and claps, slowly, only for you.";
                case DanceOutcome.Fine: return "Vashir nods once. You kept time; his eyes were elsewhere.";
                default: return "A stumble. There is no one else to look at, and Vashir saw.";
            }
        }

        // showLine = false when the Night Survived screen shows the line itself.
        private void Apply(GameManager game, DanceOutcome outcome, DanceChart chart, bool showLine)
        {
            if (showLine) ToastView.Show(OutcomeLine(outcome, game != null && game.Flow.IsRunning ? game.Flow.Chapter : 1), outcome == DanceOutcome.Great ? NoticeKind.Favor : NoticeKind.Plain); // "Favor of the king" (Phase 15)
            switch (outcome)
            {
                case DanceOutcome.Great:
                    if (game != null)
                    {
                        game.AddValue(_favorCharacter, "favor", 10);
                        if (!string.IsNullOrWhiteSpace(chart.RewardClue)) game.AddClue(chart.RewardClue, _rewardHolder);
                    }
                    break;
                case DanceOutcome.Fine:
                    break;
                default:
                    if (game != null) game.AddValue(_favorCharacter, "suspicion", 10);
                    break;
            }
            Debug.Log("[Ashes Dance] " + chart.Id + ": " + Mathf.RoundToInt(_grader.Accuracy * 100f) + "% → " + outcome);
        }

        // ------------------------------------------------------------------ screen (built at runtime, UI kit look)
        private void BuildUi(int chapter)
        {
            _view = null;
            // Merve 07.12: the Chapter 6 stage has no screen set; it borrows the Celestial one from another stage.
            if (_screenPrefab == null)
                foreach (DanceMinigame other in FindObjectsByType<DanceMinigame>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (other._screenPrefab != null) { _screenPrefab = other._screenPrefab; break; }
            if (_screenPrefab != null)
            {
                // Celestial (Phase 15 step 8): the UI_Dance prefab draws the board; the timing stays here.
                _view = Instantiate(_screenPrefab, transform);
                _ui = _view.gameObject;
                _laneRoot = _view.Lanes;
                _view.Open(LongCount.NightOf(chapter));
                return;
            }
            _ui = new GameObject("UI_Dance", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _ui.transform.SetParent(transform, false);
            var canvas = _ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = _ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform board = Rect("Board", _ui.transform, new Vector2(4 * LaneWidth + 60, 940), Vector2.zero);
            Image back = board.gameObject.AddComponent<Image>();
            back.color = Panel;
            if (_frameSprite != null) { back.sprite = _frameSprite; back.type = Image.Type.Sliced; back.color = Color.white; }
            _laneRoot = Rect("Lanes", board, new Vector2(4 * LaneWidth, 900), Vector2.zero);
            Text("Title", board, "The King's Dance", _headingFont, 28, Gold, new Vector2(0, 440));
            _score = Text("Score", board, "", _bodyFont, 22, Cream, new Vector2(0, 400));
            Image line = Rect("HitLine", _laneRoot, new Vector2(4 * LaneWidth, 4), new Vector2(0, HitY)).gameObject.AddComponent<Image>();
            line.color = Gold;
            for (int lane = 0; lane < 4; lane++)
            {
                float x = LaneX(lane + 1);
                _laneFlash[lane] = Rect("Flash" + lane, _laneRoot, new Vector2(LaneWidth - 12, 70), new Vector2(x, HitY)).gameObject.AddComponent<Image>();
                _laneFlash[lane].color = new Color(Gold.r, Gold.g, Gold.b, 0f);
                TMP_Text arrow = Text("Key" + lane, _laneRoot, Arrows[lane], TMP_Settings.defaultFontAsset, 40, Cream, new Vector2(x, HitY - 60));
                arrow.fontStyle = FontStyles.Bold;
            }
        }

        private void DrawNotes(float t)
        {
            float height = TopY - HitY;
            for (int i = 0; i < _grader.Count; i++)
            {
                if (!_grader.IsWaiting(i)) continue;
                float ahead = _grader.Times[i] - t;
                if (ahead > _fallSeconds) break; // sorted by time: the rest are later
                if (_view != null)
                {
                    int lane = _grader.Lanes[i];
                    if (!_notes.TryGetValue(i, out Image gem)) _notes[i] = gem = _view.MakeNote(lane);
                    gem.rectTransform.anchoredPosition = new Vector2(DanceScreenView.LaneX(lane), DanceScreenView.NoteY(ahead, _fallSeconds));
                    _view.Approach(gem, ahead);
                    continue;
                }
                if (!_notes.TryGetValue(i, out Image note))
                {
                    note = Rect("Note" + i, _laneRoot, new Vector2(LaneWidth - 20, 40), Vector2.zero).gameObject.AddComponent<Image>();
                    if (_noteSprite != null) { note.sprite = _noteSprite; note.type = Image.Type.Sliced; }
                    note.color = _noteSprite != null ? Color.white : Gold;
                    TMP_Text label = Text("Arrow", note.transform, Arrows[_grader.Lanes[i] - 1], TMP_Settings.defaultFontAsset, 26, Cream, Vector2.zero);
                    label.raycastTarget = false;
                    _notes[i] = note;
                }
                note.rectTransform.anchoredPosition = new Vector2(LaneX(_grader.Lanes[i]), HitY + Mathf.Max(-40f, ahead / _fallSeconds * height));
            }
        }

        private void ShowResult(DanceOutcome outcome)
        {
            string text = outcome == DanceOutcome.Great ? "Magnificent" : outcome == DanceOutcome.Fine ? "Well enough" : "Clumsy";
            TMP_Text result = Text("Result", _ui.transform, text + "\n" + Mathf.RoundToInt(_grader.Accuracy * 100f) + "%", _headingFont, 48, Gold, new Vector2(0, 80));
            result.rectTransform.sizeDelta = new Vector2(800, 200);
        }

        private static float LaneX(int lane) => (lane - 2.5f) * LaneWidth;

        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static TMP_Text Text(string name, Transform parent, string value, TMP_FontAsset font, float size, Color colour, Vector2 position)
        {
            TextMeshProUGUI text = Rect(name, parent, new Vector2(500, 60), position).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = colour;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static IEnumerator Flash(Image image)
        {
            for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime)
            {
                if (image == null) yield break;
                Color c = image.color;
                c.a = 0.6f * (1f - t / 0.15f);
                image.color = c;
                yield return null;
            }
        }

        private void OnDisable()
        {
            if (Dancing && _router != null) _router.DanceLanePressed -= OnLane;
            Dancing = false;
            StopDancers();
        }
    }
}
