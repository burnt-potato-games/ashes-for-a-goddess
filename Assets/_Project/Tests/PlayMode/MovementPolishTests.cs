// AI-assisted: Codex, 18.12.2026, check Sahra's actual rig and lighting on an isolated stage. Reviewer: pending.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Ashes.Core;
using Ashes.Audio;
using Ashes.Gameplay;
using Ashes.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    [DefaultExecutionOrder(-1000)]
    public class HeldTestKeys : MonoBehaviour
    {
        public Keyboard Device;
        public KeyboardState State;
        public void Update()
        {
            InputSystem.QueueStateEvent(Device, State);
            InputSystem.Update();
        }
    }

    public class MovementPolishTests
    {
        private GameObject _stage;
        private Camera _camera;
        private RenderTexture _target;
        private Keyboard _keys;
        private HeldTestKeys _held;
        private bool _logSteps;

        [SetUp]
        public void Setup()
        {
            _stage = new GameObject("Movement stage");
            _logSteps = Footsteps.LogSteps;
            _keys = InputSystem.AddDevice<Keyboard>();
            _held = _stage.AddComponent<HeldTestKeys>();
            _held.Device = _keys;
        }

        [TearDown]
        public void Cleanup()
        {
            _held.enabled = false;
            Footsteps.LogSteps = _logSteps;
            InputSystem.RemoveDevice(_keys);
            Object.Destroy(_stage);
            if (_target != null) { _target.Release(); Object.Destroy(_target); }
        }

        private GameObject Spawn(string path)
        {
            return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab"), _stage.transform);
        }

        private void Shot(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("ASHES_SHOT_DIR");
            if (string.IsNullOrEmpty(folder)) return;
            Directory.CreateDirectory(folder);
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = _target;
            var texture = new Texture2D(640, 720, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 640, 720), 0, 0);
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(folder, "Sahra_" + name + ".png"), texture.EncodeToPNG());
            Object.Destroy(texture);
        }

        private void Press(params Key[] keys)
        {
            _held.State = new KeyboardState(keys);
            _held.Update();
        }

        // AI-assisted: Codex, 19.12.2026, verify the complete body and rear/low camera views for every outfit. Reviewer: pending.
        private static readonly int[] Outfits = { 0, 1, 2 };
        [UnityTest]
        public IEnumerator CrouchJumpAndSit([ValueSource(nameof(Outfits))] int outfit)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_stage.transform);
            floor.transform.localScale = new Vector3(10f, 0.2f, 10f);
            floor.transform.position = Vector3.down * 0.1f;
            _camera = new GameObject("Pose camera").AddComponent<Camera>();
            _camera.transform.SetParent(_stage.transform);
            _camera.transform.position = new Vector3(3.3f, 1.4f, 2.8f);
            _camera.transform.LookAt(Vector3.up * 1.2f);
            _camera.fieldOfView = 35f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.gray;
            _target = new RenderTexture(640, 720, 24);
            _camera.targetTexture = _target;
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(_stage.transform);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(30f, 205f, 0f);
            var actor = Spawn("Player/P_Sahra_VRoid");
            // AI-assisted: Codex, 21.12.2026, check movement sound triggers on Sahra's rig. Reviewer pending.
            if (!actor.TryGetComponent<Footsteps>(out var feet)) feet = actor.AddComponent<Footsteps>();
            feet.SetUp(Footsteps.Walker.Sahra);
            Footsteps.LogSteps = true;
            actor.GetComponent<SahraOutfits>().Show(outfit);
            foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (skin.sharedMesh != null) StringAssert.DoesNotEndWith("_LegsHidden", skin.sharedMesh.name);
            void Views(string action)
            {
                var t = _camera.transform;
                Vector3 pos = t.position;
                Quaternion rotation = t.rotation;
                string prefix = outfit + "_" + action;
                Shot(prefix);
                t.position = new Vector3(0.8f, 0.65f, -3.9f);
                t.LookAt(Vector3.up * 1.05f);
                Shot(prefix + "Rear");
                t.position = new Vector3(0f, 0.15f, 4f);
                t.LookAt(Vector3.up * 1.2f);
                Shot(prefix + "Low");
                t.SetPositionAndRotation(pos, rotation);
            }
            actor.transform.SetPositionAndRotation(Vector3.up * 0.03f, Quaternion.identity);
            actor.GetComponent<CameraRig>().enabled = false;
            var move = actor.GetComponent<PlayerMovement>();
            var body = actor.GetComponentInChildren<Animator>();
            body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var hips = body.GetBoneTransform(HumanBodyBones.Hips);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(move.IsGrounded);
            float standing = hips.position.y;
            Views("Stand");
            LogAssert.Expect(LogType.Log, "[Ashes Audio] Crouch");
            Press(Key.LeftCtrl);
            Assert.IsTrue(actor.GetComponent<PlayerInputRouter>().CrouchHeld, "Check exploration input");
            yield return new WaitForSeconds(0.45f);
            Views("Crouch");
            Assert.IsTrue(move.IsCrouching, $"Grounded {move.IsGrounded}, Ctrl {_keys.leftCtrlKey.isPressed}, current {Keyboard.current == _keys}");
            Assert.Less(hips.position.y, standing - 0.12f);
            LogAssert.Expect(LogType.Log, "[Ashes Audio] Stand");
            Press();
            yield return new WaitForSeconds(0.35f);
            LogAssert.Expect(LogType.Log, "[Ashes Audio] Jump");
            Press(Key.Space);
            yield return new WaitForSeconds(0.32f);
            Views("Jump");
            Assert.IsTrue(move.IsJumping);
            Assert.Greater(hips.position.y, standing + 0.3f);
            LogAssert.Expect(LogType.Log, "[Ashes Audio] Land");
            Press();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(move.IsGrounded);
            var couch = Spawn("Decor/P_Decor_Seat_Palace");
            couch.transform.SetPositionAndRotation(Vector3.back * 0.9f, Quaternion.identity);
            typeof(BenchSeat).GetMethod("SahraSits", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                .Invoke(null, new object[] { couch.transform });
            yield return new WaitForSeconds(1.2f);
            Views("Sit");
            Assert.That(hips.position.y, Is.InRange(0.45f, 0.7f));
            actor.GetComponent<BenchSeat>().StandUp();
            couch.SetActive(false);
            Press(Key.W);
            yield return new WaitForSeconds(0.3f);
            Views("Walk");
            Press(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(0.22f);
            Views("Run");
            Press();
        }

        [Test]
        public void DistantFixturesFadeAndReturnWithoutChangingNightIntensity()
        {
            var fixture = Spawn("Decor/P_Decor_Brazier_Standing");
            var light = fixture.transform.Find("Light").GetComponent<Light>();
            float authored = light.intensity;
            LanternLights.Set(_stage, 1f);
            Assert.AreEqual(1, System.Array.FindAll(fixture.GetComponentsInChildren<Light>(), l => l.enabled).Length);
            LanternLights.Follow(_stage, light.transform.position + Vector3.forward * 34f);
            Assert.AreEqual(authored * 0.5f, light.intensity, 0.001f);
            LanternLights.Follow(_stage, light.transform.position + Vector3.forward * 50f);
            Assert.IsFalse(light.enabled);
            LanternLights.Follow(_stage, light.transform.position);
            Assert.IsTrue(light.enabled);
            Assert.AreEqual(authored, light.intensity, 0.001f);
        }
    }
}
#endif
