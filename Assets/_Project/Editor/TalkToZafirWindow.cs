// AI-assisted: Claude Code, 17.11.2026, Ashes > Debug > Talk to Zafir: a console conversation through the real prompt and validator (Phase 4). Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Ashes.Data;
using Ashes.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Talks to Zafir in Ch1_ZafirKeyScene with the imported data. In Play Mode with the AI started it uses the
    /// built-in model; otherwise the offline lines. Every reply, the time to first words and the validator notes
    /// are logged to the Console too, so the 5 test lines (GDD 12.4) can be checked and timed.
    /// </summary>
    public class TalkToZafirWindow : EditorWindow
    {
        private const string CharacterId = "Zafir";
        private const string SceneId = "Ch1_ZafirKeyScene";

        private readonly List<ConversationTurn> _history = new List<ConversationTurn>();
        private readonly StringBuilder _log = new StringBuilder();
        private readonly PromptState _state = new PromptState();
        private string _input = "";
        private Vector2 _scroll;
        private bool _busy;
        private string _emotion = "";
        private int _turnsUsed;
        private LLMClient _client;
        private bool _clientUsesModel;

        [MenuItem("Ashes/Debug/Talk to Zafir")]
        public static void Open()
        {
            GetWindow<TalkToZafirWindow>("Talk to Zafir").Show();
        }

        private void OnGUI()
        {
            if (!TryLoad(out CharacterCard card, out SceneCard scene, out LoreBible lore, out FallbackLineTable lines, out ClueTable clues))
            {
                EditorGUILayout.HelpBox("Data missing: run Ashes > Data > Import.", MessageType.Warning);
                return;
            }

            string mode = Application.isPlaying && LocalModelService.Instance != null && LocalModelService.Instance.State == LocalModelState.Ready
                ? "built-in model"
                : "offline lines (enter Play Mode and Ashes > Debug > Start AI for the model)";
            EditorGUILayout.LabelField("Mode: " + mode, EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Turns: " + _turnsUsed + " / " + scene.TurnLimit + "   Values: " +
                                       string.Join(", ", card.Values.Select(v => v.Name + " " + Value(v))), EditorStyles.miniLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            EditorGUILayout.TextArea(_log.Length == 0 ? "Zafir: " + scene.Opener : _log.ToString(), EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();

            using (new EditorGUI.DisabledScope(_busy || _turnsUsed >= scene.TurnLimit))
            {
                _input = EditorGUILayout.TextField("Sahra", _input);
                EditorGUILayout.LabelField(_input.Length + " / " + PromptBuilder.MaxInputCharacters, EditorStyles.miniLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Send") && _input.Trim().Length > 0)
                    {
                        Send(card, scene, lore.Text, lines, clues, _input);
                    }
                    if (GUILayout.Button("Copy prompt to Console"))
                    {
                        LLMRequest request = PromptBuilder.Build(card, lore.Text, scene, BuildState(card, scene, clues), _history, _input);
                        Debug.Log("[Ashes Talk] Prompt:\n" + string.Join("\n\n", request.Messages.Select(m => "[" + m.Role + "]\n" + m.Content)));
                    }
                }
            }
            if (GUILayout.Button("Restart scene"))
            {
                _history.Clear();
                _log.Clear();
                _state.Values.Clear();
                _turnsUsed = 0;
                _emotion = "";
                _client = null;
            }
        }

        private async void Send(CharacterCard card, SceneCard scene, string lore, FallbackLineTable lines, ClueTable clues, string text)
        {
            _busy = true;
            string line = PromptBuilder.CutInput(text);
            _input = "";
            if (_log.Length == 0)
            {
                _log.Append("Zafir: ").Append(scene.Opener).Append('\n');
                _history.Add(new ConversationTurn(false, scene.Opener));
            }
            _log.Append("Sahra: ").Append(line).Append('\n');
            Repaint();

            LLMClient client = Client(lines);
            PromptState state = BuildState(card, scene, clues);
            List<ClueData> available = PromptBuilder.AvailableTalkClues(card.Id, scene.Chapter, clues.Rows, new List<string>());
            LLMRequest request = PromptBuilder.Build(card, lore, scene, state, _history, line);
            request.CurrentEmotion = _emotion;
            ValidationContext context = ValidationContext.FromCard(card, scene, available.Select(c => c.Id));

            TurnReply reply = await ReplyPipeline.GetReplyAsync(client, request, context, null, CancellationToken.None);
            LLMResponse r = reply.Response;
            foreach (KeyValuePair<string, int> delta in r.Deltas)
            {
                RelationshipValueDef def = card.Values.First(v => v.Name == delta.Key);
                _state.Values[delta.Key] = Mathf.Clamp(Value(def) + delta.Value, 0, 100);
            }
            _emotion = r.Emotion;
            if (!reply.TurnNotCounted)
            {
                _turnsUsed++;
            }
            _history.Add(new ConversationTurn(true, line));
            _history.Add(new ConversationTurn(false, r.Reply));

            string gesture = string.IsNullOrEmpty(r.Gesture) ? "" : " [" + r.Gesture + "]";
            _log.Append("Zafir (").Append(r.Emotion).Append(")").Append(gesture).Append(": ").Append(r.Reply).Append('\n');
            if (r.Suggestions.Count > 0)
            {
                _log.Append("   suggestions: ").Append(string.Join(" | ", r.Suggestions)).Append('\n');
            }
            if (r.Beats.Count > 0)
            {
                _log.Append("   beats: ").Append(string.Join(", ", r.Beats)).Append('\n');
            }
            string source = reply.FromFallback ? "fallback line" : "model";
            Debug.Log("[Ashes Talk] Sahra: \"" + line + "\" → Zafir (" + source + ", first words " + reply.FirstTokenSeconds.ToString("0.0") +
                      " s, total " + reply.TotalSeconds.ToString("0.0") + " s, attempts " + reply.Attempts + "): " + r.Reply +
                      (reply.Notes.Count > 0 ? "\n  notes: " + string.Join("; ", reply.Notes) : ""));
            if (_turnsUsed >= scene.TurnLimit)
            {
                _log.Append("Zafir: ").Append(scene.ClosingWeaker).Append("\n(turn limit reached)\n");
            }
            _busy = false;
            Repaint();
        }

        private PromptState BuildState(CharacterCard card, SceneCard scene, ClueTable clues)
        {
            var state = new PromptState();
            foreach (RelationshipValueDef def in card.Values)
            {
                state.Values[def.Name] = Value(def);
            }
            state.ClueHints.AddRange(PromptBuilder.ClueHintsFor(card.Id, scene.Chapter, clues.Rows, new List<string>()));
            return state;
        }

        private int Value(RelationshipValueDef def)
        {
            return _state.Values.TryGetValue(def.Name, out int value) ? value : def.Start;
        }

        private LLMClient Client(FallbackLineTable lines)
        {
            bool useModel = Application.isPlaying && LocalModelService.Instance != null;
            if (_client == null || _clientUsesModel != useModel)
            {
                _client = LLMClientFactory.Create(useModel ? LocalModelService.Instance : null, lines.Rows);
                _client.Hesitating += () => Debug.Log("[Ashes Talk] Zafir hesitates...");
                _clientUsesModel = useModel;
            }
            return _client;
        }

        private static bool TryLoad(out CharacterCard card, out SceneCard scene, out LoreBible lore, out FallbackLineTable lines, out ClueTable clues)
        {
            CharacterTable characters = AssetDatabase.LoadAssetAtPath<CharacterTable>(CsvImporter.CharactersPath);
            SceneTable scenes = AssetDatabase.LoadAssetAtPath<SceneTable>(CsvImporter.ScenesPath);
            lore = AssetDatabase.LoadAssetAtPath<LoreBible>(CsvImporter.LoreBiblePath);
            lines = AssetDatabase.LoadAssetAtPath<FallbackLineTable>(CsvImporter.FallbackLinesPath);
            clues = AssetDatabase.LoadAssetAtPath<ClueTable>(CsvImporter.CluesPath);
            card = characters != null ? characters.Find(CharacterId) : null;
            scene = scenes != null ? scenes.Find(SceneId) : null;
            return card != null && scene != null && lore != null && lines != null && clues != null;
        }
    }
}
