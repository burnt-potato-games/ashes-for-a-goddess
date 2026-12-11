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
        private bool _on, _screen;
        private float _wideUntil, _backAt;
        private int _cuts;
        private Transform _next;

        public static bool Playing => _instance != null && _instance._on;

        /// <summary>This one is in the film now.</summary>
        public static bool With(Transform person) => Playing && (_instance._other == person || (_instance._sahra != null && _instance._sahra.transform == person));

        /// <summary>Sahra stands still and the film starts; "other" is who she talks to.</summary>
        public static void Begin(PlayerMovement sahra, Transform other, bool talkScreen = false)
        {
            if (sahra == null || other == null) return;
            if (_instance == null) _instance = new GameObject("StoryCinema").AddComponent<StoryCinema>();
            _instance._screen = talkScreen;
            _instance.Open(sahra, other);
        }

        /// <summary>The conversation screen: Sahra speaks (a look at her, then back) or the other one does.</summary>
        public static void Speaks(bool sahra)
        {
            if (!Playing) return;
            _instance.Next(sahra ? _instance._sahra.transform : _instance._other);
            _instance._backAt = sahra ? Time.time + 2f : 0f;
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
            if (speaker != null && Vector3.Distance(speaker.position, _instance._sahra.transform.position) < 15f) _instance.Next(speaker);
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
            CharacterActs acts = other.GetComponent<CharacterActs>();
            if (acts != null && acts.Current.StartsWith("Dance")) acts.Stop(); // nobody dances while they talk
            _cuts = 0;
            _backAt = 0f;
            _next = other;
            Wide();
            _camera.gameObject.SetActive(true);
        }

        private void Close()
        {
            _on = false;
            if (_camera != null) _camera.gameObject.SetActive(false);
            if (_sahra != null) _sahra.SetGameplayInputEnabled(true);
        }

        // Every talk opens with both of them in the picture.
        private void Wide()
        {
            _wideUntil = Time.time + 1.7f;
            Vector3 a = _sahra.transform.position, b = _other.position;
            Vector3 toward = b - a;
            toward.y = 0f;
            toward = toward.sqrMagnitude > 0.01f ? toward.normalized : _sahra.transform.forward;
            _look = (a + b) * 0.5f + Vector3.up * 1.15f;
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            float far = Mathf.Clamp(Vector3.Distance(a, b) * 0.9f + 2.2f, 3.2f, 6f);
            Vector3 one = Clear(_look, side * far + Vector3.up * 0.45f - toward * 0.6f), two = Clear(_look, -side * far + Vector3.up * 0.45f - toward * 0.6f);
            _from = (one - _look).sqrMagnitude >= (two - _look).sqrMagnitude ? one : two;
            _shotAt = Time.time;
            Place();
            _camera.PreviousStateIsValid = false;
        }

        private void Next(Transform speaker)
        {
            if (Time.time < _wideUntil) _next = speaker;
            else Cut(speaker);
        }

        private void Cut(Transform speaker)
        {
            if (speaker == _shotOf) return;
            _shotOf = speaker;
            bool close = ++_cuts % 3 == 0; // now and then a close-up
            Transform listener = speaker == _sahra.transform ? _other : _sahra.transform;
            if (_screen) { ScreenShot(speaker, listener); return; }
            _look = speaker.position + Vector3.up * 1.4f;
            Vector3 toward = listener.position - speaker.position;
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.01f) toward = speaker.forward;
            float apart = toward.magnitude;
            toward.Normalize();
            // Over the listener's shoulder when they stand close, else from the listener's side; always on the same side of the two.
            Vector3 side = Vector3.Cross(Vector3.up, toward) * (speaker == _sahra.transform ? -1f : 1f);
            float back = close ? 1.45f : apart < 2.6f ? Mathf.Max(apart + 0.8f, 1.9f) : 2.2f;
            Vector3 ray = toward * back + side * (close ? 0.4f : 0.75f) + Vector3.up * 0.2f;
            _from = Clear(_look, ray);
            _shotAt = Time.time;
            Place();
            _camera.PreviousStateIsValid = false; // a cut, not a swing
        }

        // With the conversation screen on (text below, portrait on the right): head to thigh, left of the middle, from far enough
        // (Merve 08.12 "it's too close when I talk to Nura or Aisha"). The listener ends up behind the portrait.
        private void ScreenShot(Transform speaker, Transform listener)
        {
            const float far = 3.6f;
            float top = speaker.position.y + 1.65f;
            Animator body = speaker.GetComponentInChildren<Animator>();
            Transform head = body != null && body.isHuman ? body.GetBoneTransform(HumanBodyBones.Head) : null;
            if (head != null) top = head.position.y + 0.25f;
            Vector3 toward = listener.position - speaker.position;
            toward.y = 0f;
            toward = toward.sqrMagnitude > 0.01f ? toward.normalized : speaker.forward;
            Vector3 chest = new Vector3(speaker.position.x, top - 0.45f, speaker.position.z);
            float best = -1f;
            foreach (float angle in new[] { 34f, -34f, 52f, -52f, 70f, -70f, 16f })
            {
                Vector3 at = Clear(chest, Quaternion.AngleAxis(angle, Vector3.up) * toward * far);
                float clear = Vector3.Distance(at, chest);
                if (clear < best + 0.3f) continue;
                best = clear;
                _from = at;
            }
            float height = 2f * Mathf.Max(best, 1f) * Mathf.Tan(17f * Mathf.Deg2Rad);
            Vector3 ahead = chest - _from;
            ahead.y = 0f;
            _look = chest + Vector3.Cross(Vector3.up, ahead.normalized) * (height * 0.27f);
            _look.y = top - height * 0.33f;
            _from.y = _look.y + 0.08f;
            _shotAt = Time.time;
            Place();
            _camera.PreviousStateIsValid = false;
        }

        /// <summary>The end of this ray from "look", or the last free place before a wall.</summary>
        public static Vector3 Clear(Vector3 look, Vector3 ray)
        {
            foreach (RaycastHit hit in Physics.SphereCastAll(look, 0.15f, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                if (hit.distance <= 0f || hit.collider.GetComponentInParent<CharacterController>() != null || hit.collider.GetComponentInParent<Animator>() != null
                    || hit.collider.GetComponentInParent<TalkableNPC>() != null || hit.collider.GetComponentInParent<GuardAI>() != null) continue;
                return look + ray.normalized * Mathf.Max(0.7f, hit.distance - 0.1f);
            }
            return look + ray;
        }

        private void Place()
        {
            Vector3 at = Vector3.Lerp(_from, _look, Mathf.Min(_screen && _shotOf != null ? 0.03f : 0.12f, 0.02f * (Time.time - _shotAt)));
            _camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(_look - at));
        }

        private void LateUpdate()
        {
            _bars = Mathf.MoveTowards(_bars, _on ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
            if (_top != null) _top.sizeDelta = _bottom.sizeDelta = new Vector2(0f, 95f * Mathf.SmoothStep(0f, 1f, _bars));
            if (!_on) return;
            if (_other == null || _sahra == null) { Close(); return; }
            if (_shotOf == null && Time.time >= _wideUntil) Cut(_next != null ? _next : _other);
            if (_backAt > 0f && Time.time >= _backAt) { _backAt = 0f; Next(_other); }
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
