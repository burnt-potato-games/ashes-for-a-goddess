// AI-assisted: Claude Code, 04.12.2026, Ashes > Record > Record UI Tour: plays the real game in Play Mode by itself (Title, Opening, Settings, New Game, loading ritual, Palace, chapter reveal, notices, journal, map, pause, nightfall, dance, Night Survived, next chapter, quit through the Iris) while GameplayRecorder records the Game view (the journal book with its tabs and scrolling: step 9). Reviewed by: pending.
#if ASHES_RECORDER
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Ashes.Core;
using Ashes.Data;
using Ashes.Dialogue;
using Ashes.Gameplay;
using Ashes.Player;
using Ashes.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; Record &gt; Record UI Tour. Opens the Title scene, presses Play and drives the game the way a player would
    /// (through the same public calls the keys use), so every Celestial screen and animation plays in the real scenes, and
    /// records it to Recordings/. Saves go to a temporary folder and the Settings are put back afterwards, so the tour
    /// leaves no trace. Start Unity with -ashesTourExit to quit the editor when the tour is saved.
    /// </summary>
    [InitializeOnLoad]
    public static class UITourRecorder
    {
        private const string Flag = "Ashes.UITour.Pending";

        static UITourRecorder()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("Ashes/Record/Record UI Tour", false, 10)]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetBool(Flag, true);
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Title.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Flag, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                var go = new GameObject("UITour");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<UITourDriver>();
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Flag, false);
                if (System.Environment.GetCommandLineArgs().Contains("-ashesTourExit")) EditorApplication.delayCall += () => EditorApplication.Exit(0);
            }
        }
    }

    /// <summary>The tour itself. Waits are in unscaled time (the pause menu stops the game clock) and every wait has a limit.</summary>
    public class UITourDriver : MonoBehaviour
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private string _saveFolder;
        private float _volume;
        private AIMode _aiMode;

        private IEnumerator Start()
        {
            _volume = GameSettings.Volume;
            _aiMode = GameSettings.AIMode;
            _saveFolder = Path.Combine(Path.GetTempPath(), "AshesTour_" + System.Guid.NewGuid().ToString("N"));
            if (GameManager.Instance != null) GameManager.Instance.UseSaveFolder(_saveFolder);
            LoadBackdrops();
            yield return null;
            GameplayRecorder.Start();
            _startFrame = Time.frameCount;
            yield return Tour();
            yield return Wait(1f);
            GameplayRecorder.Stop();
            GameSettings.Volume = _volume;
            GameSettings.AIMode = _aiMode;
            GameSettings.Save();
            if (Directory.Exists(_saveFolder)) Directory.Delete(_saveFolder, true);
            Log("done");
            EditorApplication.isPlaying = false;
        }

        private static int _startFrame;

        // The step and where it starts in the video (the recorder runs at a fixed 30 frames per second).
        private static void Log(string step) =>
            Debug.Log("[Ashes Tour] " + step + " @ " + ((Time.frameCount - _startFrame) / GameplayRecorder.FrameRate).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s");

        // ------------------------------------------------------------------ stand-in backdrop
        // Start Unity with -ashesTourBackdrops <folder> (scene_day.png, scene_night.png) when the Palace's art is not on this
        // PC: the pictures are put behind every UI canvas in the Palace (day or night by the chapter's phase).
        private Texture2D _day, _night;
        private RawImage _backdrop;
        private GameObject _backdropCanvas;

        private void LoadBackdrops()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-ashesTourBackdrops");
            if (at < 0 || at + 1 >= args.Length) return;
            _day = LoadPicture(Path.Combine(args[at + 1], "scene_day.png"));
            _night = LoadPicture(Path.Combine(args[at + 1], "scene_night.png"));
        }

        private static Texture2D LoadPicture(string path)
        {
            if (!File.Exists(path)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            tex.LoadImage(File.ReadAllBytes(path));
            return tex;
        }

        private bool _brokenHidden;

        // Stand-in mode only: art whose material or shader is missing on this PC draws magenta; hide it for the video.
        private void HideBrokenArt()
        {
            _brokenHidden = true;
            int hidden = 0;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer || r.GetComponentInParent<Canvas>() != null) continue;
                bool broken = false;
                foreach (Material m in r.sharedMaterials)
                {
                    string shader = m != null && m.shader != null ? m.shader.name : "";
                    // URP draws built-in pipeline shaders (Standard, Legacy) in magenta as well.
                    broken |= shader == "" || !m.shader.isSupported || shader == "Hidden/InternalErrorShader"
                              || shader.StartsWith("Standard") || shader.StartsWith("Legacy Shaders/") || shader.StartsWith("Mobile/");
                }
                if (!broken) continue;
                r.enabled = false;
                hidden++;
            }
            Log("stand-in backdrop: hid " + hidden + " renderers with missing materials");
        }

        private void Update()
        {
            if (_day == null) return;
            bool palace = SceneManager.GetActiveScene().name == "Palace";
            if (_backdrop == null && palace)
            {
                var canvasGo = new GameObject("TourBackdrop", typeof(Canvas));
                canvasGo.transform.SetParent(transform, false);
                _backdropCanvas = canvasGo;
                // Far back in the scene (60 m): behind the characters and the world-space prompt, in front of the empty sky.
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.planeDistance = 60f;
                canvas.sortingOrder = -1000;
                var image = new GameObject("Picture", typeof(RectTransform), typeof(RawImage));
                image.transform.SetParent(canvasGo.transform, false);
                var rect = (RectTransform)image.transform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
                _backdrop = image.GetComponent<RawImage>();
                _backdrop.raycastTarget = false;
            }
            if (_backdrop == null) return;
            _backdropCanvas.SetActive(palace);
            Canvas backdropCanvas = _backdropCanvas.GetComponent<Canvas>();
            if (palace && backdropCanvas.worldCamera != Camera.main) backdropCanvas.worldCamera = Camera.main;
            if (palace && !_brokenHidden) HideBrokenArt();
            GameManager game = GameManager.Instance;
            bool day = game == null || game.Flow == null || game.Flow.Phase == DayPhase.Day;
            _backdrop.texture = day || _night == null ? _day : _night;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        private static IEnumerator Until(System.Func<bool> done, float max)
        {
            for (float t = 0f; t < max && !done(); t += Time.unscaledDeltaTime) yield return null;
        }

        private static IEnumerator Select(GameObject item, float hold)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(item);
            yield return Wait(hold);
        }

        private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);

        private bool _questionShown;

        // Sahra steps up to the character (the interact prompt pops in), talks in offline mode, picks the first reply,
        // looks at the History, then leaves. Skipped when the character or the Interactor is not in the scene.
        private IEnumerator Converse(string characterId)
        {
            TalkableNPC npc = FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None)
                .FirstOrDefault(n => string.Equals(n.CharacterId, characterId, System.StringComparison.OrdinalIgnoreCase));
            Interactor interactor = FindFirstObjectByType<Interactor>();
            if (npc == null || interactor == null) { Log("no " + characterId + " or no Interactor: conversation skipped"); yield break; }
            GameSettings.AIMode = AIMode.Offline; // the written lines; put back when the tour ends

            PlayerMovement mover = interactor.GetComponentInParent<PlayerMovement>();
            Transform player = mover != null ? mover.transform : interactor.transform;
            // Held still beside her until the talk ends (on a PC without the level art there is no floor to stand on).
            var body = player.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            if (mover != null) mover.enabled = false;
            Vector3 front = npc.transform.position + npc.transform.forward * 1.6f;
            player.position = new Vector3(front.x, npc.transform.position.y, front.z);
            Vector3 look = npc.transform.position - player.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) player.rotation = Quaternion.LookRotation(look);
            Physics.SyncTransforms();
            // Over Sahra's shoulder toward her, so the prompt above her reads (the camera rig gets it back after the talk).
            Camera cam = Camera.main;
            Behaviour brain = cam != null ? cam.GetComponents<Behaviour>().FirstOrDefault(b => b.GetType().Name == "CinemachineBrain") : null;
            if (brain != null) brain.enabled = false;
            if (cam != null)
            {
                Vector3 away = player.position - npc.transform.position;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : -npc.transform.forward;
                cam.transform.position = npc.PromptPosition + away * 1.6f - Vector3.up * 0.15f + Vector3.Cross(Vector3.up, away) * 0.25f;
                cam.transform.LookAt(npc.PromptPosition - Vector3.up * 0.05f);
            }
            yield return Wait(0.4f);
            interactor.Rescan();
            InteractPromptView prompt = FindFirstObjectByType<InteractPromptView>();
            MethodInfo showPrompt = typeof(InteractPromptView).GetMethod("Show", Private);
            bool focused = ReferenceEquals(interactor.Focus, npc);
            if (!focused)
            {
                // On a PC without the level art her collider can be missing: say why, then show the prompt over her anyway.
                Log("no focus on " + characterId + ": can talk " + npc.CanInteract(interactor.gameObject) + ", colliders " +
                    npc.GetComponentsInChildren<Collider>().Length + ", distance " + Vector3.Distance(interactor.transform.position, npc.transform.position).ToString("0.0"));
                if (prompt != null) showPrompt.Invoke(prompt, new object[] { npc });
            }
            yield return Wait(1.2f);
            if (cam != null) Log("camera " + cam.transform.position.ToString("0.0") + " (rig " + (brain != null ? "off" : "none") + "), Sahra " + player.position.ToString("0.0") + ", " + characterId + " " + npc.transform.position.ToString("0.0"));
            yield return Wait(1.2f); // the prompt pops in over her
            if (focused) interactor.TryInteract();
            else
            {
                if (prompt != null) showPrompt.Invoke(prompt, new object[] { null });
                if (npc.CanInteract(interactor.gameObject)) npc.Interact(interactor.gameObject);
            }
            yield return Until(() => ConversationController.AnyOpen, 3f);
            if (!ConversationController.AnyOpen)
            {
                Log("the conversation did not open");
                if (mover != null) mover.enabled = true;
                if (brain != null) brain.enabled = true;
                if (body != null) body.enabled = true;
                yield break;
            }
            ConversationView view = FindFirstObjectByType<ConversationView>();
            yield return Wait(4.5f); // the screen rises in, her first line
            Button pick = Field<Button[]>(view, "_replyButtons").FirstOrDefault(b => b != null && b.gameObject.activeInHierarchy && b.interactable);
            if (pick != null)
            {
                yield return Select(pick.gameObject, 1.0f);
                pick.onClick.Invoke();
                yield return Wait(5.5f);
            }
            view.ToggleHistory();
            yield return Wait(2.8f);
            view.ToggleHistory();
            yield return Wait(0.8f);
            Button leave = Field<Button>(view, "_leaveButton");
            yield return Select(leave.gameObject, 0.8f);
            leave.onClick.Invoke();
            yield return Wait(1.6f);
            if (ConversationController.AnyOpen) leave.onClick.Invoke(); // "Close" once the scene has ended
            yield return Until(() => !ConversationController.AnyOpen, 8f);
            if (mover != null) mover.enabled = true;
            if (brain != null) brain.enabled = true;
            if (body != null) body.enabled = true;
            yield return Wait(1.0f);
            _questionShown = ToastView.Instance != null && ToastView.Instance.CurrentKind == NoticeKind.Question && !ToastIdle();
        }

        private static bool ToastIdle() => ToastView.Instance == null || (ToastView.Instance.Current == "" && ToastView.Instance.Waiting == 0);

        private static bool MotionIdle() => CelestialMotion.Instance == null || !CelestialMotion.Instance.Busy;

        private IEnumerator Tour()
        {
            CelestialMotion motion = CelestialMotion.Instance;

            // 1 · The Opening, "press any key", the title menu --------------------------------------------
            Log("opening");
            yield return Until(() => motion != null && motion.Frame >= 236, 20f);
            yield return Wait(1.6f);
            if (motion != null) motion.PressAnyKey();
            yield return Until(MotionIdle, 5f);
            yield return Wait(1.2f);
            TitleMenu title = FindFirstObjectByType<TitleMenu>();
            foreach (CrescentMenuItem item in title.GetComponentsInChildren<CrescentMenuItem>())
                if (item.Interactable) yield return Select(item.gameObject, 0.9f);

            // 2 · Settings from the title -----------------------------------------------------------------
            Log("settings");
            title.OpenSettings();
            yield return Wait(1.6f);
            PauseMenu settings = FindFirstObjectByType<PauseMenu>();
            Slider volume = Field<Slider>(settings, "_volumeSlider");
            float start = volume.value;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { volume.value = Mathf.Lerp(start, 0.4f, CelestialEase.Celestial.Evaluate(t)); yield return null; }
            yield return Wait(0.5f);
            Field<Button>(settings, "_offlineButton").onClick.Invoke();
            yield return Wait(1.2f);
            Field<Button>(settings, "_onlineButton").onClick.Invoke();
            yield return Wait(0.8f);
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime) { volume.value = Mathf.Lerp(0.4f, start, CelestialEase.Celestial.Evaluate(t / 0.8f)); yield return null; }
            yield return Wait(0.6f);
            settings.Back();
            yield return Wait(1.2f);

            // 3 · New Game: the loading ritual, the Palace, the Chapter I reveal ----------------------------
            Log("new game");
            yield return Select(title.GetComponentsInChildren<CrescentMenuItem>()[0].gameObject, 0.8f);
            GameManager game = GameManager.Instance;
            game.UseSaveFolder(_saveFolder);
            title.NewGame();
            yield return Until(() => SceneManager.GetActiveScene().name == "Palace", 60f);
            yield return Until(() => ChapterRevealView.AnyShowing, 15f);
            yield return Until(() => !ChapterRevealView.AnyShowing && MotionIdle(), 30f);
            yield return Wait(2.5f);

            // 4 · The interact prompt and a conversation with Nura (offline lines) -----------------------
            Log("conversation");
            if (!game.Journal.HasCatalog) game.UseClues(AssetDatabase.LoadAssetAtPath<ClueTable>("Assets/_Project/Data/SO_Clues.asset"));
            yield return Converse("Nura");

            // 5 · Notices: the question, a secret, a new clue ---------------------------------------------
            Log("notices");
            if (game.IntroPending) game.CompleteIntro();
            yield return Until(ToastIdle, 15f);
            if (!_questionShown)
            {
                ToastView.Show(game.Flow.Info.Question, NoticeKind.Question);
                yield return Wait(0.5f);
                yield return Until(ToastIdle, 15f);
            }
            ToastView.Show("Two guards whisper by the lattice: <b>someone saw a blade</b> under Zafir's silks.", NoticeKind.Secret);
            yield return Wait(0.5f);
            yield return Until(ToastIdle, 15f);
            List<ClueData> clues = game.Journal.Catalog.Where(c => c.Chapter == game.Flow.Chapter && c.Source != ClueSource.DanceReward && !game.Journal.Has(c.Id)).ToList();
            int required = game.Flow.Info.RequiredClues;
            int keep = Mathf.Max(0, required - 1); // one clue held back: it brings the night later
            for (int i = 0; i < Mathf.Min(keep, clues.Count); i++)
            {
                game.AddClue(clues[i].Id, clues[i].Holder);
                yield return Wait(0.5f);
                yield return Until(ToastIdle, 15f);
            }
            yield return Wait(0.8f);

            // 5 · The Rumor Journal as letters --------------------------------------------------------------
            Log("journal");
            RumorJournalView journal = FindFirstObjectByType<RumorJournalView>(FindObjectsInactive.Include);
            journal.Open();
            yield return Wait(3.2f); // the book opens: ribbon, tabs, wax seals stamping, moons
            journal.Turn(1);           // the book: the next tab (the letters: the next letter)
            yield return Wait(1.6f);
            journal.Turn(1);
            yield return Wait(1.6f);
            journal.Turn(-1);
            yield return Wait(0.5f);
            journal.Turn(-1);          // back to All
            yield return Wait(1.2f);
            journal.Scroll(1);         // the book scrolls (W / S)
            yield return Wait(1.4f);
            journal.Close();
            yield return Wait(1.0f);

            // 6 · The palace map and its sealed places -------------------------------------------------------
            Log("map");
            PalaceMapView map = FindFirstObjectByType<PalaceMapView>(FindObjectsInactive.Include);
            map.Open();
            yield return Wait(2.0f);
            PalaceMapView.Pin[] pins = Field<PalaceMapView.Pin[]>(map, "_pins");
            foreach (MapPlace place in new[] { MapPlace.KingsChamber, MapPlace.CrimsonZenith })
            {
                PalaceMapView.Pin pin = pins.FirstOrDefault(p => p.Place == place);
                if (pin == null) continue;
                map.ShowNotice(pin);
                yield return Wait(2.2f);
            }
            map.Close();
            yield return Wait(1.0f);

            // 7 · Pause: the crescent, the Long Count, Settings --------------------------------------------
            Log("pause");
            PauseMenu pause = FindObjectsByType<PauseMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(p => !Field<bool>(p, "_settingsOnly"));
            pause.Open();
            yield return Wait(2.6f);
            CrescentMenuItem[] items = Field<CrescentMenuItem[]>(pause, "_items");
            for (int i = 0; i < 4; i++) if (items[i] != null && items[i].gameObject.activeInHierarchy) yield return Select(items[i].gameObject, 0.7f);
            items[1].Button.onClick.Invoke(); // Settings
            yield return Wait(2.2f);
            pause.Back();
            yield return Wait(1.0f);
            pause.Close();
            yield return Wait(1.4f);

            // 8 · The last clue: nightfall, the Eclipse, "Night falls" --------------------------------------
            Log("nightfall");
            ClueData last = game.Journal.Catalog.FirstOrDefault(c => c.Chapter == game.Flow.Chapter && c.Source != ClueSource.DanceReward && !game.Journal.Has(c.Id));
            if (last != null && DayNightManager.Instance != null && DayNightManager.Instance.CluesMissing > 0) game.AddClue(last.Id, last.Holder);
            yield return Until(() => game.Flow.Phase != DayPhase.Day, 12f);
            if (game.Flow.Phase == DayPhase.Day && DayNightManager.Instance != null) DayNightManager.Instance.ForceNightfall();
            yield return Wait(0.5f);
            yield return Until(() => MotionIdle() && ToastIdle(), 20f);
            yield return Wait(1.5f);

            // 9 · The dance, then Night Survived ------------------------------------------------------------
            Log("dance");
            DanceMinigame dance = FindFirstObjectByType<DanceMinigame>();
            if (dance != null)
            {
                dance.Begin(FindFirstObjectByType<PlayerMovement>());
                yield return null;
                StartCoroutine(AutoDance(dance));
                yield return Until(() => NightSurvivedView.AnyShowing, 90f);
                Log("night survived");
                yield return Wait(6.5f);
                if (NightSurvivedView.Instance != null) NightSurvivedView.Instance.Continue();
                yield return Until(() => !DanceMinigame.Dancing, 5f);
                yield return Until(ToastIdle, 10f);
                yield return Wait(1.0f);
            }

            // 10 · On to the next chapter: the Ember Burn and the Chapter II reveal --------------------------
            Log("next chapter");
            int chapter = game.Flow.Chapter;
            for (float t = 0f; t < 45f && game.Flow.Chapter == chapter; t += Time.unscaledDeltaTime)
            {
                if (game.Flow.Phase != DayPhase.Ending && DayNightManager.Instance != null && !DayNightManager.Instance.IsBusy && !ConversationController.AnyOpen)
                {
                    DayNightManager.Instance.Advance();
                    yield return Wait(0.4f);
                    t += 0.4f;
                }
                yield return null;
            }
            yield return Until(() => ChapterRevealView.AnyShowing, 10f);
            yield return Until(() => !ChapterRevealView.AnyShowing && MotionIdle(), 30f);
            yield return Until(ToastIdle, 12f);
            yield return Wait(1.5f);

            // 11 · Pause again (the Long Count has moved on), then quit through the Astrolabe Iris ----------
            Log("quit");
            pause = FindObjectsByType<PauseMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(p => !Field<bool>(p, "_settingsOnly"));
            pause.Open();
            yield return Wait(3.0f);
            items = Field<CrescentMenuItem[]>(pause, "_items");
            yield return Select(items[3].gameObject, 0.8f);
            items[3].Button.onClick.Invoke(); // Quit to Title → the confirm page
            yield return Wait(2.0f);
            items[0].Button.onClick.Invoke(); // Leave the Palace (the confirm page's first item)
            yield return Until(() => SceneManager.GetActiveScene().name == "Title", 20f);
            yield return Until(MotionIdle, 10f);
            yield return Wait(3.5f);
        }

        // Presses each lane on its beat, as a good dancer would, and misses about one note in nine.
        private static IEnumerator AutoDance(DanceMinigame dance)
        {
            object grader = null;
            for (int i = 0; i < 30 && grader == null; i++) { grader = typeof(DanceMinigame).GetField("_grader", Private).GetValue(dance); yield return null; }
            if (grader == null) yield break;
            var times = (List<float>)grader.GetType().GetField("Times").GetValue(grader);
            var lanes = (List<int>)grader.GetType().GetField("Lanes").GetValue(grader);
            MethodInfo now = typeof(DanceMinigame).GetMethod("Now", Private);
            MethodInfo press = typeof(DanceMinigame).GetMethod("OnLane", Private);
            for (int n = 0; n < times.Count; n++)
            {
                while (DanceMinigame.Dancing && (float)now.Invoke(dance, null) < times[n] - 0.03f) yield return null;
                if (!DanceMinigame.Dancing) yield break;
                if (n % 9 != 4) press.Invoke(dance, new object[] { lanes[n] });
            }
        }
    }
}
#endif
