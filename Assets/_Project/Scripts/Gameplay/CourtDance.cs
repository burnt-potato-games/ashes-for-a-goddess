// AI-assisted: Claude Code, 08.12.2026, the court dance (Merve 08.12: "a bit more medieval dances instead of very modern ones", "as we press buttons sahra should also dance"): slow raised arms, curtseys, leans and turns, posed in code on top of the idle so every figure can dance it and every key has its own step. Reviewed by: pending.
using UnityEngine;

namespace Ashes.Gameplay
{
    [DefaultExecutionOrder(300)] // after the Animator and the foot placement, before the hair physics
    public class CourtDance : MonoBehaviour
    {
        /// <summary>A figure in the dancer's own space (x right, y up, z forward).</summary>
        public struct Figure
        {
            public Vector3 UpperL, LowerL, UpperR, LowerR;
            public float Bow, Lean, Twist, HeadBow, HeadTurn, Drop, Sway; // degrees (Lean + = left, turns + = right); metres

            public Figure Mirror()
            {
                Figure m = this;
                m.UpperL = Flip(UpperR); m.UpperR = Flip(UpperL); m.LowerL = Flip(LowerR); m.LowerR = Flip(LowerL);
                m.Lean = -Lean; m.Twist = -Twist; m.HeadTurn = -HeadTurn; m.Sway = -Sway;
                return m;
            }

            private static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, v.z);

            public static Figure Blend(Figure a, Figure b, float t) => new Figure
            {
                UpperL = Vector3.Slerp(a.UpperL, b.UpperL, t), LowerL = Vector3.Slerp(a.LowerL, b.LowerL, t), UpperR = Vector3.Slerp(a.UpperR, b.UpperR, t), LowerR = Vector3.Slerp(a.LowerR, b.LowerR, t),
                Bow = Mathf.Lerp(a.Bow, b.Bow, t), Lean = Mathf.Lerp(a.Lean, b.Lean, t), Twist = Mathf.Lerp(a.Twist, b.Twist, t), HeadBow = Mathf.Lerp(a.HeadBow, b.HeadBow, t),
                HeadTurn = Mathf.Lerp(a.HeadTurn, b.HeadTurn, t), Drop = Mathf.Lerp(a.Drop, b.Drop, t), Sway = Mathf.Lerp(a.Sway, b.Sway, t),
            };
        }

        private static Figure Both(Vector3 upperLeft, Vector3 lowerLeft) => new Figure
        {
            UpperL = upperLeft.normalized, LowerL = lowerLeft.normalized,
            UpperR = new Vector3(-upperLeft.x, upperLeft.y, upperLeft.z).normalized, LowerR = new Vector3(-lowerLeft.x, lowerLeft.y, lowerLeft.z).normalized,
        };

        private static readonly Figure Rest = Both(new Vector3(-0.35f, -0.85f, 0.3f), new Vector3(0.25f, -0.55f, 0.75f));
        private static readonly Figure Left = new Figure
        {
            UpperL = new Vector3(-0.95f, 0.15f, 0.1f).normalized, LowerL = new Vector3(-0.8f, 0.55f, 0.15f).normalized,
            UpperR = new Vector3(0.2f, -0.3f, 0.9f).normalized, LowerR = new Vector3(-0.85f, 0.25f, 0.45f).normalized,
            Lean = 9f, Twist = -16f, HeadTurn = -24f, Sway = -0.1f,
        };
        private static readonly Figure Raised = With(Both(new Vector3(-0.6f, 0.75f, 0.2f), new Vector3(0.5f, 0.85f, 0.1f)), bow: -7f, headBow: -12f);
        private static readonly Figure Curtsey = With(Both(new Vector3(-0.75f, -0.5f, 0.1f), new Vector3(-0.85f, -0.1f, 0.4f)), bow: 18f, headBow: 12f, drop: 0.16f);
        private static readonly Figure Offer = With(Both(new Vector3(-0.35f, -0.15f, 0.9f), new Vector3(-0.15f, 0.3f, 0.9f)), bow: 5f, drop: 0.04f);
        private static readonly Figure Veil = With(Both(new Vector3(-0.5f, 0.05f, 0.85f), new Vector3(0.65f, 0.6f, 0.4f)), headBow: 8f);
        private static readonly Figure HandOnHip = new Figure
        {
            UpperL = new Vector3(-0.65f, -0.7f, -0.25f).normalized, LowerL = new Vector3(0.6f, -0.55f, 0.4f).normalized,
            UpperR = new Vector3(0.55f, 0.8f, 0.1f).normalized, LowerR = new Vector3(-0.35f, 0.9f, 0.2f).normalized,
            Lean = 6f, HeadTurn = 16f, Sway = 0.06f,
        };

