// AI-assisted: Codex, 18.12.2026, share UI typography and limit everyday role labels to close range. Reviewer: pending.
// AI-assisted: Codex, 18.12.2026, visible LLM character names and interrupted conversation cleanup. Reviewer: pending.
// AI-assisted: Claude Code, 17.11.2026, talkable character placeholder: "E: Talk" starts a scene event and stops Sahra (Phase 2; the real conversation comes in Phase 5; unavailable line for characters without a scene yet: 23.11.2026; talk gate before the chapter intro: 24.11.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, faces Sahra through the small scenes too (at night they turned back to the dance floor while talking). Reviewed by: pending.
using System;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// On P_Zafir, P_Vashir and the other talkable characters. Phase 2 only logs the scene start and
    /// pauses Sahra's movement; E again leaves. Phase 5 hands the scene to the SceneDirector.
    /// </summary>
    public class TalkableNPC : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _displayName = "Zafir";
        [SerializeField] private string _characterId = "Zafir";
        [SerializeField] private string _sceneId = "Ch1_ZafirKeyScene";
        [SerializeField] private bool _usesLLM = true;
        [SerializeField] private float _promptHeight = 2.1f;

        [Tooltip("Said (as a toast) while this character has no scene yet, e.g. Vashir in Chapter 1.")]
        [SerializeField] private string _unavailableLine = "";

        [Tooltip("No prompt at all in chapters without a scene for this character (Vashir: only present until Chapter 3).")]
        [SerializeField] private bool _silentWithoutScene;

        private PlayerMovement _talkingWith;
        private Quaternion _postRotation;
        private float _turnBack; // seconds left turning back to the post after a talk
        private float _endedAt = -100f;
        private const float ReopenSeconds = 1.5f;
        private const float TurnSpeed = 540f; // degrees a second: about a third of a second for a half turn

        public bool SilentWithoutScene => _silentWithoutScene;

        /// <summary>Name shown to the player.</summary>
        // AI-assisted: Codex, 21.12.2026, keep his identity off the nameplate until he introduces himself. Reviewer pending.
        public string DisplayName => _characterId == "Zafir" && Core.GameManager.Instance != null &&
            Core.GameManager.Instance.ZafirUnknown ? Core.QuestRules.Stranger : _displayName;

        /// <summary>Row id in SO_Characters.</summary>
        public string CharacterId => _characterId;

        /// <summary>Row id in SO_Scenes.</summary>
        public string SceneId => _sceneId;

        /// <summary>The short line shown when there is no scene with this character yet (empty = none).</summary>
        public string UnavailableLine => _unavailableLine;

        /// <summary>False for the king's servant and ambient NPCs (fixed lines).</summary>
        public bool UsesLLM => _usesLLM;

        /// <summary>True while a scene with this character is open.</summary>
        public bool InConversation => _talkingWith != null;

        /// <summary>A scene with this character started.</summary>
        public static event Action<TalkableNPC> SceneStarted;

        /// <summary>A scene with this character ended.</summary>
        public static event Action<TalkableNPC> SceneEnded;

        public Vector3 PromptPosition => transform.position + Vector3.up * _promptHeight;

        public string GetInteractPrompt()
        {
            return InConversation ? "Leave" : "Talk";
        }

        /// <summary>
        /// Set by ConversationController: false hides the "E: Talk" prompt for a character (Chapter 1: only Nura
        /// can be talked to until Sahra has met her). Null = everyone can be talked to.
        /// </summary>
        public static Func<TalkableNPC, bool> TalkAllowed;

        public bool CanInteract(GameObject interactor)
        {
            if (!isActiveAndEnabled || (StoryCinema.Playing && !InConversation)) return false;
            // A short pause after a talk ends, so E pressed again doesn't open it straight away.
            if (!InConversation && Time.time - _endedAt < ReopenSeconds) return false;
            if (!InConversation && NpcWalk.Walking.Contains(gameObject)) return false; // on the way somewhere
            return InConversation || TalkAllowed == null || TalkAllowed(this);
        }

        public void Interact(GameObject interactor)
        {
            if (InConversation)
            {
                EndScene();
                return;
            }
            _talkingWith = interactor.GetComponent<PlayerMovement>();
            // Merve 25.11 "if we are talking to an NPC they must face us": turn to Sahra, back to the post afterwards.
            if (_turnBack <= 0f) _postRotation = transform.rotation;
            _turnBack = 0f;
            if (_talkingWith != null)
            {
                _talkingWith.SetGameplayInputEnabled(false);
            }
            Debug.Log("Start scene: " + _displayName + " (" + _sceneId + ")");
            SceneStarted?.Invoke(this);
        }

        /// <summary>Ends the scene and gives Sahra her movement back.</summary>
        public void EndScene()
        {
            if (_talkingWith != null)
            {
                _talkingWith.SetGameplayInputEnabled(true);
            }
            _talkingWith = null;
            _turnBack = 1f;
            _endedAt = Time.time;
            Debug.Log("End scene: " + _displayName);
            SceneEnded?.Invoke(this);
        }

        /// <summary>A story scene turns this person itself (Chapter 4: Nura talks to Aisha first).</summary>
        public bool HoldsFacing { get; set; }

        private TMPro.TextMeshPro _nameplate;

        private void OnDisable()
        {
            if (_nameplate != null) _nameplate.enabled = false;
            if (InConversation) EndScene();
        }

        internal static void UpdateNameplate(ref TMPro.TextMeshPro labelText, Transform owner, Vector3 prompt,
            string displayName, bool main, bool zafir = false)
        {
            float range = main ? 16f : 6.5f;
            Camera cam = !ConversationController.AnyOpen && !StoryCinema.Playing && !string.IsNullOrWhiteSpace(displayName)
                ? Camera.main : null;
            Vector3 point = prompt + Vector3.up * 0.32f;
            bool visible = cam != null;
            float distance = visible ? Vector3.Distance(cam.transform.position, point) : 0f;
            if (visible)
            {
                Vector3 screen = cam.WorldToViewportPoint(point);
                visible = distance < range && screen.z > 0f && screen.x > 0f && screen.x < 1f && screen.y > 0f && screen.y < 1f;
                if (visible && Physics.Linecast(cam.transform.position, point, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    visible = hit.transform.IsChildOf(owner);
            }
            if (!visible)
            {
                if (labelText != null) labelText.enabled = false;
                return;
            }
            if (labelText == null)
            {
                var label = new GameObject("NPC Name");
                label.transform.SetParent(owner, false);
                labelText = label.AddComponent<TMPro.TextMeshPro>();
                labelText.alignment = TMPro.TextAlignmentOptions.Center;
                labelText.fontSize = main ? 3f : 2.6f;
                labelText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                labelText.fontStyle = TMPro.FontStyles.Bold;

                labelText.richText = false;
                labelText.color = zafir ? new Color32(255, 85, 76, 255) : main ? new Color32(255, 211, 102, 255) : new Color32(247, 231, 204, 255);
            }
            labelText.enabled = true;
            var toast = Ashes.UI.ToastView.Instance;
            if (toast != null && toast.TagFont != null && labelText.font != toast.TagFont)
            {
                labelText.font = toast.TagFont;
                labelText.outlineWidth = 0.18f;
            }
            // AI-assisted: Codex, 19.12.2026, use the same small-cap glyph height for every letter. Reviewer: pending.
            if (!string.Equals(labelText.text, displayName, StringComparison.OrdinalIgnoreCase) ||
                (labelText.text.Length > 0 && char.IsUpper(labelText.text[0])))
                labelText.text = displayName.ToLowerInvariant();
            labelText.transform.SetPositionAndRotation(point, cam.transform.rotation);
            labelText.transform.localScale = Vector3.one * (Mathf.Clamp(distance * 0.12f, 0.5f, 1.6f) / Mathf.Max(0.01f, owner.lossyScale.y));
            labelText.alpha = Mathf.Clamp01((range - distance) / 3f);
        }

        private void LateUpdate()
        {
            UpdateNameplate(ref _nameplate, transform, PromptPosition, InConversation ? null : DisplayName, UsesLLM, CharacterId == "Zafir");
            if (_talkingWith != null)
            {
                Vector3 look = _talkingWith.transform.position - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), TurnSpeed * Time.deltaTime);
            }
            else if (StoryCinema.With(transform) && StoryQuests.Instance != null && StoryQuests.Instance.Sahra != null && !HoldsFacing)
            {
                Vector3 look = StoryQuests.Instance.Sahra.position - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), TurnSpeed * Time.deltaTime);
                _turnBack = 1f; // back to the post once the scene is over
            }
            else if (_turnBack > 0f)
            {
                _turnBack -= Time.deltaTime;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, _postRotation, TurnSpeed * Time.deltaTime);
            }
        }

        public void SetInteractionFocus(bool focused)
        {
            // Highlight comes with Tuana's art (outline or emissive); the prompt shows focus for now.
        }
    }
}
