// AI-assisted: Codex, 20.12.2026, Chapter 1 Zafir greeting before Nura. Reviewed by pending.
// AI-assisted: Claude Code, 17.11.2026, opens the conversation screen when E is pressed on a talkable character and gives control back on Close (Phase 5; warm-up when the model gets ready, Phase 6 fix 6; NPCBrain per character, offline trees, first-words log, outcomes: Phase 7, 18.11.2026; SceneFinished event, AnyOpen and the chapter heading from GameManager: Phase 8, 22.11.2026; clues into the Rumor Journal, key scene gate: Phase 9, 23.11.2026; one talk per day with a repeat line: Phase 9 fix, 23.11.2026; AnyOpenChanged for the HUD, side characters' clues only from written lines, chapter intro (Nura first) and clue questions locked until then: Phase 9 playtest fix, 23.11.2026; a short line for characters without a scene yet: 23.11.2026; only the intro character can be talked to before the intro: 24.11.2026; AI mode from Settings: Phase 15, 04.12.2026). Zafir's Affection kept in the save for the Epilogue route: 09.12.2026. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, no camera shot and a silk swish when someone walking brushes Sahra off (Merve 15.12). Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, in Chapter 3 the summons after the audience comes from Nura in the Throne Hall (Merve 16.12). Reviewed by Merve Özal.
// AI-assisted: Codex, 18.12.2026, quicker conversation framing and interrupted talk cleanup. Reviewer: pending.
using System;
using System.Collections.Generic;
using System.Linq;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Data;
using Ashes.Dialogue;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// Scene glue: TalkableNPC.SceneStarted → SceneDirector + ConversationView, input map Conversation,
    /// cursor free; Close → input map Exploration. Uses the built-in model when LocalModelService is ready,
    /// otherwise the offline lines.
    /// </summary>
    public class ConversationController : MonoBehaviour
    {
        [Header("Data (Assets/_Project/Data)")]
        [SerializeField] private CharacterTable _characters;
        [SerializeField] private SceneTable _scenes;
        [SerializeField] private ClueTable _clues;
        [SerializeField] private FallbackLineTable _fallbackLines;
        [SerializeField] private LoreBible _loreBible;
        [SerializeField] private OfflineTreeTable _offlineTrees;

        [Header("Screen")]
        [SerializeField] private ConversationView _view;

        [Header("Chapter (until SO_Chapters exists)")]
        [SerializeField] private string _chapterTitle = "Chapter 1 · The Garden of Dusk";
        [SerializeField] private string _chapterGoal = "Why does the other dancer carry a blade?";

        private TalkableNPC _npc;
        private SceneDirector _director;
        private LLMClient _client;
        private PlayerInputRouter _router;
        private Interactor _interactor;
        private LocalModelService _service;
        private LocalModelService _clientService;

        /// <summary>A conversation scene ended (scene id, outcome); DayNightManager ends the key scene phase on it.</summary>
        public static event Action<string, SceneOutcome> SceneFinished;

        /// <summary>True while any conversation screen is open (the chapter ending waits for it).</summary>
        public static bool AnyOpen
        {
            get => _anyOpen;
            private set
            {
                if (_anyOpen == value) return;
                _anyOpen = value;
                AnyOpenChanged?.Invoke(value);
            }
        }

        private static bool _anyOpen;

        /// <summary>A conversation screen opened (true) or closed (false); the HUD goal line hides while one is open.</summary>
        public static event Action<bool> AnyOpenChanged;

        // One brain per character for this play session, so values carry over between talks (GameManager later).
        private readonly Dictionary<string, NPCBrain> _brains = new Dictionary<string, NPCBrain>(System.StringComparer.OrdinalIgnoreCase);
        private readonly FirstWordsLog _firstWords = new FirstWordsLog();

        private void OnEnable()
        {
            TalkableNPC.SceneStarted += OnSceneStarted;
            TalkableNPC.TalkAllowed = CanTalkNow;
            _current = this;
            if (_view != null) _view.Closed += Close;
        }

        private void OnDisable()
        {
            TalkableNPC.SceneStarted -= OnSceneStarted;
            if (TalkableNPC.TalkAllowed == (System.Func<TalkableNPC, bool>)CanTalkNow) TalkableNPC.TalkAllowed = null;
            if (_current == this) _current = null;
            if (_view != null) _view.Closed -= Close;
            if (_npc != null)
            {
                AnyOpen = false;
                if (_npc.InConversation) _npc.EndScene();
                _npc = null;
            }
        }

        private void OnSceneStarted(TalkableNPC npc)
        {
            if (_npc != null || !npc.UsesLLM)
            {
                return;
            }
            GameManager opening = GameManager.Instance;
            // AI-assisted: Codex, 21.12.2026, share the gate encounter state with the nameplate. Reviewer pending.
            if (opening != null && opening.ZafirUnknown)
            {
                npc.EndScene();
                if (npc.CharacterId == "Zafir" && StoryQuests.Instance != null)
                    StoryQuests.Instance.Chat(npc.transform, QuestRules.FirstMeeting, null, () =>
                    {
                        opening.CompleteFirstMeeting();
                        DayNightManager.Instance?.SetGoalOverride(null);
                    });
                return;
            }
            CharacterCard card = _characters != null ? _characters.Find(npc.CharacterId) : null;
            SceneCard scene = _scenes != null ? _scenes.Find(SceneIdFor(npc)) : null;
            if (scene == null && _scenes != null)
            {
                // No scene with this character in this chapter: one short line, no conversation.
                string busy = string.IsNullOrWhiteSpace(npc.UnavailableLine) ? "Not now. I have work to do." : npc.UnavailableLine;
                Debug.Log("[Ashes Talk] " + npc.DisplayName + " (no scene this chapter): " + busy);
                Brief(npc, npc.DisplayName + ": " + busy);
                return;
            }
            if (card == null || scene == null || _view == null)
            {
                Debug.LogWarning("[Ashes Talk] No card or scene for " + npc.CharacterId + " / " + npc.SceneId + "; run Ashes > Data > Import.");
                npc.EndScene();
                return;
            }

            GameManager game = GameManager.Instance;
            // Merve 24.11: at night the side characters don't talk; they send Sahra to the Throne Hall (or to bed later on).
            // Chapter 3: Vashir's audience is the night's own scene; it opens at nightfall, not by day.
            bool nightScene = IsNightScene(game, scene);
            if (nightScene && game.Flow.Phase == DayPhase.Day)
            {
                ToastView.Show(npc.DisplayName + " will hold audience at nightfall.");
                npc.EndScene();
                return;
            }
            string nightLine = game != null && game.Flow.IsRunning
                ? NightRefusal(game.Flow.Phase, IsKeyScene(game, scene) || (nightScene && game.Flow.Phase == DayPhase.Night), scene) : null;
            if (nightLine != null)
            {
                Debug.Log("[Ashes Talk] " + npc.DisplayName + " (night): " + nightLine);
                Brief(npc, npc.DisplayName + ": " + nightLine);
                return;
            }
            if (game != null) game.UseClues(_clues);
            // Merve 06.12 "why can I spam talks with Nura": a used-up talk opens again only for a clue that became available since.
            if (game != null && game.IsSceneSpent(scene.Id)
                && !HasCluesBeyond(card.Id, scene.Chapter, _clues != null ? _clues.Rows : null, game.Journal.FoundIds.ToList(), SpentWith(scene.Id)))
            {
                string line = RepeatLine(scene);
                Debug.Log("[Ashes Talk] " + npc.DisplayName + " (already talked today): " + line);
                Brief(npc, npc.DisplayName + ": " + line);
                return;
            }
            string refusal = KeySceneRefusal(game, npc, scene);
            if (refusal != null)
            {
                Debug.Log("[Ashes Talk] " + npc.DisplayName + " refuses: " + refusal);
                Brief(npc, refusal);
                return;
            }

            _npc = npc;
            if (!_brains.TryGetValue(card.Id, out NPCBrain brain))
            {
                brain = new NPCBrain(card);
                _brains[card.Id] = brain;
                if (game != null) LoadRouteValue(game.State, brain);
            }
            _director = new SceneDirector(Client(), card, scene, _loreBible != null ? _loreBible.Text : "", _clues != null ? _clues.Rows : null,
                brain, _offlineTrees != null ? _offlineTrees.ForScene(scene.Id) : null, game != null ? game.Journal.FoundIds : null);
            // Side characters give clues only from their written lines; key scenes keep the model / offline tree path.
            _director.AuthoredCluesOnly = !IsKeyScene(game, scene);
            // Before the chapter intro (Chapter 1: meet Nura first) the others keep their clue questions back.
            _director.CluesLocked = ClueQuestionsLocked(game, scene);
            SceneDirector director = _director;
            string holder = card.Id;
            director.ClueFound += id =>
            {
                ClueAddResult result = GameManager.Instance != null ? GameManager.Instance.AddClue(id, holder) : ClueAddResult.Unknown;
                if (result != ClueAddResult.Added) Debug.Log("[Ashes Clue] " + id + " from " + holder + " not added: " + result);
            };
            // Chapter 7 (level-design §10): each soul ember replays a line Sahra really said; her key-scene lines come first.
            bool keyScene = IsKeyScene(game, scene);
            director.LinePosted += (who, line) =>
            {
                GameManager gm = GameManager.Instance;
                if (gm == null || who != "Sahra" || !gm.Flow.IsRunning) return;
                int chapter = gm.Flow.Chapter;
                if (keyScene || !gm.State.PlayerLines.ContainsKey(chapter)) gm.State.PlayerLines[chapter] = line;
            };
            director.SceneEnded += outcome =>
            {
                Debug.Log("[Ashes Talk] Scene " + scene.Id + " ended: " + outcome + ", turns " + director.TurnsUsed +
                          ", beats " + string.Join(", ", director.BeatsMet) + ", values " + ValuesText(brain));
                GameManager gm = GameManager.Instance;
                if (gm != null && ShouldLockScene(outcome, director.TurnsUsed, IsKeyScene(gm, scene)))
                {
                    gm.MarkSceneSpent(scene.Id);
                    _availableWhenSpent[scene.Id] = new HashSet<string>(PromptBuilder.AvailableTalkClues(card.Id, scene.Chapter, _clues != null ? _clues.Rows : null, gm.Journal.FoundIds.ToList()).Select(c => c.Id));
                }
                if (gm != null && IsNightScene(gm, scene) && director.TurnsUsed > 0) FinishNightScene(gm, brain);
                if (gm != null) SaveRouteValue(gm.State, brain);
                SceneFinished?.Invoke(scene.Id, outcome);
            };
            director.StateChanged += state => Debug.Log("[Ashes Talk] Director: " + state);
            director.ThresholdReached += id => Debug.Log("[Ashes Talk] Unlocked: " + id);
            director.ReplyReady += OnReplyReady;
            SetPlayerInConversation(true);
            AnyOpen = true;
            ChapterFlow flow = GameManager.Instance != null ? GameManager.Instance.Flow : null;
            bool running = flow != null && flow.IsRunning;
            StoryCinema.Begin(FindFirstObjectByType<PlayerMovement>(), npc.transform, true);
            director.LinePosted += (who, line) => StoryCinema.Speaks(who == "Sahra");
            StartCoroutine(OpenScreen(director, running ? flow.Info.Heading : _chapterTitle, running ? flow.Info.Question : _chapterGoal));
        }

        // Merve 08.12 "small cutscenes for every talking action even llm ones": first the two of them in the picture, then the talk.
        private System.Collections.IEnumerator OpenScreen(SceneDirector director, string title, string goal)
        {
            if (StoryCinema.Playing) yield return new WaitForSeconds(0.75f);
            if (_director != director) yield break;
            _view.Show(director, title, goal);
            _service = LocalModelService.Instance;
            if (_service != null) _service.StateChanged += OnModelStateChanged;
        }

        // One or two sentences as a small scene; where no scene can play, just the line.
        private static void Brief(TalkableNPC npc, string line)
        {
            npc.EndScene();
            if (OnTheMove(npc))
            {
                // Merve 15.12: talking to Zafir while he walks, "the camera pans him to walking in a weird angle not even showing his
                // face and we need to add one sfx for that part": no shot on someone walking away; Sahra turns to him, a silk swish.
                if (StoryQuests.Instance != null && StoryQuests.Instance.Sahra != null) NpcWalk.Face(StoryQuests.Instance.Sahra, npc.transform.position);
                Sfx.At(SoundIds.ClothSilk, npc.transform.position + Vector3.up * 1.2f, 0.9f);
                SpeechView.Say(line);
                return;
            }
            if (ZafirTail.Active || StoryQuests.Instance == null || !StoryQuests.Instance.Chat(npc.transform, new[] { line })) SpeechView.Say(line);
        }

        /// <summary>Somebody walking somewhere (Zafir between his day spots, a story walk) gets no camera shot.</summary>
        public static bool OnTheMove(TalkableNPC npc) => npc != null && (NpcWalk.Walking.Contains(npc.gameObject) || (npc.CharacterId == "Zafir" && ZafirTail.OnHisWay));

        /// <summary>Said when Sahra comes back to a day conversation already held, if the scene card has no line.</summary>
        public const string GenericRepeatLine = "I've told you what I know. Come back another day.";

        /// <summary>The scene's repeat line, or the generic one.</summary>
        public static string RepeatLine(SceneCard scene)
        {
            return scene != null && !string.IsNullOrWhiteSpace(scene.RepeatLine) ? scene.RepeatLine.Trim() : GenericRepeatLine;
        }

        /// <summary>Said at night by a side character whose scene card has no NightLine.</summary>
        public const string GenericNightLine = "The bell has rung. Go to the Throne Hall before the king notices you're missing.";

        /// <summary>Said by side characters after the dance (key scene and chapter end), when the night is nearly over.</summary>
        public const string LateNightLine = "It's late, dancer. Go and rest.";

        /// <summary>
        /// Side characters don't hold conversations at night (Merve 24.11). Night: the scene's NightLine (a nudge to
        /// the Throne Hall) or the generic one. After the dance (KeyScene, Ending): a short "go and rest".
        /// The chapter's key scene keeps its own rules (KeySceneRefusal). Null = the conversation may start.
        /// </summary>
        public static string NightRefusal(DayPhase phase, bool isKeyScene, SceneCard scene)
        {
            if (isKeyScene) return null;
            if (phase == DayPhase.Night)
                return scene != null && !string.IsNullOrWhiteSpace(scene.NightLine) ? scene.NightLine.Trim() : GenericNightLine;
            if (phase == DayPhase.KeyScene || phase == DayPhase.Ending) return LateNightLine;
            return null;
        }

        /// <summary>
        /// A day conversation is used up once at least one turn was spoken (Leave before talking keeps it open).
        /// Key scenes keep their own rules (they end the chapter's day/night loop).
        /// </summary>
        public static bool ShouldLockScene(SceneOutcome outcome, int turnsUsed, bool isKeyScene)
        {
            // Merve 06.12 "why can I spam talks with Nura": leaving after talking also uses the conversation up (it opens again only for a new clue).
            return !isKeyScene && turnsUsed > 0 && outcome != SceneOutcome.None;
        }

        /// <summary>
        /// A held conversation opens again when the character now has a clue to give that unlocked since
        /// (level-design: a second talk with Nura after any other clue gives ch1_nura_lantern_house).
        /// </summary>
        // The clues this character could still give when the talk was used up (this session; a loaded save knows none).
        private static readonly Dictionary<string, HashSet<string>> _availableWhenSpent = new Dictionary<string, HashSet<string>>();

        private static ICollection<string> SpentWith(string sceneId) => _availableWhenSpent.TryGetValue(sceneId, out HashSet<string> ids) ? ids : null;

        /// <summary>A clue with a topic that is available now and was not when the talk was used up (null = none known: any available clue).</summary>
        public static bool HasCluesBeyond(string characterId, int chapter, IEnumerable<ClueData> clues, ICollection<string> foundClueIds, ICollection<string> availableWhenSpent) =>
            PromptBuilder.AvailableTalkClues(characterId, chapter, clues, foundClueIds).Any(c => !string.IsNullOrWhiteSpace(c.Topic) && (availableWhenSpent == null || !availableWhenSpent.Contains(c.Id)));

        public static bool HasNewClueFor(string characterId, int chapter, IEnumerable<ClueData> clues, ICollection<string> foundClueIds)
        {
            return PromptBuilder.AvailableTalkClues(characterId, chapter, clues, foundClueIds).Any(c => !string.IsNullOrWhiteSpace(c.Topic));
        }

        private static bool IsNightScene(GameManager game, SceneCard scene)
        {
            return game != null && game.Flow.IsRunning && scene != null && !string.IsNullOrEmpty(game.Flow.Info.NightSceneId)
                   && string.Equals(scene.Id, game.Flow.Info.NightSceneId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Favor needed for Vashir's own invitation at the audience (level-design §6); below it Nura brings it later.</summary>
        public const int InvitationFavor = 60;

        public const string LateInvitationLine = "Later, Nura finds you. \"The king will see you dance in his chamber after all. Don't make me regret it.\"";

        /// <summary>True when the night's dance may begin: chapters with a night scene (Vashir's audience) need it done first.</summary>
        public static bool NightDanceOpen(ChapterInfo info, bool nightSceneDone) => info == null || string.IsNullOrEmpty(info.NightSceneId) || nightSceneDone;

        /// <summary>Flag set when the chapter's night scene is over.</summary>
        public static string NightSceneFlag(int chapter) => "night_scene_done_ch" + chapter;

        // Vashir's audience ended: his favor is saved; the invitation comes from him (Favor 60) or later through Nura.
        private static void FinishNightScene(GameManager game, NPCBrain brain)
        {
            int favor = brain != null && brain.Has(NPCBrain.Favor) ? brain.Get(NPCBrain.Favor) : 0;
            int saved = game.State.Values.TryGetValue("Vashir", out Dictionary<string, int> v) && v.TryGetValue("favor", out int f) ? f : 0;
            game.AddValue("Vashir", "favor", favor - saved);
            game.SetFlag(NightSceneFlag(game.Flow.Chapter));
            // Chapter 3: Nura brings the summons in the Throne Hall (StoryQuests; QuestRules sets the goal, Merve 16.12).
            if (game.Flow.Chapter != 3)
            {
                if (favor < InvitationFavor) SpeechView.Say(LateInvitationLine);
                if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride("Dance for the king in his chamber.");
            }
            Debug.Log("[Ashes Talk] Audience over: Vashir favor " + favor + (favor >= InvitationFavor ? " (invited)" : " (late invitation through Nura)"));
        }

        /// <summary>Zafir's Affection decides the route and the Epilogue video; it lives in the save, not only in memory.</summary>
        public const string RouteCharacter = "Zafir";

        /// <summary>A new brain for Zafir starts from the saved Affection (Continue, a new session).</summary>
        public static void LoadRouteValue(AshesSaveData state, NPCBrain brain)
        {
            if (state?.Values == null || brain == null || !IsRouteCharacter(brain) || !brain.Has(NPCBrain.Affection)) return;
            if (state.Values.TryGetValue(RouteCharacter, out Dictionary<string, int> values) && values != null
                && values.TryGetValue(NPCBrain.Affection, out int saved))
            {
                brain.Set(NPCBrain.Affection, saved);
            }
        }

        /// <summary>After each talk with Zafir his Affection goes into the save (StoryVideo.EpilogueFor reads it).</summary>
        public static void SaveRouteValue(AshesSaveData state, NPCBrain brain)
        {
            if (state?.Values == null || brain == null || !IsRouteCharacter(brain) || !brain.Has(NPCBrain.Affection)) return;
            if (!state.Values.TryGetValue(RouteCharacter, out Dictionary<string, int> values) || values == null)
            {
                values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                state.Values[RouteCharacter] = values;
            }
            values[NPCBrain.Affection] = brain.Get(NPCBrain.Affection);
        }

        private static bool IsRouteCharacter(NPCBrain brain) =>
            brain.Card != null && string.Equals(brain.Card.Id, RouteCharacter, StringComparison.OrdinalIgnoreCase);

        private static bool IsKeyScene(GameManager game, SceneCard scene)
        {
            return game != null && game.Flow.IsRunning && scene != null
                   && string.Equals(scene.Id, game.Flow.Info.KeySceneId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The chapter's key scene opens only in the KeyScene phase, which comes after nightfall, and night falls
        /// only with the required clues (Phase 9 gate: Zafir refuses with 2 clues and talks with 3).
        /// Null = the scene may start. Scenes that are not the current key scene are never refused.
        /// </summary>
        public static string KeySceneRefusal(GameManager game, TalkableNPC npc, SceneCard scene)
        {
            if (game == null || !game.Flow.IsRunning || scene == null) return null;
            ChapterFlow flow = game.Flow;
            ChapterInfo info = flow.Info;
            if (!string.Equals(scene.Id, info.KeySceneId, StringComparison.OrdinalIgnoreCase)) return null;
            if (flow.Phase == DayPhase.KeyScene) return null;
            int missing = info.RequiredClues - game.Journal.CountIn(flow.Chapter);
            if (flow.Phase == DayPhase.Day && missing > 0)
            {
                return npc.DisplayName + " brushes you off. Learn more first (" + missing + (missing == 1 ? " more clue)." : " more clues).");
            }
            if (flow.Phase == DayPhase.Ending) return npc.DisplayName + " has said enough for tonight.";
            return npc.DisplayName + " is not ready to talk yet. " + (flow.Phase == DayPhase.Day ? "Go to perform first." : "Finish the night first.");
        }

        // 13.11 playtest fix 6: when the model finishes loading mid-scene, warm it up at once and let Sahra type.
        private void OnModelStateChanged(LocalModelState state)
        {
            if (_director == null)
            {
                return;
            }
            if (state == LocalModelState.Ready)
            {
                _director.WarmUp();
            }
            _director.RefreshSuggestions(); // offline tree choices ↔ model suggestions
            _view.Refresh();
        }

        private void Close()
        {
            if (_npc == null)
            {
                _view.Hide();
                return;
            }
            if (_service != null)
            {
                _service.StateChanged -= OnModelStateChanged;
                _service = null;
            }
            _director?.End();
            _view.Hide();
            StoryCinema.End();
            SceneCard closedScene = _director?.Scene;
            TalkableNPC npc = _npc;
            _npc = null;
            _director = null;
            AnyOpen = false;
            // End the NPC's scene before the Interactor comes back on, so its first scan reads "Talk", not "Leave".
            npc.EndScene();
            SetPlayerInConversation(false);
            CompleteIntroIfThisWasIt(closedScene);
        }

        /// <summary>
        /// The intro conversation was closed (any close counts): the short moment shows (Chapter 1: Sahra glimpses
        /// Zafir's blade), then the chapter question, and the clue questions open for everyone.
        /// </summary>
        private static void CompleteIntroIfThisWasIt(SceneCard scene)
        {
            GameManager game = GameManager.Instance;
            if (game == null || scene == null || !game.IntroPending || !IsIntroScene(game, scene)) return;
            ChapterInfo info = game.Flow.Info;
            game.CompleteIntro();
            if (!string.IsNullOrWhiteSpace(info.IntroMoment)) ToastView.Show(info.IntroMoment);
            if (info.Number != 4) ToastView.Show(info.Question, NoticeKind.Question); // Chapter 4: only once she has heard of the letters (StoryQuests);
            // the "New question" tag says what it is (Phase 15)
        }

        // Merve 24.11: until Sahra has found Nura, nobody else can be talked to (no "E: Talk" prompt at all).
        private static bool CanTalkNow(TalkableNPC npc)
        {
            GameManager game = GameManager.Instance;
            // Chapter 1 Do 2: while Sahra tails Zafir to the fountain he can't be talked to; the knife comes first.
            string sceneId = _current != null ? _current.SceneIdFor(npc) : npc != null ? npc.SceneId : "";
            if (npc != null && npc.SilentWithoutScene && string.IsNullOrEmpty(sceneId)) return false;
            if (ZafirTail.Active && npc != null && game != null && game.Flow.IsRunning
                && string.Equals(sceneId, game.Flow.Info.KeySceneId, StringComparison.OrdinalIgnoreCase)) return false;
            if (StoryQuests.BlocksTalk(npc)) return false; // their moment in the story comes first
            bool introPending = game != null && game.IntroPending;
            // Also allow meeting him directly when entering through another route.
            if (game != null && game.ZafirUnknown)
                return npc != null && npc.CharacterId == "Zafir";
            return TalkAllowedDuringIntro(introPending, introPending ? game.Flow.Info.IntroSceneId : "", sceneId);
        }

        private static ConversationController _current;

        /// <summary>The scene this character holds in the current chapter (Phase 13: one scene id per character per chapter).</summary>
        public string SceneIdFor(TalkableNPC npc)
        {
            if (npc == null) return "";
            GameManager game = GameManager.Instance;
            if (_scenes == null || game == null || !game.Flow.IsRunning) return npc.SceneId;
            SceneCard scene = PickScene(_scenes.Rows, npc.CharacterId, game.Flow.Chapter, game.Flow.Info.KeySceneId, npc.SceneId,
                                        game.Flow.Info.IntroSceneId, game.IntroPending);
            return scene != null ? scene.Id : "";
        }

        /// <summary>
        /// The character's scene in this chapter: the chapter's key scene if it is theirs, otherwise their first scene
        /// of the chapter (e.g. Ch2_NuraDay), otherwise the scene set on the character if it belongs to this chapter.
        /// Null = no scene this chapter (a short "unavailable" line instead).
        /// </summary>
        public static SceneCard PickScene(IEnumerable<SceneCard> scenes, string characterId, int chapter, string keySceneId, string fallbackId,
                                          string introSceneId = "", bool introPending = false)
        {
            if (scenes == null) return null;
            var mine = scenes.Where(s => s != null && s.Chapter == chapter && s.Characters != null
                                        && s.Characters.Any(c => string.Equals(c, characterId, StringComparison.OrdinalIgnoreCase))).ToList();
            // Chapter 4: Omar has a morning visit (the intro) and a day scene; the intro first, then the day scene.
            SceneCard intro = mine.FirstOrDefault(s => !string.IsNullOrEmpty(introSceneId) && string.Equals(s.Id, introSceneId, StringComparison.OrdinalIgnoreCase));
            if (intro != null)
            {
                if (introPending) return intro;
                if (mine.Count > 1) mine.Remove(intro);
            }
            SceneCard key = mine.FirstOrDefault(s => string.Equals(s.Id, keySceneId, StringComparison.OrdinalIgnoreCase));
            if (key != null) return key;
            if (mine.Count > 0) return mine[0];
            return scenes.FirstOrDefault(s => s != null && s.Chapter == chapter && string.Equals(s.Id, fallbackId, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>While the chapter intro is pending, only the intro conversation (Chapter 1: Nura) can be started.</summary>
        public static bool TalkAllowedDuringIntro(bool introPending, string introSceneId, string npcSceneId)
        {
            return !introPending || string.Equals(npcSceneId, introSceneId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True while the chapter intro is not done and this is not the intro conversation (or a key scene).</summary>
        public static bool ClueQuestionsLocked(GameManager game, SceneCard scene)
        {
            return game != null && scene != null && game.IntroPending && !IsIntroScene(game, scene) && !IsKeyScene(game, scene);
        }

        private static bool IsIntroScene(GameManager game, SceneCard scene)
        {
            return game != null && game.Flow.IsRunning && scene != null
                   && string.Equals(scene.Id, game.Flow.Info.IntroSceneId, StringComparison.OrdinalIgnoreCase);
        }

        // GDD 13.5 early warning number: time to the first words of each model reply.
        private void OnReplyReady(TurnReply reply)
        {
            if (_firstWords.Record(reply))
            {
                string text = "[Ashes AI] " + _firstWords.Describe(reply.FirstTokenSeconds);
                if (_firstWords.TooSlow)
                {
                    Debug.LogWarning(text);
                }
                else
                {
                    Debug.Log(text);
                }
            }
        }

        private static string ValuesText(NPCBrain brain)
        {
            var parts = new List<string>();
            foreach (KeyValuePair<string, int> value in brain.Values)
            {
                parts.Add(value.Key + " " + value.Value);
            }
            return parts.Count > 0 ? string.Join(", ", parts) : "none";
        }

        private LLMClient Client()
        {
            // The online provider checks the model state on every request, so one client per model service is enough.
            LocalModelService service = LocalModelService.Instance;
            if (_client == null || _clientService != service)
            {
                _client = LLMClientFactory.Create(service, _fallbackLines != null ? _fallbackLines.Rows : null);
                _clientService = service;
            }
            _client.Mode = GameSettings.AIMode; // Settings: Online (the model when ready) or Offline (Phase 15, 04.12.2026)
            return _client;
        }

        private void SetPlayerInConversation(bool talking)
        {
            if (_router == null) _router = FindFirstObjectByType<PlayerInputRouter>();
            if (_interactor == null) _interactor = FindFirstObjectByType<Interactor>();
            if (_router != null) _router.SetMode(talking ? InputMode.Conversation : InputMode.Exploration);
            if (_interactor != null) _interactor.enabled = !talking;
        }
    }
}
