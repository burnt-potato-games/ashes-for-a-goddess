// AI-assisted: Claude Code, 17.11.2026, opens the conversation screen when E is pressed on a talkable character and gives control back on Close (Phase 5; warm-up when the model gets ready, Phase 6 fix 6). Reviewed by: pending.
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

        private void OnEnable()
        {
            TalkableNPC.SceneStarted += OnSceneStarted;
            if (_view != null) _view.Closed += Close;
        }

        private void OnDisable()
        {
            TalkableNPC.SceneStarted -= OnSceneStarted;
            if (_view != null) _view.Closed -= Close;
        }

        private void OnSceneStarted(TalkableNPC npc)
        {
            if (_npc != null || !npc.UsesLLM)
            {
                return;
            }
            CharacterCard card = _characters != null ? _characters.Find(npc.CharacterId) : null;
            SceneCard scene = _scenes != null ? _scenes.Find(npc.SceneId) : null;
            if (card == null || scene == null || _view == null)
            {
                Debug.LogWarning("[Ashes Talk] No card or scene for " + npc.CharacterId + " / " + npc.SceneId + "; run Ashes > Data > Import.");
                npc.EndScene();
                return;
            }

            _npc = npc;
            _director = new SceneDirector(Client(), card, scene, _loreBible != null ? _loreBible.Text : "", _clues != null ? _clues.Rows : null);
            _director.SceneEnded += full => Debug.Log("[Ashes Talk] Scene " + scene.Id + " ended (" + (full ? "full" : "weaker") + " closing), turns " + _director.TurnsUsed);
            SetPlayerInConversation(true);
            _view.Show(_director, _chapterTitle, _chapterGoal);
            _service = LocalModelService.Instance;
            if (_service != null)
            {
                _service.StateChanged += OnModelStateChanged;
            }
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
            TalkableNPC npc = _npc;
            _npc = null;
            _director = null;
            SetPlayerInConversation(false);
            npc.EndScene();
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
