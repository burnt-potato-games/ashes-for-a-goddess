// AI-assisted: Claude Code, 07.12.2026, a talking scene as a small film (Merve 07.12: "cinematic cutscenes for some filler talking scenes"): black bars, the camera cuts to whoever speaks and moves in slowly. Reviewed by: pending.
using System.Linq;
using Ashes.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.Gameplay
{
    public class StoryCinema : MonoBehaviour
    {
        private static StoryCinema _instance;

        private PlayerMovement _sahra;
        private Transform _other, _shotOf;
        private CinemachineCamera _camera;
        private RectTransform _top, _bottom;
        private Vector3 _from, _look;
        private float _shotAt, _bars;
        private bool _on;

        public static bool Playing => _instance != null && _instance._on;

        /// <summary>Sahra stands still and the film starts; "other" is who she talks to.</summary>
        public static void Begin(PlayerMovement sahra, Transform other)
        {
            if (sahra == null || other == null) return;
            if (_instance == null) _instance = new GameObject("StoryCinema").AddComponent<StoryCinema>();
            _instance.Open(sahra, other);
        }

        public static void End()
        {
            if (Playing) _instance.Close();
        }

        /// <summary>Cuts to the speaker of this line (narration and unknown voices keep the shot).</summary>
        public static void Line(string line)
        {
            if (!Playing) return;
            Ashes.UI.SpeechRules.Split(line, out string who, out _);
            Transform speaker = who == "Sahra" ? _instance._sahra.transform
                : FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None).Where(n => n.DisplayName == who || n.CharacterId == who).Select(n => n.transform).FirstOrDefault();
            if (speaker == null && who.Length > 0) speaker = _instance._other; // a passer-by without a name of their own
            if (speaker != null && Vector3.Distance(speaker.position, _instance._sahra.transform.position) < 15f) _instance.Cut(speaker);
        }

        private void Open(PlayerMovement sahra, Transform other)
        {
            _sahra = sahra;
            _other = other;
            _shotOf = null;
            if (_camera == null) Build();
            _on = true;
            sahra.SetGameplayInputEnabled(false);
            NpcWalk.Face(sahra.transform, other.position);
            Cut(other);
            _camera.gameObject.SetActive(true);
        }

        private void Close()
        {
            _on = false;
            if (_camera != null) _camera.gameObject.SetActive(false);
            if (_sahra != null) _sahra.SetGameplayInputEnabled(true);
        }

        private void Cut(Transform speaker)
        {
            if (speaker == _shotOf) return;
            _shotOf = speaker;
            Transform listener = speaker == _sahra.transform ? _other : _sahra.transform;
            _look = speaker.position + Vector3.up * 1.4f;
            Vector3 toward = listener.position - speaker.position;
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.01f) toward = speaker.forward;
            float apart = toward.magnitude;
            toward.Normalize();
            // Over the listener's shoulder when they stand close, else from the listener's side; always on the same side of the two.
            Vector3 side = Vector3.Cross(Vector3.up, toward) * (speaker == _sahra.transform ? -1f : 1f);
            float back = apart < 2.6f ? Mathf.Max(apart + 0.8f, 1.9f) : 2.2f;
            Vector3 ray = toward * back + side * 0.75f + Vector3.up * 0.2f;
            _from = _look + ray;
            // Never inside a wall.
            foreach (RaycastHit hit in Physics.SphereCastAll(_look, 0.15f, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                if (hit.distance <= 0f || hit.collider.GetComponentInParent<CharacterController>() != null || hit.collider.GetComponentInParent<Animator>() != null
                    || hit.collider.GetComponentInParent<TalkableNPC>() != null || hit.collider.GetComponentInParent<GuardAI>() != null) continue;
                _from = _look + ray.normalized * Mathf.Max(0.7f, hit.distance - 0.1f);
                break;
            }
            _shotAt = Time.time;
            Place();
            _camera.PreviousStateIsValid = false; // a cut, not a swing
        }

        private void Place()
        {
            Vector3 at = Vector3.Lerp(_from, _look, Mathf.Min(0.12f, 0.02f * (Time.time - _shotAt)));
            _camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(_look - at));
        }

        private void LateUpdate()
        {
            _bars = Mathf.MoveTowards(_bars, _on ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
            if (_top != null) _top.sizeDelta = _bottom.sizeDelta = new Vector2(0f, 95f * Mathf.SmoothStep(0f, 1f, _bars));
            if (!_on) return;
            if (_shotOf == null || _sahra == null) { Close(); return; }
            Place();
        }

        private void Build()
        {
            var cam = new GameObject("StoryCamera");
            cam.transform.SetParent(transform, false);
            cam.SetActive(false);
            _camera = cam.AddComponent<CinemachineCamera>();
            _camera.Priority = 100;
            LensSettings lens = _camera.Lens;
            lens.FieldOfView = 34f;
            _camera.Lens = lens;
            var bars = new GameObject("Bars", typeof(Canvas), typeof(CanvasScaler));
            bars.transform.SetParent(transform, false);
            var canvas = bars.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1; // under the speech box
            var scaler = bars.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _top = Bar(bars.transform, 1f);
            _bottom = Bar(bars.transform, 0f);
        }

        private static RectTransform Bar(Transform parent, float y)
        {
            var go = new GameObject("Bar", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, y);
            rect.anchorMax = new Vector2(1f, y);
            rect.pivot = new Vector2(0.5f, y);
            rect.sizeDelta = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            return rect;
        }
    }
}
