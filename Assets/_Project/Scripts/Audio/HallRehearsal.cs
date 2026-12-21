// AI-assisted: Codex, 21.12.2026, music from the Hall of Dancers and its approach. Reviewer pending.
using Ashes.Core;
using Ashes.Gameplay;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Audio
{
    public static class RehearsalRules
    {
        public const string Track = MusicRules.Folder + "S_Music_HallRehearsal";
        public const float Beat = 60f / 96f;

        public static bool Allowed(MusicState state, DayPhase phase) =>
            phase == DayPhase.Day && state.Chapter >= 1 && state.Chapter <= 6 &&
            !state.Night && !state.Video && !state.Title && !state.Dancing && !state.Stealth &&
            !state.JournalOpen && state.TalkingTo != "Vashir" &&
            (state.Place == MusicPlace.Palace || state.Place == MusicPlace.Outside);

        // The dancers practise within 14 m of the marker. Beyond it, the music carries
        // along the entrance route but falls off quickly to either side and on other floors.
        public static float Presence(Vector3 offset, float offRoute)
        {
            float distance = offset.magnitude;
            float room = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12f, 36f, distance));
            room *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, 6f, Mathf.Abs(offset.y)));
            float corridor = Mathf.Lerp(.41f, .15f, Mathf.InverseLerp(25f, 105f, distance)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 12f, offRoute)));
            return Mathf.Max(room, corridor);
        }
    }

    internal sealed class HallRehearsal
    {
        private readonly AudioSource _source;
        private readonly AudioLowPassFilter _filter;
        private Transform _hall;
        private bool _located;
        private Vector3[] _route;
        private float _mix;
        public float BackgroundGain => 1f - Mathf.SmoothStep(0f, 1f, _mix);

        public HallRehearsal(AudioSource source)
        {
            _source = source;
            _source.dopplerLevel = 0f;
            _source.volume = 0f;
            // Panning comes from Unity's listener. Distance is measured from Sahra, independent of camera zoom.
            _source.rolloffMode = AudioRolloffMode.Custom;
            _source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Linear(0f, 1f, 1f, 1f));
            _filter = source.gameObject.AddComponent<AudioLowPassFilter>();
        }

        public void Reset()
        {
            Stop();
            _hall = null;
            _located = false;
            _route = null;
        }

        public void Stop()
        {
            _source.Stop();
            _source.volume = _mix = 0f;
        }

        private void Locate()
        {
            var room = GameObject.Find("Room_HallOfDancers");
            if (room == null) return;
            _located = true;
            _hall = room.transform;
            _source.transform.position = _hall.position + Vector3.up * 1.3f;
            // Follow the same walkable destination as Zafir. The room centre can be off the mesh.
            var practice = GameObject.Find("Zafir_Practice");
            var path = new NavMeshPath();
            if (NavMesh.SamplePosition(Arrival.Gate, out var start, 4f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(practice != null ? practice.transform.position : _hall.position, out var end, 5f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete)
                _route = path.corners;
        }

        private float RouteDistance(Vector3 at)
        {
            float best = (at - Arrival.Gate).sqrMagnitude;
            for (int i = 1; _route != null && i < _route.Length; i++)
            {
                Vector3 delta = at - _route[i-1], segment = _route[i] - _route[i-1];
                float t = Mathf.Clamp01(Vector3.Dot(delta, segment) / Mathf.Max(.001f, segment.sqrMagnitude));
                best = Mathf.Min(best, (delta - segment * t).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        public void Mix(Transform player, bool allowed, float gain, float dt)
        {
            if (!allowed || player == null)
            {
                if (_mix > 0f) Stop();
                return;
            }
            if (!_located) Locate();
            if (_hall == null) return;
            float target = RehearsalRules.Presence(player.position - _hall.position, RouteDistance(player.position));
            if (target == 0f && _mix == 0f) return;
            if (_source.clip == null) _source.clip = Resources.Load<AudioClip>(RehearsalRules.Track);
            if (_source.clip == null) return;
            _mix = Mathf.MoveTowards(_mix, target, dt * .85f);
            if (_mix == 0f) { Stop(); return; }
            _filter.cutoffFrequency = Mathf.Lerp(850f, 21000f, _mix * _mix * _mix);
            _source.spatialBlend = Mathf.Lerp(1f, .28f, _mix);
            _source.volume = gain * _mix;
            if (!_source.isPlaying) _source.Play();
        }

        public int Figure(Vector3 dancer)
        {
            if (_hall == null || !_source.isPlaying || Vector3.Distance(dancer, _hall.position) > 14f) return -1;
            return Mathf.FloorToInt(_source.timeSamples / (_source.clip.frequency * 2f * RehearsalRules.Beat));
        }
    }
}
