// AI-assisted: Claude Code, 11.12.2026, footsteps for Sahra, the guards and the people of the palace from Tuana's foley (stone, sand, wood, stairs, anklets, armour) (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, only three floors for everybody (Terrain sand, carpet, else stone), running steps alternate and keep their beat. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's carpet steps at their own volume. Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, steps now land on the real foot contacts of the humanoid animation (not a distance timer), floor under the foot: Terrain sand or pavement, carpets and rugs, stone (Merve: "it is not in time"). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Audio
{
    /// <summary>
    /// Added in code by GameAudio. Plays one of Tuana's single-step clips each time a foot touches the ground:
    /// with a humanoid Animator it watches the LeftFoot / RightFoot bones after the animation (and Sahra's foot IK)
    /// and fires when a lifted foot comes down; without one (a placeholder capsule) it falls back to one step per stride.
    /// The floor is read under that foot: the Terrain is sand (its pavement layer is stone), carpets and rugs are
    /// carpet, everything else by name (AudioRules.SurfaceOf). Sahra's steps are 2D; the others are 3D and only
    /// within earshot. LateUpdate is used on purpose: a foot contact has to be caught on the frame it happens.
    /// </summary>
    // AI-assisted: Codex, 20.12.2026, shore ambience and drying steps. Reviewer pending.
    [DefaultExecutionOrder(610)] // after WaterDripSystem (600)
    public class Footsteps : MonoBehaviour
    {
        public enum Walker { Sahra, Guard, Woman, Man }

        /// <summary>Ashes > Audio > Log Sahra's Steps: prints every step of Sahra with its floor and what was hit.</summary>
        public static bool LogSteps;

        private const float Earshot = 18f;
        private const float Lift = 0.07f;          // a foot this far above its lowest point is "in the air"
        private const float Plant = 0.03f;         // and is "down" again this close to it
        private const float FootCooldown = 0.22f;  // one foot cannot step twice faster than this
        private const float AnyCooldown = 0.12f;   // nor the two feet together
        private const float RunCooldown = 0.2f;    // a run lands every 0.28 s: anything sooner is a double hit
        private const float WalkStride = 0.75f, RunStride = 1.25f; // fallback without a humanoid

        private class Foot
        {
            public Transform Bone;
            public float Lowest = float.MaxValue;
            public bool Lifted;
            public float LastStep = -10f;
        }

        private Walker _walker;
        private PlayerMovement _player;
        private Animator _animator;
        private readonly Foot _left = new Foot(), _right = new Foot();
        private bool _near;
        private Vector3 _lastPos;
        private float _speed, _travelled, _lastAnyStep = -10f;
        private int _steps, _nextExtra;
        private bool _other; // the other foot
        // AI-assisted: Codex, 21.12.2026, outdoor gusts and sand impressions on foot contact. Reviewer pending.
        private AudioSource _wind, _ripples;
        private SandTrail _trail;
        private float _gustIn;
        private int _waterFrame = -1;
        private float _lastWater = float.NegativeInfinity;
        private bool Wading => _waterFrame == Time.frameCount;

        public void ReportWaterContact()
        {
            _waterFrame = Time.frameCount;
            _lastWater = Time.time;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _jumping = _crouched = _hadGround = false;
            _airTime = _resumeSteps = 0f;
            _lastWater = float.NegativeInfinity;
            _waterFrame = -1;
            if (_wind != null) _wind.Stop();
            if (_ripples != null) _ripples.Stop();
        }

        private void FadeLoop(ref AudioSource source, string id, bool audible, float gain, float change)
        {
            if (source == null)
            {
                if (!audible) return;
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.volume = 0f;
                source.clip = SoundBank.Pick(id);
                AudioMixing.Route(source, MixGroup.Ambience);
            }
            if (source.clip == null || (!audible && source.volume == 0f)) return;
            float target = audible ? GameAudio.AmbienceVolume * gain : 0f;
            source.volume = Mathf.MoveTowards(source.volume, target, change);
            if (source.volume == 0f) source.Stop();
            else if (!source.isPlaying && !AudioListener.pause) source.Play();
        }

        public void SetUp(Walker walker)
        {
            _walker = walker;
            _player = walker == Walker.Sahra ? GetComponent<PlayerMovement>() : null;
            _nextExtra = Random.Range(4, 8);
        }

        private void OnEnable()
        {
            _gustIn = 9f;
            _lastPos = transform.position;
            StartCoroutine(Watch());
        }

        // Twice a second: who is near enough to be heard, and which animator and feet to watch (outfits swap the model).
        private IEnumerator Watch()
        {
            var wait = new WaitForSeconds(0.5f);
            while (true)
            {
                _near = _walker == Walker.Sahra || (Ear() != null && Vector3.Distance(Ear().position, transform.position) < Earshot);
                if (_animator == null || !_animator.isActiveAndEnabled) FindFeet();
                yield return wait;
            }
        }

        private void FindFeet()
        {
            _animator = null;
            _left.Bone = _right.Bone = null;
            foreach (Animator a in GetComponentsInChildren<Animator>())
            {
                if (!a.isActiveAndEnabled || !a.isHuman) continue;
                Transform l = a.GetBoneTransform(HumanBodyBones.LeftFoot), r = a.GetBoneTransform(HumanBodyBones.RightFoot);
                if (l == null || r == null) continue;
                _animator = a;
                _left.Bone = l;
                _right.Bone = r;
                _left.Lowest = _right.Lowest = float.MaxValue;
                return;
            }
        }

        // AI-assisted: Codex, 21.12.2026, movement foley from actual changes of pose and ground contact. Reviewer pending.
        private bool _jumping, _crouched, _hadGround;
        private float _airTime, _resumeSteps;

        private bool MovementSounds(Vector3 at, float dt, bool teleported)
        {
            bool jump = _player.IsJumping, down = _player.IsCrouching;
            bool grounded = _player.IsGrounded;
            if (teleported || _player.IsHidden)
            {
                _hadGround = false;
                _airTime = 0f;
            }
            else
            {
                if (down != _crouched && grounded)
                {
                    Sfx.Play(SoundIds.ClothSilk, down ? .31f : .19f);
                    if (LogSteps) Debug.Log(down ? "[Ashes Audio] Crouch" : "[Ashes Audio] Stand");
                }
                bool launch = jump && !_jumping;
                bool land = grounded && (_jumping || (_hadGround && _airTime >= .32f));
                if (launch || land)
                {
                    Surface floor = SurfaceUnder(at, out _, out _);
                    string step = Wading ? SoundIds.ShoreWaterStep : AudioRules.SahraStep(floor, true);
                    float volume = AudioRules.StepVolume(step) * (land ? 1.25f : .72f);
                    if (floor == Surface.Carpet && !Wading) Sfx.Muffled(step, null, volume);
                    else Sfx.Play(step, volume);
                    if (land)
                    {
                        Sfx.Muffled(step, null, volume * .68f);
                        Sfx.Play(SoundIds.AnkletJingle, .24f);
                    }
                    else Sfx.Play(SoundIds.ClothSilk, .24f);
                    if (LogSteps) Debug.Log(land ? "[Ashes Audio] Land" : "[Ashes Audio] Jump");
                    _resumeSteps = Time.time + .18f;
                    _landing = null;
                }
                _hadGround |= grounded;
                _airTime = grounded ? 0f : _airTime + dt;
            }
            _jumping = jump;
            _crouched = down;
            return jump || Time.time < _resumeSteps;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 now = transform.position;
            Vector3 moved = now - _lastPos;
            bool teleported = moved.sqrMagnitude > 9f;
            _lastPos = now;
            moved.y = 0f;
            if (dt <= 0f) return;
            if (_walker == Walker.Sahra)
            {
                MusicPlace place = MusicRules.PlaceOf(now);
                // AI-assisted: Codex, 21.12.2026, raise outdoor wind by 8 dB, retain the mixer slider. Reviewer pending.
                bool outdoors = place == MusicPlace.Outside || place == MusicPlace.WaterTemple;
                FadeLoop(ref _wind, SoundIds.ShoreWind, outdoors, 2.5f, dt * .75f);
                if (outdoors && _wind.isPlaying && !AudioListener.pause && (_gustIn -= dt) <= 0f)
                {
                    // Sharing the wind source also fades a gust already playing when entering the palace.
                    var gust = SoundBank.Pick(SoundIds.SandGust);
                    if (gust != null) _wind.PlayOneShot(gust, Random.Range(.29f, .41f));
                    _gustIn = Random.Range(19f, 36f);
                }
                FadeLoop(ref _ripples, SoundIds.ShoreRipples, Wading, 1.6f, dt * 1.6f);
                if (_player != null && MovementSounds(now, dt, teleported)) { _travelled = 0f; return; }
            }
            if (moved.magnitude > 3f) { _travelled = 0f; return; } // a teleport, not a walk
            _speed = Mathf.Lerp(_speed, moved.magnitude / dt, 0.3f);
            if (!_near || !Moving()) { _travelled = 0f; Rest(_left); Rest(_right); return; }

            if (_left.Bone != null && _right.Bone != null && Time.time - _lastSwitch < 1.2f + (_lower == 0 ? 1f : 0f))
            {
                Feet(dt);
                return;
            }
            if (_left.Bone != null && _right.Bone != null) Feet(dt); // keeps looking for the feet (a culled animator stands still)
            _travelled += moved.magnitude;
            if (_travelled < (Running() ? RunStride : WalkStride)) return;
            _travelled = 0f;
            Step(now);
        }

        // Merve 11.12: "not working half of the time". The first version waited for each foot to come back near its own
        // learned lowest point, which missed steps when the body bobbed, on slopes and stairs, and in slow walks.
        // Now: in every gait the feet take turns being the lower one. When the swinging foot passes below the planted
        // one it is about to land; the step fires the moment it stops going down (the heel strike), or 0.12 s later at
        // the latest. This needs no thresholds per animation, and works the same for Sahra, guards and NPCs.
        private const float SwitchMargin = 0.015f;
        private int _lower;            // -1 left foot lower, 1 right foot lower, 0 not known yet
        private Foot _landing;
        private float _landingSince, _lastSwitch = -10f;
        private int _contacts, _played;

        private void Feet(float dt)
        {
            float diff = _left.Bone.position.y - _right.Bone.position.y;
            int lower = diff < -SwitchMargin ? -1 : diff > SwitchMargin ? 1 : _lower;
            if (lower != _lower)
            {
                if (_lower != 0)
                {
                    _landing = lower < 0 ? _left : _right;
                    _landingSince = Time.time;
                }
                _lower = lower;
                _lastSwitch = Time.time;
            }
            if (_landing != null)
            {
                float vy = (_landing.Bone.position.y - _landing.Lowest) / dt;
                if (vy > -0.15f || Time.time - _landingSince > 0.12f)
                {
                    Foot foot = _landing;
                    _landing = null;
                    _contacts++;
                    if (Time.time - foot.LastStep >= FootCooldown && Time.time - _lastAnyStep >= (Running() ? RunCooldown : AnyCooldown))
                    {
                        foot.LastStep = _lastAnyStep = Time.time;
                        _played++;
                        Step(foot.Bone.position, foot == _left);
                    }
                }
            }
            _left.Lowest = _left.Bone.position.y;   // last frame's height (for the downward speed)
            _right.Lowest = _right.Bone.position.y;
        }

        private void Rest(Foot foot)
        {
            foot.Lifted = false;
            if (foot.Bone != null) foot.Lowest = foot.Bone.position.y;
            _landing = null;
        }

        private float _groundedAt = -10f;

        private bool Moving()
        {
            if (_player != null)
            {
                // Grounded flickers for a frame on slopes and stairs: count it as grounded for a short moment after.
                if (_player.IsGrounded) _groundedAt = Time.time;
                return Time.time - _groundedAt < 0.25f && !_player.IsHidden && _player.CurrentSpeed > 0.1f;
            }
            return _speed > 0.25f;
        }

        private bool Running() => _player != null ? _player.IsRunning : _speed > 3.2f;

        private static AudioListener _ear;
        private static float _earCheckedAt = -10f;

        private static Transform Ear()
        {
            if ((_ear == null || !_ear.isActiveAndEnabled) && Time.unscaledTime - _earCheckedAt > 1f)
            {
                _earCheckedAt = Time.unscaledTime;
                _ear = FindFirstObjectByType<AudioListener>();
            }
            return _ear != null ? _ear.transform : null;
        }

        private void Step(Vector3 foot, bool? left = null)
        {
            Surface surface = SurfaceUnder(foot, out string what, out RaycastHit ground);
            bool running = Running();
            _steps++;
            bool extra = _steps >= _nextExtra;
            if (extra)
            {
                _steps = 0;
                _nextExtra = Random.Range(4, 8);
            }
            string id;
            float volume;
            switch (_walker)
            {
                case Walker.Sahra:
                    id = AudioRules.SahraStep(surface, running);
                    volume = AudioRules.StepVolume(id);
                    if (_crouched) volume *= .48f;
                    // Two feet are never equally loud; without it a run sounds like a machine.
                    _other = !_other;
                    volume *= (_other ? 0.86f : 1f) * Random.Range(0.94f, 1f);
                    if (running && _other) Sfx.Play(SoundIds.ClothSilk, 0.1f);
                    if (Wading)
                    {
                        id = SoundIds.ShoreWaterStep;
                        Sfx.Play(id, volume * 1.55f);
                    }
                    else if (surface == Surface.Sand)
                    {
                        float wet = AudioRules.WetSandWeight(Time.time - _lastWater);
                        if (_trail == null) _trail = gameObject.AddComponent<SandTrail>();
                        _trail.Stamp(ground.point, ground.normal, transform.forward, left ?? _other, !left.HasValue, wet);
                        if (wet > 0f)
                        {
                            // Keep the soft grit audible over a low, slightly pitched-down impact.
                            Sfx.Play(SoundIds.ShoreSandStep, wet * volume * 1.5f);
                            Sfx.Muffled(id, null, wet * volume * 1.55f);
                        }
                        Sfx.Play(id, volume * (1f - .69f * wet));
                    }
                    else if (surface == Surface.Carpet) CarpetStep(running ? CarpetSahraRun : CarpetSahraWalk, id, null, volume, 1f);
                    else Sfx.Play(id, volume);
                    if (extra && !_crouched) Sfx.Play(SoundIds.AnkletJingle, 0.5f);
                    if (LogSteps) Debug.Log("[Ashes Audio] Step: " + surface + (running ? " run" : " walk") + " on '" + what + "' -> " + id + "  (foot contacts " + _contacts + ", steps played " + _played + ")");
                    break;
                case Walker.Guard:
                    id = AudioRules.GuardStep(surface);
                    if (surface == Surface.Carpet) CarpetStep(CarpetSahraWalk, id, foot, AudioRules.StepVolume(id), 0.9f);
                    else Sfx.At(id, foot, AudioRules.StepVolume(id) * 0.9f);
                    if (extra) Sfx.At(SoundIds.GuardArmor, foot + Vector3.up, 0.6f);
                    break;
                default:
                    id = AudioRules.PersonStep(surface, _walker == Walker.Woman);
                    if (surface == Surface.Carpet) CarpetStep(CarpetSahraWalk, id, foot, AudioRules.StepVolume(id), 0.75f);
                    else if (AudioRules.PebbleSteps(name, surface))
                    {
                        Sfx.At(id, foot, AudioRules.StepVolume(id) * .42f);
                        Sfx.At(SoundIds.ShorePebbleStep, foot, .95f);
                    }
                    else Sfx.At(id, foot, AudioRules.StepVolume(id) * 0.75f);
                    break;
            }
        }

        // ------------------------------------------------------------------ carpet

        // Real carpet steps, if Merve adds them later (Assets/_Project/Audio/Resources/Sound/Steps/..._01.wav): used as they are.
        public const string CarpetSahraWalk = "S_Step_Sahra_Carpet_Walk";
        public const string CarpetSahraRun = "S_Step_Sahra_Carpet_Run";

        // Until then (Merve 11.12: "muffle step sounds so it's like carpet"): Tuana's soft sand step through a low-pass
        // filter (700 Hz), about 6 dB quieter, pitched a little down.
        private static void CarpetStep(string realId, string fallbackId, Vector3? at, float volume, float share)
        {
            if (!SoundBank.IsRemade(realId)) { Sfx.Muffled(fallbackId, at, volume * share * 0.5f); return; }
            if (at == null) Sfx.Play(realId, volume * share);
            else Sfx.At(realId, at.Value, volume * share);
        }

        // ------------------------------------------------------------------ the floor under a foot

        private Surface SurfaceUnder(Vector3 foot, out string what, out RaycastHit hit)
        {
            what = "";
            hit = default;
            if (OnCarpet(foot, out what)) return Surface.Carpet;
            if (!Physics.Raycast(foot + Vector3.up * 0.4f, Vector3.down, out hit, 1.6f, ~0, QueryTriggerInteraction.Ignore))
                return Surface.Stone;
            if (hit.collider.transform.IsChildOf(transform))
            {
                // Hit the walker's own collider: look a little lower.
                if (!Physics.Raycast(hit.point + Vector3.down * 0.01f, Vector3.down, out hit, 1.6f, ~0, QueryTriggerInteraction.Ignore)) return Surface.Stone;
            }
            if (hit.collider is TerrainCollider terrainCollider)
            {
                string layer = TerrainLayerAt(terrainCollider.GetComponent<Terrain>(), hit.point);
                what = "Terrain (" + layer + ")";
                return AudioRules.TerrainSurface(layer);
            }
            Renderer r = hit.collider.GetComponent<Renderer>();
            string material = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "";
            what = hit.collider.name + (material.Length > 0 ? " / " + material : "");
            return AudioRules.SurfaceOf(hit.collider.name, material);
        }

        // The Terrain's strongest paint layer at that point (Sand_01A, Pavement_01A, ...).
        private static string TerrainLayerAt(Terrain terrain, Vector3 world)
        {
            if (terrain == null || terrain.terrainData == null) return "";
            TerrainData data = terrain.terrainData;
            TerrainLayer[] layers = data.terrainLayers;
            if (layers == null || layers.Length == 0) return "";
            Vector3 local = world - terrain.transform.position;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
            int best = 0;
            for (int i = 1; i < weights.GetLength(2); i++) if (weights[0, 0, i] > weights[0, 0, best]) best = i;
            return best < layers.Length && layers[best] != null ? layers[best].name : "";
        }

        // Carpets and rugs have no collider (the foot ray goes through them), so they are found by their mesh bounds.
        private struct Carpet
        {
            public Transform Transform;
            public Bounds Local, World;
            public string Name;
        }

        private static readonly List<Carpet> Carpets = new List<Carpet>();

        /// <summary>Called by GameAudio when a scene is dressed: remembers every carpet and rug lying on a floor.</summary>
        public static void FindCarpets()
        {
            Carpets.Clear();
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                string material = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                if (!AudioRules.IsCarpet(r.name, material)) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                Bounds world = r.bounds;
                world.Expand(new Vector3(0.1f, 0.5f, 0.1f));
                Carpets.Add(new Carpet { Transform = r.transform, Local = f.sharedMesh.bounds, World = world, Name = r.name });
            }
        }

        private static bool OnCarpet(Vector3 foot, out string what)
        {
            what = "";
            foreach (Carpet c in Carpets)
            {
                if (c.Transform == null || !c.World.Contains(foot)) continue;
                Vector3 local = c.Transform.InverseTransformPoint(foot);
                Bounds b = c.Local;
                if (local.x < b.min.x || local.x > b.max.x || local.z < b.min.z || local.z > b.max.z) continue;
                what = c.Name;
                return true;
            }
            return false;
        }
    }
}
