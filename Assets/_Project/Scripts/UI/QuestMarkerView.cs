// AI-assisted: Codex, 20.12.2026, HUD marker for the current quest. Reviewed by pending.
// AI-assisted: Codex, 21.12.2026, distance labels and NPC proximity fade. Reviewer pending.
using System.Collections;
using TMPro;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    // One destination at a time. Reconsider periodically as characters move and quests advance.
    public sealed class QuestMarkerView : MonoBehaviour
    {
        private RectTransform _badge, _pointer;
        private Canvas _hud;
        private Transform _target;
        private Vector3 _offset;
        private bool _fixed;
        private ConversationController _talk;
        private CanvasGroup _visibility;
        private TextMeshProUGUI _distance;
        private Transform _sahra;
        private bool _npc;
        private int _metres;

        public static float Opacity(float metres, bool npc) =>
            npc ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.6f, 6f, metres)) : 1f;

        public static int DistanceLabel(float metres) => metres >= 20f ? Mathf.RoundToInt(metres) : 0;

        private static RectTransform Glyph(Transform parent, bool arrow)
        {
            var image = new GameObject(arrow ? "Quest direction" : "Quest mark", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(QuestGlyph)).GetComponent<QuestGlyph>();
            image.raycastTarget = false;
            image.Arrow = arrow;
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.sizeDelta = arrow ? new Vector2(22, 18) : new Vector2(52, 58);
            return rect;
        }

        private void Awake()
        {
            _hud = GetComponent<Canvas>();
            _badge = Glyph(transform, false);
            _visibility = _badge.gameObject.AddComponent<CanvasGroup>();
            _visibility.blocksRaycasts = false;
            _pointer = Glyph(_badge, true);
            var panel = new GameObject("Quest distance", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(QuestGlyph)).GetComponent<QuestGlyph>();
            panel.DistanceFrame = true;
            panel.rectTransform.SetParent(_badge, false);
            panel.rectTransform.sizeDelta = new Vector2(96, 32);
            panel.raycastTarget = false;
            _distance = new GameObject("Metres", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            _distance.rectTransform.SetParent(panel.transform, false);
            _distance.rectTransform.sizeDelta = new Vector2(66, 25);
            _distance.enableAutoSizing = true;
            _distance.fontSizeMin = 13;
            _distance.fontSizeMax = 19;
            _distance.textWrappingMode = TextWrappingModes.NoWrap;
            var goal = GetComponentInChildren<TMP_Text>(true);
            if (goal != null && goal.font != null) _distance.font = goal.font;
            _distance.alignment = TextAlignmentOptions.Center;
            _distance.fontSize = 19;
            _distance.color = new Color32(255, 232, 168, 255);
            _distance.raycastTarget = false;
            panel.gameObject.SetActive(false);
            _badge.gameObject.SetActive(false);
        }

        private void OnEnable() => StartCoroutine(Track());

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_badge != null) _badge.gameObject.SetActive(false);
        }

        private IEnumerator Track()
        {
            float refresh = 0;
            var frame = (RectTransform)transform;
            while (true)
            {
                yield return null;
                var day = DayNightManager.Instance;
                var game = GameManager.Instance;
                var cam = Camera.main;
                if (!_hud.enabled || cam == null || day == null || day.IsBusy || game == null ||
                    game.Flow == null || !game.Flow.IsRunning || Time.timeScale == 0 ||
                    ConversationController.AnyOpen || StoryCinema.Playing || DanceMinigame.Dancing)
                {
                    _badge.gameObject.SetActive(false);
                    refresh = 0;
                    continue;
                }
                if (Time.time >= refresh)
                {
                    refresh = Time.time + 0.5f;
                    _fixed = false;
                    _npc = false;
                    _target = null;
                    SelectGoal(game, day);
                }
                if (!_fixed && (_target == null || !_target.gameObject.activeInHierarchy))
                {
                    _badge.gameObject.SetActive(false);
                    continue;
                }
                Vector3 world = _fixed ? _offset : _target.position + _offset;
                Vector3 destination = _fixed ? _offset - Vector3.up * 2.6f : _target.position;
                float range = _sahra != null ? Vector3.Distance(_sahra.position, destination) : 0f;
                _visibility.alpha = Opacity(range, _npc);
                int metres = DistanceLabel(range);
                if (_metres != metres)
                {
                    _metres = metres;
                    _distance.transform.parent.gameObject.SetActive(metres > 0);
                    if (metres > 0) _distance.SetText("{0} m", metres);
                }
                Vector3 view = cam.WorldToViewportPoint(world);
                Vector2 pos = Project(view, frame.rect.size, out Vector2 direction);
                // Reserve room under the badge for both a downward arrow and the label.
                bool arrowBelow = direction.y < -.5f;
                if (metres > 0)
                {
                    float drop = arrowBelow ? 65f : 48f;
                    pos.y = Mathf.Max(pos.y, -frame.rect.height * .5f + drop + 18f);
                    ((RectTransform)_distance.transform.parent).anchoredPosition = Vector2.down * drop;
                }
                _badge.anchoredPosition = pos;
                _pointer.gameObject.SetActive(direction != Vector2.zero);
                _pointer.anchoredPosition = direction * 36;
                if (direction != Vector2.zero)
                    _pointer.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, direction));
                _badge.gameObject.SetActive(true);
            }
        }

        public static Vector2 Project(Vector3 view, Vector2 size, out Vector2 direction)
        {
            Vector2 delta = Vector2.Scale((Vector2)view - Vector2.one * 0.5f, size);
            Vector2 bound = Vector2.Max(Vector2.one, size * 0.5f - Vector2.one * 58);
            if (view.z <= 0)
            {
                // A point behind the camera projects onto the opposite side.
                delta = new Vector2(-delta.x, 0);
                if (Mathf.Abs(delta.x) < 1) delta = Vector2.right;
            }
            float scale = Mathf.Max(Mathf.Abs(delta.x) / bound.x, Mathf.Abs(delta.y) / bound.y);
            direction = view.z <= 0 || scale > 1 ? delta.normalized : Vector2.zero;
            return direction == Vector2.zero ? delta : delta / scale;
        }

        private void Mark(Component item, Vector3 position)
        {
            _npc = item is TalkableNPC || (item is StoryPoint point && point.GetComponentInParent<TalkableNPC>() != null);
            _target = item.transform;
            _offset = position - _target.position;
        }

        private void SelectGoal(GameManager game, DayNightManager day)
        {
            var flow = game.Flow;
            int chapter = flow.Chapter;
            var quests = StoryQuests.Instance;
            var player = quests != null ? quests.Sahra : null;
            _sahra = player;
            if (player == null) return;
            // AI-assisted: Codex, 21.12.2026, point directly at the stranger after the water carrier. Reviewer pending.
            if (QuestRules.OnTheRoad(chapter, flow.Phase, game.HasFlag, game.IntroPending)
                && !QuestRules.MeetingZafir(chapter, flow.Phase, game.HasFlag, game.IntroPending))
            {
                var road = quests.ArrivalRoad;
                if (road == null || road.Length < 2) return;
                Vector3 point = road[road.Length - 1];
                for (int i = 0; i < QuestRules.Way.Length; i++)
                    if (!game.HasFlag(QuestRules.Way[i]))
                    {
                        Arrival.Spot(road, i, out point, out _);
                        _npc = true;
                        break;
                    }
                _fixed = true;
                _offset = point + Vector3.up * 2.6f;
                return;
            }
            var action = quests.ActivePoint;
            if (action != null && action.CanInteract(player.gameObject))
            {
                Mark(action, action.PromptPosition + Vector3.up * 0.7f);
                return;
            }
            float nearest = float.MaxValue;
            bool Closer(Component item)
            {
                float distance = (item.transform.position - player.position).sqrMagnitude;
                if (distance >= nearest) return false;
                nearest = distance;
                return true;
            }
            if (chapter == EmberRules.Chapter)
            {
                foreach (var ember in FindObjectsByType<SoulEmber>(FindObjectsSortMode.None))
                    if (!game.HasFlag(EmberRules.Flag(ember.EmberNumber)) && Closer(ember))
                        Mark(ember, ember.transform.position + Vector3.up * 2);
                return;
            }
            string person = null, scene = null;
            bool clues = false;
            if (game.IntroPending)
            {
                if (QuestRules.MeetingZafir(chapter, flow.Phase, game.HasFlag, true)) person = "Zafir";
                else scene = flow.Info.IntroSceneId;
            }
            else if (flow.Phase == DayPhase.Night)
            {
                if (!ConversationController.NightDanceOpen(flow.Info, game.HasFlag(ConversationController.NightSceneFlag(chapter))))
                    scene = flow.Info.NightSceneId;
                else if (chapter == 3 && !game.HasFlag(QuestRules.KingSummons)) person = "Nura";
                else
                {
                    var stage = DanceStage.For(chapter);
                    if (stage != null && stage.CanInteract(player.gameObject)) Mark(stage, stage.PromptPosition);
                    return;
                }
            }
            else if (flow.Phase == DayPhase.KeyScene)
            {
                if (ZafirTail.Active && ZafirTail.AtFountain)
                {
                    var knife = FindFirstObjectByType<KnifeTake>();
                    if (knife != null && knife.CanInteract(player.gameObject)) Mark(knife, knife.PromptPosition);
                    return;
                }
                scene = flow.Info.KeySceneId;
            }
            else if (flow.Phase == DayPhase.Day)
            {
                if (chapter == 2)
                {
                    foreach (var place in FindObjectsByType<KnifeHidingPlace>(FindObjectsSortMode.None))
                        if (place.CanInteract(player.gameObject) && Closer(place)) Mark(place, place.PromptPosition);
                    if (_target != null) return;
                }
                if (chapter == 4 && !game.HasFlag(QuestRules.HeardLetters)) person = "Nura";
                else if (day.CluesMissing > 0) clues = true;
            }
            if (person == null && string.IsNullOrEmpty(scene) && !clues) return;
            if (_talk == null) _talk = FindFirstObjectByType<ConversationController>();
            var found = clues ? new HashSet<string>(game.Journal.FoundIds) : null;
            foreach (var npc in FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None))
            {
                if (!npc.enabled) continue;
                if (clues)
                {
                    if (!npc.CanInteract(player.gameObject) || !npc.UsesLLM ||
                        !ConversationController.HasNewClueFor(npc.CharacterId, chapter, game.Journal.Catalog, found)) continue;
                }
                else if (person != null ? npc.CharacterId != person :
                    !string.Equals(scene, _talk != null ? _talk.SceneIdFor(npc) : npc.SceneId, System.StringComparison.OrdinalIgnoreCase)) continue;
                if (Closer(npc)) Mark(npc, npc.PromptPosition + Vector3.up * 0.7f);
            }
        }
    }
}
