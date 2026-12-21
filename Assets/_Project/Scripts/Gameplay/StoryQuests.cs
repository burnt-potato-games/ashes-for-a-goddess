// AI-assisted: Codex, 20.12.2026, HUD marker for the current quest. Reviewed by pending.
// AI-assisted: Claude Code, 07.12.2026, plays the story steps of QuestRules in the palace (Merve 06.12 and 07.12): Ch4 the overheard letters, hiding in Zafir's room and the ambush; Ch5 the talk before the duet; Ch6 the plan with Zafir, the report and Zafir in the trap; Ch7 the walk into the fire at the temple. Added by DayNightManager. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Chapter 4: Nura and Aisha stand together and talk, then both turn to Sahra and her silks. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, a passer-by speaks with the voice of their body. Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, Phase 19 Audio pass: sound cues here (murmur under NPC lines, click to go on, door creak and shut, lock turning). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, Chapter 7: after the sixth ember Sahra walks to the Crimson Zenith's fire herself, [E] "Rise Again", and the night lifts before the Epilogue (polish list C5). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, Chat takes a callback for the end of the talk (gossip clues, polish list D2). Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, Chapter 3 night: Nura waits in the Throne Hall after the audience and brings the king's summons (Merve 16.12). Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, SummonsBegun: the king leaves his throne as Nura starts the summons (Merve 16.12). Reviewed by Merve Özal.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashes.Core;
using Ashes.Level;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace Ashes.Gameplay
{
    /// <summary>
    /// The places the story steps use in Merve's level. To move one, put an empty object with this name
    /// ("Place_ZafirRoom" ...) in the scene; it wins over the position here.
    /// </summary>
    public static class StoryPlaces
    {
        private static readonly Dictionary<string, Vector3> Defaults = new Dictionary<string, Vector3>
        {
            { "Place_HallEntrance", new Vector3(26.6f, -55.9f, -400.5f) },
            { "Place_SahraDoor", new Vector3(26.6f, -55.9f, -408f) },
            { "Place_ZafirDoor", new Vector3(29f, -55.9f, -411.4f) },
            { "Place_ZafirRoom", new Vector3(33.1f, -55.9f, -411.1f) },
            { "Place_ZafirHide", new Vector3(32.3f, -55.9f, -413.2f) },
            { "Place_PracticeRoom", new Vector3(34.7f, -59.8f, -340.1f) },
            { "Place_TrapZafir", new Vector3(4.8f, -48.9f, -398.2f) },
            { "Place_TempleStart", new Vector3(0f, -71.7f, -201f) },
            // Merve 14.12: the pyre is the great fire bowl of the Crimson Zenith; Sahra stands before it, at the end of the aisle.
            { "Place_Pyre", OutsideNobles.InZenith(31.5f, 0f) },
        };

        public static Vector3 At(string name)
        {
            GameObject marker = GameObject.Find(name);
            return NPCSpawnPoint.FloorBelow(marker != null ? marker.transform.position : Defaults[name], null);
        }
    }

    /// <summary>An "E: ..." point made at runtime.</summary>
    // AI-assisted: Codex, 18.12.2026, nearby role names for everyday speakers. Reviewer: pending.
    public class StoryPoint : MonoBehaviour, IInteractable
    {
        public string Speaker;
        private TMPro.TextMeshPro _role;

        private void LateUpdate()
        {
            if (string.IsNullOrEmpty(Speaker) && _role == null) return;
            TalkableNPC.UpdateNameplate(ref _role, transform, PromptPosition, CanInteract(null) ? Speaker : null, false);
        }

        private void OnDisable()
        {
            if (_role != null) _role.enabled = false;
        }

        public string Prompt = "Talk";
        public float Height = 2.1f;
        public Action<GameObject> Use;
        public Func<bool> When; // null = always

        public Vector3 PromptPosition => transform.position + Vector3.up * Height;
        public string GetInteractPrompt() => Prompt;
        public bool CanInteract(GameObject interactor) => isActiveAndEnabled && Use != null && !ConversationController.AnyOpen && !StoryCinema.Playing && (When == null || When());
        public void Interact(GameObject interactor) => Use?.Invoke(interactor);
        public void SetInteractionFocus(bool focused) { }

        public static StoryPoint Make(string prompt, Vector3 at, Transform parent, Action<GameObject> use)
        {
            var go = new GameObject("StoryPoint_" + prompt);
            go.transform.position = at;
            if (parent != null) go.transform.SetParent(parent, true);
            var area = go.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = 1f;
            var point = go.AddComponent<StoryPoint>();
            point.Prompt = prompt;
            point.Use = use;
            return point;
        }
    }

    public class StoryQuests : MonoBehaviour
    {
        public static StoryQuests Instance { get; private set; }

        private GameManager _game;
        private PlayerMovement _sahra;
        public Transform Sahra => _sahra != null ? _sahra.transform : null;
        private TalkableNPC _zafir;
        private StoryPoint _point;
        internal StoryPoint ActivePoint => _point;
        internal Vector3[] ArrivalRoad => _road;
        private Coroutine _step;
        private readonly List<GameObject> _extras = new List<GameObject>();
        private bool _changed = true;
        private Image _black;

        private void Awake() => Instance = this;

        private IEnumerator Start()
        {
            while (GameManager.Instance == null) yield return null;
            _game = GameManager.Instance;
            _game.Flow.ChapterStarted += OnChapterStarted;
            _game.Flow.PhaseChanged += OnPhaseChanged;
            _sahra = FindFirstObjectByType<PlayerMovement>();
            _zafir = FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(n => n.CharacterId == "Zafir");
            var wait = new WaitForSeconds(0.25f);
            while (true)
            {
                yield return wait; // also lets DayNightManager and ZafirTail place everyone first
                if (_changed) { _changed = false; Enter(); }
                Tick();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_game == null || _game.Flow == null) return;
            _game.Flow.ChapterStarted -= OnChapterStarted;
            _game.Flow.PhaseChanged -= OnPhaseChanged;
        }

        private void OnChapterStarted(ChapterInfo info) { Stop(); ClearExtras(); _changed = true; }

        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            if (old == phase) return;
            Stop();
            _changed = true;
        }

        private bool Flag(string f) => _game.HasFlag(f);
        private bool Clue(string id) => _game.Journal.FoundIds.Contains(id);
        private bool Is(int chapter, DayPhase phase) => _game.Flow.IsRunning && _game.Flow.Chapter == chapter && _game.Flow.Phase == phase;

        public static bool BlocksTalk(TalkableNPC npc)
        {
            GameManager g = GameManager.Instance;
            return npc != null && g != null && g.Flow.IsRunning && QuestRules.BlocksTalk(npc.CharacterId, g.Flow.Chapter, g.Flow.Phase, g.HasFlag, g.IntroPending);
        }

        private void Stop()
        {
            StoryCinema.End();
            if (_step != null) { StopCoroutine(_step); if (_waiting && _sahra != null) _sahra.SetGameplayInputEnabled(true); }
            _step = null;
            _waiting = false;
            if (_black != null) _black.color = Color.clear;
            if (_point != null) Destroy(_point.gameObject);
            if (_zafir != null) NpcWalk.Walking.Remove(_zafir.gameObject);
        }

        private void ClearExtras()
        {
            foreach (GameObject go in _extras) if (go != null) Destroy(go);
            _extras.Clear();
        }

        // A chapter or phase has just begun.
        private void Enter()
        {
            SummonsBegun = false;
            if (QuestRules.OnTheRoad(_game.Flow.Chapter, _game.Flow.Phase, Flag, _game.IntroPending) && _sahra != null)
            {
                _road = Arrival.Road();
                Look(_sahra.transform.forward);
            }
            if (Is(4, DayPhase.Day) && _zafir != null) _zafir.gameObject.SetActive(false); // they gossip about him; he keeps his distance all day
            else if (Is(6, DayPhase.KeyScene)) Run(Trap());
            else if (Is(6, DayPhase.Ending)) Run(Caught());
        }

        private void Run(IEnumerator step) => _step = StartCoroutine(Wrap(step));

        private IEnumerator Wrap(IEnumerator step) { yield return step; _step = null; }

        private void Tick()
        {
            DayNightManager day = DayNightManager.Instance;
            if (_game == null || !_game.Flow.IsRunning || day == null || _sahra == null) return;
            OnTheRoad(day);
            string goal = QuestRules.Goal(_game.Flow.Chapter, _game.Flow.Phase, Flag, Clue, day.CluesMissing, _game.IntroPending);
            if (goal != null && day.Goal != goal) day.SetGoalOverride(goal);
            if (_step != null || ConversationController.AnyOpen) return;

            if (Is(3, DayPhase.Night) && Flag(QuestRules.AudienceDone) && !Flag(QuestRules.KingSummons)) NuraInTheHall();
            else             if (Is(4, DayPhase.Day) && !_game.IntroPending && !Flag(QuestRules.HeardLetters)) WaitForNura();
            else if (Is(4, DayPhase.KeyScene) && Flag(QuestRules.LetterSeen) && !Flag(QuestRules.Ambush)) WaitForAmbush();
            else if (Is(EmberRules.Chapter, DayPhase.Night) && EmberRules.AllGathered(Enumerable.Range(1, EmberRules.Count).Count(i => Flag(EmberRules.Flag(i))))) Run(Pyre()); // also after a load
            else if (Is(5, DayPhase.Day) && day.CluesMissing <= 0 && !Flag(QuestRules.DuetTalk))
                ZafirTalk("Place_PracticeRoom", QuestRules.DuetTalkLines, QuestRules.DuetTalk);
            else if (Is(6, DayPhase.Day) && !Flag(QuestRules.Plan)) ZafirTalk("Place_SahraDoor", QuestRules.PlanTalk, QuestRules.Plan, GoToHisRoom());
            else if (Is(6, DayPhase.Day) && !Flag(QuestRules.Report) && QuestRules.OpenChecks(Clue).Count == 0)
                ZafirTalk("Place_ZafirRoom", QuestRules.ReportTalk, QuestRules.Report);
        }

        private Vector3[] _road;

        // Nobody has to be asked: far enough along the road, Sahra has found the way herself.
        private void OnTheRoad(DayNightManager day)
        {
            if (_road == null || !QuestRules.OnTheRoad(_game.Flow.Chapter, _game.Flow.Phase, Flag, _game.IntroPending)) return;
            float done = Arrival.Progress(_road, _sahra.transform.position);
            float[] marks = { 0.25f, 0.65f, 0.95f };
            for (int i = 0; i < marks.Length; i++) if (done > marks[i] && !Flag(QuestRules.Way[i])) _game.SetFlag(QuestRules.Way[i]);
            Vector3 p = _sahra.transform.position;
            if (p.z > -236f || Mathf.Abs(p.x) > 60f) return;
            _game.SetFlag(QuestRules.AtPalace);
            day.SetGoalOverride(null); // the chapter's own: find Nura
        }

        private static IEnumerator Say(params string[] lines)
        {
            foreach (string line in lines)
            {
                StoryCinema.Line(line);
                SpeechView.Say(line);
                // Space, Enter or a click goes on to the next line.
                float end = Time.time + SpeechRules.Seconds(line) + 0.4f;
                do yield return null;
                while (Time.time < end && !(StoryCinema.Playing && Next()));
                if (Time.time < end)
                {
                    Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.LineClick, 0.3f); // Merve 11.12: a subtle cue on the click (a soft paper brush)
                    SpeechView.Clear();
                }
            }
        }

        private static bool Next()
        {
            if (PauseMenu.GamePaused) return false;
            UnityEngine.InputSystem.Keyboard keys = UnityEngine.InputSystem.Keyboard.current;
            UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
            return (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }

        private void Done(string flag)
        {
            _game.SetFlag(flag);
            DayNightManager day = DayNightManager.Instance;
            if (day == null) return;
            if (_game.Flow.Phase == DayPhase.Day) day.SetGoalOverride(null); // Tick sets the next step's goal, if any
            day.NightfallIfReady();
        }

        // ------------------------------------------------------------------ a fixed talk with Zafir (Chapters 5 and 6)
        private void ZafirTalk(string place, string[] lines, string flag, IEnumerator after = null)
        {
            if (_zafir == null) return;
            Vector3 at = StoryPlaces.At(place);
            bool here = _zafir.gameObject.activeInHierarchy && Vector3.Distance(_zafir.transform.position, at) < 1.5f;
            if (!here)
            {
                if (NpcWalk.VisibleToPlayer(at) && _point == null && Time.timeSinceLevelLoad > 8f && Vector3.Distance(at, _sahra.transform.position) < 12f) return; // not popping up in front of her
                Vector3 look = _sahra.transform.position - at;
                look.y = 0f;
                Teleport.To(_zafir.transform, at, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity);
                _zafir.gameObject.SetActive(true);
            }
            if (_point != null) return;
            _point = StoryPoint.Make("Talk", _zafir.transform.position, _zafir.transform, _ =>
            {
                if (KingsServant.Watching) { SpeechView.Say(QuestRules.NotWhileWatched); return; }
                Destroy(_point.gameObject);
                _point = null;
                NpcWalk.Face(_zafir.transform, _sahra.transform.position);
                Run(Talk(lines, flag, after));
            });
        }

        private IEnumerator Talk(string[] lines, string flag, IEnumerator after)
        {
            StoryCinema.Begin(_sahra, _zafir.transform);
            yield return Say(lines);
            StoryCinema.End();
            Done(flag);
            if (after != null) yield return after;
        }

        /// <summary>A passer-by's few lines as a small scene; false while another scene runs.</summary>
        public bool Chat(Transform who, string[] lines, string flag = null, System.Action done = null)
        {
            if (_step != null || _sahra == null || ConversationController.AnyOpen) return false;
            Run(ChatStep(who, lines, flag, done));
            return true;
        }

        private IEnumerator ChatStep(Transform who, string[] lines, string flag, System.Action done = null)
        {
            NpcWalk.Face(who, _sahra.transform.position);
            StoryCinema.Begin(_sahra, who);
            CharacterActs acts = CharacterActs.On(who.gameObject);
            SpeechView.Body = who.name; // whose voice (Merve 14.12)
            foreach (string line in lines)
            {
                if (!line.StartsWith("Sahra:")) acts.Play(CharacterActs.TalkActs[UnityEngine.Random.Range(0, 3)], SpeechRules.Seconds(line));
                yield return Say(line);
            }
            SpeechView.Body = null;
            StoryCinema.End();
            if (flag != null && !Flag(flag)) _game.SetFlag(flag);
            done?.Invoke(); // e.g. a clue from gossip, once the talk is over (polish D2)
        }

        private IEnumerator GoToHisRoom()
        {
            NpcWalk.Walking.Add(_zafir.gameObject);
            yield return NpcWalk.Walk(_zafir.transform, StoryPlaces.At("Place_ZafirDoor"), 2f, null, 15f, true);
            yield return NpcWalk.Walk(_zafir.transform, StoryPlaces.At("Place_ZafirRoom"), 2f, null, 15f, true);
            NpcWalk.Walking.Remove(_zafir.gameObject);
        }

        // ------------------------------------------------------------------ Chapter 4: the letters
        private void WaitForNura()
        {
            TalkableNPC nura = FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None).FirstOrDefault(n => n.CharacterId == "Nura");
            if (nura == null) { Done(QuestRules.HeardLetters); return; }
            Vector3 d = nura.transform.position - _sahra.transform.position;
            if (Mathf.Abs(d.y) < 3f && d.magnitude < 9f) Run(Letters());
        }

        // ------------------------------------------------------------------ Chapter 3 night: Nura brings the king's summons
        /// <summary>Where Nura waits in the Throne Hall after the audience (beside the dance platform, off the arch's steps).</summary>
        public static readonly Vector3 NuraHallSpot = new Vector3(-3.2f, -57f, -355.6f);

        /// <summary>Nura has begun to bring the king's summons tonight (cleared when a phase begins).</summary>
        public static bool SummonsBegun { get; private set; }

        private void NuraInTheHall()
        {
            TalkableNPC nura = FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(n => n.CharacterId == "Nura");
            if (nura == null) { Done(QuestRules.KingSummons); return; }
            bool there = nura.gameObject.activeInHierarchy && Vector3.Distance(nura.transform.position, NuraHallSpot) < 3f;
            if (!there)
            {
                // She comes in unseen: not popping up in front of Sahra.
                if (nura.gameObject.activeInHierarchy && NpcWalk.VisibleToPlayer(nura.transform.position, nura.transform)) return;
                if (NpcWalk.VisibleToPlayer(NuraHallSpot + Vector3.up) && Vector3.Distance(NuraHallSpot, _sahra.transform.position) < 6f) return;
                nura.gameObject.SetActive(true);
                PalaceNobles.HallSpot(NuraHallSpot, nura.transform, out Vector3 spot);
                Teleport.To(nura.transform, spot, Quaternion.identity);
                NpcWalk.Face(nura.transform, _sahra.transform.position);
                return;
            }
            Vector3 d = nura.transform.position - _sahra.transform.position;
            if (Mathf.Abs(d.y) < 3f && d.magnitude < 3.5f) Run(Summons(nura));
        }

        private IEnumerator Summons(TalkableNPC nura)
        {
            int favor = _game.State.Values.TryGetValue("Vashir", out var values) && values.TryGetValue("favor", out int f) ? f : 0;
            SummonsBegun = true; // the king leaves his throne now (PalaceLife), to be in his chamber before Sahra
            NpcWalk.Face(nura.transform, _sahra.transform.position);
            StoryCinema.Begin(_sahra, nura.transform);
            SpeechView.Body = nura.name; // her voice
            yield return Say(QuestRules.SummonsLines(favor >= ConversationController.InvitationFavor));
            SpeechView.Body = null;
            StoryCinema.End();
            Done(QuestRules.KingSummons);
        }

        /// <summary>Aisha next to Nura, on open floor, the two facing each other (Chapter 4, before the silks are shown).</summary>
        public static void BesideNura(TalkableNPC nura, TalkableNPC aisha)
        {
            if (nura == null || aisha == null || !aisha.gameObject.activeInHierarchy) return;
            Vector3 n = nura.transform.position;
            if (Vector3.Distance(n, aisha.transform.position) < 2.2f) return;
            for (int i = 0; i < 12; i++)
            {
                Vector3 at = n + Quaternion.Euler(0f, nura.transform.eulerAngles.y + (i % 2 == 0 ? 15f : -15f) * i, 0f) * Vector3.forward * 1.4f;
                if (!NavMesh.SamplePosition(at, out NavMeshHit hit, 0.5f, NavMesh.AllAreas) || Vector3.Distance(hit.position, n) < 1.1f) continue;
                if (Physics.Linecast(n + Vector3.up, hit.position + Vector3.up, out RaycastHit wall, ~0, QueryTriggerInteraction.Ignore) && wall.collider.GetComponentInParent<TalkableNPC>() == null) continue;
                Teleport.To(aisha.transform, NPCSpawnPoint.FloorBelow(hit.position, aisha.transform), Quaternion.identity);
                NpcWalk.Face(aisha.transform, n);
                NpcWalk.Face(nura.transform, aisha.transform.position);
                return;
            }
        }

        private IEnumerator Letters()
        {
            TalkableNPC nura = FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None).FirstOrDefault(n => n.CharacterId == "Nura");
            TalkableNPC aisha = FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None).FirstOrDefault(n => n.CharacterId == "Aisha");
            if (nura != null)
            {
                // Merve 14.12: the two gossip side by side; at "Turn around" Nura (and Aisha) really turn to Sahra.
                BesideNura(nura, aisha);
                if (aisha != null) { nura.HoldsFacing = aisha.HoldsFacing = true; NpcWalk.Face(nura.transform, aisha.transform.position); }
                StoryCinema.Begin(_sahra, nura.transform);
            }
            for (int i = 0; i < QuestRules.LettersTalk.Length; i++)
            {
                if (i == QuestRules.LettersTurn)
                {
                    if (nura != null) { nura.HoldsFacing = false; NpcWalk.Face(nura.transform, _sahra.transform.position); }
                    if (aisha != null) NpcWalk.Face(aisha.transform, _sahra.transform.position);
                }
                yield return Say(QuestRules.LettersTalk[i]);
            }
            if (aisha != null) aisha.HoldsFacing = false;
            StoryCinema.End();
            ToastView.Show(_game.Flow.Info.Question, NoticeKind.Question);
            Done(QuestRules.HeardLetters);
        }

        // ------------------------------------------------------------------ Chapter 4: the ambush in Zafir's room
        private bool _waiting;

        private void WaitForAmbush()
        {
            // Back before he sees her: walking up to him at the gate is being caught.
            if (_zafir != null && _zafir.gameObject.activeInHierarchy && !HidingSpot.SahraHidden && SuspicionMeter.Instance != null
                && TailRules.IsTooClose(Vector3.Distance(_zafir.transform.position, _sahra.transform.position)))
                SuspicionMeter.Instance.CatchNow(TailRules.SeenFailLine);
            if (_point != null) return;
            _point = StoryPoint.Make("Hide and wait for Zafir", StoryPlaces.At("Place_ZafirHide"), null, _ =>
            {
                Destroy(_point.gameObject);
                _point = null;
                Run(AmbushStep());
            });
            _point.Height = 1.4f;
        }

        private IEnumerator AmbushStep()
        {
            _waiting = true;
            _sahra.SetGameplayInputEnabled(false);
            Vector3 hide = StoryPlaces.At("Place_ZafirHide"), room = StoryPlaces.At("Place_ZafirRoom");
            Vector3 look = room - hide;
            look.y = 0f;
            Teleport.To(_sahra.transform, hide, Quaternion.LookRotation(look));
            Look(look);
            GameObject lamp = Lamp(room + Vector3.up * 2.2f, 7f, 3f);
            _extras.Add(lamp);
            ToastView.Show("You hold your breath in the dark, his knife in your hand.");
            yield return new WaitForSeconds(2.5f);
            Transform z = _zafir.transform;
            Teleport.To(z, StoryPlaces.At("Place_HallEntrance"), Quaternion.LookRotation(Vector3.back));
            _zafir.gameObject.SetActive(true);
            NpcWalk.Walking.Add(_zafir.gameObject);
            yield return NpcWalk.Walk(z, StoryPlaces.At("Place_ZafirDoor"), 2f, null, 20f, true);
            yield return NpcWalk.Walk(z, room, 1.6f, null, 15f, true);
            z.rotation = Quaternion.LookRotation(look); // his back to her
            NpcWalk.Walking.Remove(_zafir.gameObject);
            bool go = false;
            _point = StoryPoint.Make("Hold the knife to his throat", hide + look.normalized * 0.8f, null, _ => go = true);
            _point.Height = 1.4f;
            while (!go) yield return null;
            Destroy(_point.gameObject);
            _point = null;
            Teleport.To(_sahra.transform, z.position - z.forward * 0.9f, z.rotation);
            _waiting = false;
            _sahra.SetGameplayInputEnabled(true);
            _game.SetFlag(QuestRules.Ambush);
            SpeechView.Clear();
            _zafir.Interact(_sahra.gameObject);
        }

        /// <summary>ZafirTail: Sahra saw the letter change hands.</summary>
        public void LetterSeen()
        {
            if (_step == null) Run(Say(QuestRules.LetterSeenTalk));
        }

        // ------------------------------------------------------------------ Chapter 6: Zafir in the trap
        private IEnumerator Trap()
        {
            ClearExtras();
            while (DanceMinigame.Dancing) yield return null;
            Vector3 at = StoryPlaces.At("Place_TrapZafir");
            Vector3 look = _sahra.transform.position - at;
            look.y = 0f;
            Quaternion facing = Quaternion.LookRotation(look);
            yield return Fade(1f, 0.4f);
            PlaceZafir(at, facing);
            GuardAI model = FindObjectsByType<GuardAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderByDescending(x => x.isActiveAndEnabled).FirstOrDefault();
            foreach (float side in new[] { -0.9f, 0.9f })
                if (model != null) _extras.Add(Extra(model.gameObject, NPCSpawnPoint.FloorBelow(at + facing * new Vector3(side, 0f, -0.25f), null), facing));
            Look(-look);
            _extras.Add(Lamp(at + Vector3.up * 2.5f, 9f, 4f));
            ToastView.Show("The curtain tears open. Guards drag Zafir out of the passage.");
            yield return Fade(0f, 0.6f);
            if (_zafir != null) StoryCinema.Begin(_sahra, _zafir.transform);
            yield return Say(QuestRules.TrapTalk);
            StoryCinema.End();
        }

        private void PlaceZafir(Vector3 at, Quaternion facing)
        {
            if (_zafir == null) return;
            Teleport.To(_zafir.transform, at, facing);
            _zafir.gameObject.SetActive(true);
        }

        // The chapter's last lines: "Zafir tears free and catches you as you fall."
        private IEnumerator Caught()
        {
            Vector3 at = _extras.Count > 0 ? _zafir.transform.position : StoryPlaces.At("Place_TrapZafir");
            PlaceZafir(at, _zafir.transform.rotation);
            while (ConversationController.AnyOpen) yield return null;
            yield return new WaitForSeconds(7f);
            Vector3 from = at - _sahra.transform.position;
            from.y = 0f;
            yield return NpcWalk.Walk(_zafir.transform, _sahra.transform.position + from.normalized * 0.8f, 3.5f, null, 5f, true);
            NpcWalk.Face(_zafir.transform, _sahra.transform.position);
        }

        // A guard who only stands there: a copy without its thinking parts.
        private GameObject Extra(GameObject source, Vector3 at, Quaternion facing)
        {
            var off = new GameObject("StoryExtras");
            off.SetActive(false);
            _extras.Add(off);
            GameObject copy = Instantiate(source, off.transform);
            copy.name = "StoryGuard";
            foreach (GuardAI ai in copy.GetComponentsInChildren<GuardAI>(true)) DestroyImmediate(ai);
            foreach (NavMeshAgent agent in copy.GetComponentsInChildren<NavMeshAgent>(true)) DestroyImmediate(agent);
            copy.transform.SetParent(null, false);
            copy.transform.SetPositionAndRotation(at, facing);
            copy.transform.localScale = source.transform.lossyScale;
            copy.SetActive(true);
            foreach (Transform child in copy.transform) if (child.GetComponentInChildren<Animator>(true) != null) child.gameObject.SetActive(true);
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true)) if (r is SkinnedMeshRenderer) r.enabled = true;
            return copy;
        }

        // ------------------------------------------------------------------ Chapter 7: the fire at the temple
        /// <summary>All embers gathered: the spirit stands before the temple and walks into the fire.</summary>
        public void BeginPyre()
        {
            if (_step == null) Run(Pyre());
        }

        private IEnumerator Pyre()
        {
            // Merve 14.12: no jump to the palace gates. Sahra walks to the Crimson Zenith herself, [E] "Rise Again" at its fire,
            // and the sky and the palace light up before the Epilogue.
            Vector3 pyre = StoryPlaces.At("Place_Pyre");
            DayNightManager.Instance.SetGoalOverride(QuestRules.PyreGoal);
            GameObject glow = Fire(pyre);
            _extras.Add(glow);
            bool risen = false;
            _point = StoryPoint.Make(QuestRules.RiseAgain, pyre, null, _ => risen = true);
            _point.Height = 1.2f;
            while (!risen) yield return null;
            Destroy(_point.gameObject);
            _point = null;
            _sahra.SetGameplayInputEnabled(false);
            _waiting = true;
            Look(OutsideNobles.InZenith(1f, 0f) - OutsideNobles.InZenith(0f, 0f)); // toward the fire
            Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.PhoenixRise, pyre, 1f);
            Light lamp = glow.GetComponentInChildren<Light>();
            float lampFrom = lamp != null ? lamp.intensity : 0f;
            Coroutine dawn = StartCoroutine(DayNightManager.Instance.Dawn(QuestRules.DawnSeconds));
            for (float t = 0f; t < QuestRules.DawnSeconds; t += Time.deltaTime)
            {
                if (lamp != null) lamp.intensity = Mathf.Lerp(lampFrom, lampFrom * 3f, Mathf.SmoothStep(0f, 1f, t / QuestRules.DawnSeconds));
                if (t > 1.5f && t - Time.deltaTime <= 1.5f) Ashes.Audio.Sfx.Play(Ashes.Audio.SoundIds.SunRise, 0.8f);
                yield return null;
            }
            yield return dawn;
            yield return new WaitForSeconds(2f);
            _sahra.SetGameplayInputEnabled(true);
            _waiting = false;
            DayNightManager.Instance.SetGoalOverride(null);
            DayNightManager.Instance.Advance();
        }

        // A big warm glow until the real fire is chosen.
        private static GameObject Fire(Vector3 at)
        {
            var root = new GameObject("StoryPyre");
            root.transform.position = at;
            Lamp(at + Vector3.up * 2f, 25f, 12f).transform.SetParent(root.transform, true);
            return root;
        }

        // A warm light where a story moment happens, so it can be seen at night.
        private static GameObject Lamp(Vector3 at, float range, float intensity)
        {
            var lamp = new GameObject("StoryLight").AddComponent<Light>();
            lamp.transform.position = at;
            lamp.color = new Color(1f, 0.6f, 0.3f);
            lamp.range = range;
            lamp.intensity = intensity;
            return lamp.gameObject;
        }

        private void Look(Vector3 direction)
        {
            CameraRig rig = _sahra.GetComponent<CameraRig>();
            if (rig != null && direction.sqrMagnitude > 0.01f) rig.LookAlong(direction);
        }

        private IEnumerator Fade(float to, float seconds)
        {
            if (_black == null)
            {
                var go = new GameObject("StoryFade", typeof(RectTransform), typeof(Canvas), typeof(Image));
                go.transform.SetParent(transform, false);
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 500;
                _black = go.GetComponent<Image>();
                _black.color = Color.clear;
                _black.raycastTarget = false;
            }
            float from = _black.color.a;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                _black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            _black.color = new Color(0f, 0f, 0f, to);
        }
    }
}
