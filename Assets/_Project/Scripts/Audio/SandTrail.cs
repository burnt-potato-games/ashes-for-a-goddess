// AI-assisted: Codex, 21.12.2026, pooled sand prints aligned with Sahra's foot contacts. Reviewer pending.
using System.Collections;
using UnityEngine;

namespace Ashes.Audio
{
    public sealed class SandTrail : MonoBehaviour
    {
        private const int Capacity = 40;
        private readonly SpriteRenderer[] _marks = new SpriteRenderer[Capacity];
        private readonly float[] _times = new float[Capacity], _strength = new float[Capacity];
        private int _next;
        private Sprite _sole;
        private Texture2D _mask;
        private Transform _root;
        private Coroutine _fade;

        public static float Opacity(float age) => 1f - Mathf.SmoothStep(0f, 1f, (age - 2f) / 7f);

        public void Stamp(Vector3 point, Vector3 normal, Vector3 forward, bool left, bool centred, float wet)
        {
            if (normal.y < .65f) return;
            if (_root == null)
            {
                _root = new GameObject("Sahra sand prints").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
                BuildSole();
            }
            int index = _next;
            _next = (_next + 1) % Capacity;
            var mark = _marks[index];
            if (mark == null)
            {
                mark = _marks[index] = new GameObject("Sand impression").AddComponent<SpriteRenderer>();
                mark.transform.SetParent(_root, false);
                mark.sprite = _sole;
            }
            Vector3 along = Vector3.ProjectOnPlane(forward, normal).normalized;
            if (centred) point += Vector3.Cross(normal, along) * (left ? -.09f : .09f);
            mark.transform.SetPositionAndRotation(point + normal * .009f + along * .045f,
                Quaternion.LookRotation(-normal, along));
            mark.flipX = left;
            _times[index] = Time.time;
            _strength[index] = Mathf.Lerp(.48f, .72f, wet);
            mark.color = new Color(1, 1, 1, _strength[index]);
            mark.enabled = true;
            if (_fade == null) _fade = StartCoroutine(Fade());
        }

        private IEnumerator Fade()
        {
            var tick = new WaitForSeconds(.08f);
            bool active;
            do
            {
                yield return tick;
                active = false;
                for (int i = 0; i < Capacity; i++)
                {
                    var mark = _marks[i];
                    if (mark == null || !mark.enabled) continue;
                    float alpha = Opacity(Time.time - _times[i]) * _strength[i];
                    mark.enabled = alpha > 0;
                    mark.color = new Color(1, 1, 1, alpha);
                    active |= mark.enabled;
                }
            } while (active);
            _fade = null;
        }

        // Soft heel, narrow arch and wider forefoot, with a slight raised edge in the sand.
        private void BuildSole()
        {
            const int w = 64, h = 128;
            _mask = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x - 31.5f) / 32f, v = (y - 63.5f) / 64f;
                float heel = new Vector2(u / .57f, (v + .52f) / .35f).magnitude;
                float arch = new Vector2((u - .17f) / .4f, (v + .08f) / .52f).magnitude;
                float ball = new Vector2((u + .055f) / .76f, (v - .41f + .09f * u) / .46f).magnitude;
                float d = Mathf.Min(heel, Mathf.Min(arch, ball)) + .07f * (Mathf.PerlinNoise(x * .3f, y * .3f) - .5f);
                float rim = Mathf.SmoothStep(0, 1, (d - .88f) / .17f);
                Color c = Color.Lerp(new Color(.22f, .105f, .055f), new Color(.96f, .74f, .45f), rim);
                c.a = (1 - Mathf.SmoothStep(0, 1, (d - .88f) / .31f)) * (.6f + .4f * Mathf.Clamp01(d));
                pixels[y * w + x] = c;
            }
            _mask.SetPixels32(pixels);
            _mask.Apply(true, true);
            _sole = Sprite.Create(_mask, new Rect(0, 0, w, h), Vector2.one * .5f, 440f, 0, SpriteMeshType.FullRect);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _fade = null;
            foreach (var mark in _marks) if (mark != null) mark.enabled = false;
        }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
            if (_sole != null) Destroy(_sole);
            if (_mask != null) Destroy(_mask);
        }
    }
}