        private static Figure With(Figure f, float bow = 0f, float headBow = 0f, float drop = 0f)
        {
            f.Bow = bow; f.HeadBow = headBow; f.Drop = drop;
            return f;
        }

        /// <summary>The step for a key: 1 ←, 2 ↑, 3 ↓, 4 →; the second time in a row it is another figure.</summary>
        public static Figure For(int lane, bool again)
        {
            switch (lane)
            {
                case 1: return again ? HandOnHip.Mirror() : Left;
                case 2: return again ? Veil : Raised;
                case 3: return again ? Offer : Curtsey;
                case 4: return again ? HandOnHip : Left.Mirror();
                default: return Rest;
            }
        }

        private Animator _animator;
        private Transform _hips, _spine, _chest, _head;
        private readonly Transform[] _arm = new Transform[6], _leg = new Transform[6]; // upper, lower, end; left then right
        private Figure _now = Rest, _to = Rest;
        private float _weight, _until, _nextStep, _turn, _turnLeft, _stepAt = -10f;
        private int _last, _steps;
        private bool _on, _free;
        // AI-assisted: Codex, 21.12.2026, coordinate free practice with the hall's two-beat figures. Reviewer pending.
        private int _rehearsalFigure = -1;

        public bool Dancing => _on;

        public static CourtDance On(GameObject dancer)
        {
            CourtDance dance = dancer.GetComponent<CourtDance>();
            return dance != null ? dance : dancer.AddComponent<CourtDance>();
        }

        /// <summary>Dances by itself for some seconds (practice), or waits for Step (the minigame).</summary>
        public void Begin(bool free, float seconds = 36000f)
        {
            _on = true;
            _free = free;
            _rehearsalFigure = -1;
            _until = Time.time + seconds;
            _nextStep = Time.time + 0.3f;
            _to = Rest;
            _last = 0;
        }

        public void End()
        {
            _on = false;
            _turnLeft = 0f;
        }

        /// <summary>One step; every fourth is a full turn.</summary>
        public void Step(int lane)
        {
            if (!_on) return;
            bool again = lane == _last;
            _last = again ? 0 : lane;
            _to = For(lane, again);
            _stepAt = Time.time;
            _steps++;
            if (_steps % 4 == 0 && Mathf.Abs(_turnLeft) < 1f) _turnLeft = lane == 1 || lane == 3 ? -360f : 360f;
        }

        /// <summary>A missed beat: she loses the line for a moment.</summary>
        public void Stumble()
        {
            if (!_on || Time.time - _stepAt < 0.6f) return; // the step she just took goes first
            _to = Rest;
            _to.Lean = _steps % 2 == 0 ? 11f : -11f;
            _to.Bow = 12f;
            _to.Drop = 0.07f;
            _last = 0;
        }

        private void OnDisable()
        {
            _on = false;
            _weight = 0f;
        }

        private bool Bones()
        {
            if (_animator != null && _animator.isActiveAndEnabled && _hips != null) return true;
            _animator = GetComponentInChildren<Animator>();
            if (_animator == null || !_animator.isHuman) return false;
            _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            HumanBodyBones[] arms = { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };
            HumanBodyBones[] legs = { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot };
            for (int i = 0; i < 6; i++)
            {
                _arm[i] = _animator.GetBoneTransform(arms[i]);
                _leg[i] = _animator.GetBoneTransform(legs[i]);
                if (_arm[i] == null || _leg[i] == null) _hips = null;
            }
            return _hips != null && _spine != null && _head != null;
        }

        private void LateUpdate()
        {
            if (!_on && _weight <= 0f) return;
            if (_on && Time.time > _until) End();
            if (_on && _free && Time.deltaTime > 0f)
            {
                var music = Ashes.Audio.GameAudio.Find()?.Music;
                int figure = music != null ? music.RehearsalFigure(transform.position) : -1;
                if (figure >= 0 ? figure != _rehearsalFigure : Time.time > _nextStep)
                {
                    Step(Random.Range(1, 5));
                    _nextStep = Time.time + Random.Range(1.1f, 1.7f);
                }
                _rehearsalFigure = figure;
            }
            float dt = Time.deltaTime;
            _weight = Mathf.MoveTowards(_weight, _on ? 1f : 0f, dt * 2f);
            _now = Figure.Blend(_now, _to, 1f - Mathf.Exp(-5.5f * dt));
            float turn = Mathf.MoveTowards(0f, _turnLeft, 300f * dt);
            _turnLeft -= turn;
            _turn = _on ? Mathf.Repeat(_turn + turn, 360f) : Mathf.MoveTowardsAngle(_turn, 0f, 400f * dt);
            if (Bones()) Pose(Mathf.SmoothStep(0f, 1f, _weight));
        }

        private void Pose(float w)
        {
            Quaternion spin = Quaternion.AngleAxis(_turn, Vector3.up);
            Quaternion face = spin * Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Vector3 right = face * Vector3.right, forward = face * Vector3.forward;

            // The feet stay where the idle put them (turned with her); each step lifts one of them.
            Vector3 pivot = _hips.position;
            var foot = new Vector3[2];
            var footTurn = new Quaternion[2];
            float lift = Mathf.Clamp01((Time.time - _stepAt) / 0.4f);
            for (int s = 0; s < 2; s++)
            {
                Transform f = _leg[s * 3 + 2];
                Vector3 from = f.position - pivot;
                foot[s] = pivot + spin * from;
                footTurn[s] = spin * f.rotation;
                if (_steps % 2 == s || Mathf.Abs(_turnLeft) > 1f) foot[s] += Vector3.up * (Mathf.Sin(lift * Mathf.PI) * 0.08f * w);
            }

            float beat = Mathf.Sin(Time.time * 3.4f);
            _hips.rotation = spin * _hips.rotation;
            _hips.position += (Vector3.down * (_now.Drop + 0.012f * (1f + beat)) + right * (_now.Sway + 0.02f * Mathf.Sin(Time.time * 1.7f))) * w;

            Quaternion half = Quaternion.AngleAxis(_now.Twist * 0.5f * w, Vector3.up) * Quaternion.AngleAxis(_now.Bow * 0.5f * w, right) * Quaternion.AngleAxis(_now.Lean * 0.5f * w, forward);
            _spine.rotation = half * _spine.rotation;
            if (_chest != null) _chest.rotation = half * _chest.rotation;
            _head.rotation = Quaternion.AngleAxis(_now.HeadTurn * w, Vector3.up) * Quaternion.AngleAxis((_now.HeadBow - _now.Bow * 0.5f) * w, right) * _head.rotation;

            Quaternion body = Quaternion.AngleAxis(_now.Twist, Vector3.up) * Quaternion.AngleAxis(_now.Bow, right) * Quaternion.AngleAxis(_now.Lean, forward) * face;
            Vector3 wave = new Vector3(0f, 0.07f * beat, 0.05f * Mathf.Sin(Time.time * 2.3f));
            Aim(_arm[0], _arm[1], body * (_now.UpperL + wave), w);
            Aim(_arm[1], _arm[2], body * (_now.LowerL + wave), w);
            Aim(_arm[3], _arm[4], body * (_now.UpperR - wave), w);
            Aim(_arm[4], _arm[5], body * (_now.LowerR - wave), w);
            for (int s = 0; s < 2; s++) Leg(_leg[s * 3], _leg[s * 3 + 1], _leg[s * 3 + 2], foot[s], footTurn[s], forward);
        }

        private static void Aim(Transform bone, Transform end, Vector3 direction, float w)
        {
            bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(end.position - bone.position, direction), w) * bone.rotation;
        }

        private static void Leg(Transform upper, Transform lower, Transform foot, Vector3 target, Quaternion turn, Vector3 knee)
        {
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, foot.position);
            Vector3 to = target - upper.position;
            float d = Mathf.Clamp(to.magnitude, 0.05f, a + b - 0.002f);
            Vector3 along = to.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(knee, along).normalized;
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            Aim(upper, lower, along * cos + bend * Mathf.Sqrt(1f - cos * cos), 1f);
            Aim(lower, foot, target - lower.position, 1f);
            foot.rotation = turn;
        }
    }
}
