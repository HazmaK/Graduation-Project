using RetroFPS.Pause;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace RetroFPS.Combat
{
    /// <summary>Samples the giant before SocketFollow copies the final pose to combat hitboxes.</summary>
    [DefaultExecutionOrder(-60), DisallowMultipleComponent]
    public sealed class PenitentMotion : MonoBehaviour
    {
        [SerializeField] private PenitentAI owner;
        [SerializeField] private Animator rig;
        [SerializeField] private Transform wrist, elbow, otherHand, shield, marker, face, head;
        [SerializeField] private AnimationClip block, walk, impact, slam;
        // Horizontal travel of one full cycle before the FBX was baked in place.
        private const float WalkCycleDistance = 10.66797f;
        private float _walkTime;
        private Vector3 _previousPosition;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private float _clock, _walk, _move, _reaction, _attack, _stagger, _frame;

        private void OnEnable()
        {
            _graph = PlayableGraph.Create("Penitent");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _mixer = AnimationMixerPlayable.Create(_graph, 4);
            Connect(0, block);
            Connect(1, walk);
            Connect(2, impact);
            Connect(3, slam);
            AnimationPlayableOutput.Create(_graph, "Body", rig).SetSourcePlayable(_mixer);
            _graph.Play();
            ResetPose();
        }

        private void Connect(int port, AnimationClip clip)
        {
            var player = AnimationClipPlayable.Create(_graph, clip);
            player.SetSpeed(0);
            _graph.Connect(player, 0, _mixer, port);
        }

        private void OnDisable()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }

        internal void ResetPose()
        {
            _clock = _walk = _move = _attack = _stagger = _frame = 0f;
            _walkTime = 0f;
            _previousPosition = transform.position;
            _reaction = 2f;
            if (_graph.IsValid() && rig.isActiveAndEnabled) Sample(PenitentAttackPhase.Advance, 0f, 0f);
        }

        internal void SetMovement(float speed) => _move = Mathf.Clamp01(speed);
        internal void React() => _reaction = 0f;

        // The AI requests sound and particles in Update, before the next socket pass.
        internal Vector3 SampleContact()
        {
            Sample(PenitentAttackPhase.SlamStrike, 0f, 0f);
            return shield.TransformPoint(Vector3.forward * .139f);
        }

        private void LateUpdate()
        {
            if (GamePause.IsSimulationBlocked || !owner.IsAlive || !rig.isActiveAndEnabled) return;
            AdvanceWalk(transform.position);
            Sample(owner.MotionPhase, owner.MotionProgress, Time.deltaTime);
        }

        private void AdvanceWalk(Vector3 position)
        {
            Vector3 delta = position - _previousPosition;
            _previousPosition = position;
            if (_move <= 0f) return;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance < .00001f)
            {
                _move = 0f;
                return;
            }
            float stride = WalkCycleDistance * Mathf.Abs(rig.transform.lossyScale.z);
            _walkTime = Mathf.Repeat(_walkTime + distance * walk.length / Mathf.Max(.001f, stride), walk.length);
        }

        private void Pose(int index, float time, float weight)
        {
            _mixer.GetInput(index).SetTime(time);
            _mixer.SetInputWeight(index, weight);
        }

        private void Sample(PenitentAttackPhase phase, float progress, float dt)
        {
            _clock += dt;
            _reaction += dt;
            _walk = Mathf.MoveTowards(_walk, _move, dt * 7f);
            bool broken = phase == PenitentAttackPhase.GuardBroken;
            _stagger = Mathf.MoveTowards(_stagger, broken ? 1f : 0f, dt * 7f);
            // Source frames 24..120. Both wrists reach the ground at frame 68.
            switch (phase)
            {
                case PenitentAttackPhase.SlamWindup:
                    _frame = 44f * progress;
                    _attack = Mathf.SmoothStep(0f, 1f, progress * 5f);
                    break;
                case PenitentAttackPhase.SlamStrike:
                    _frame = 44f + 6f * progress;
                    _attack = 1f;
                    break;
                case PenitentAttackPhase.SlamRecover:
                    _frame = 50f + 46f * progress;
                    _attack = Mathf.SmoothStep(1f, 0f, (progress - .75f) * 4f);
                    break;
                default:
                    _attack = Mathf.MoveTowards(_attack, 0f, dt * 7f);
                    break;
            }

            float recoil = Mathf.Clamp01(Mathf.Min(_reaction * 16f, (impact.length - _reaction) * 4f));
            float hit = Mathf.Max(recoil, _stagger);
            float locomotion = (1f - _attack) * (1f - hit);
            Pose(0, Mathf.PingPong(_clock * .48f, block.length), locomotion * (1f - _walk));
            Pose(1, _walkTime, locomotion * _walk);
            Pose(2, Mathf.Lerp(Mathf.Min(_reaction, impact.length), .4f, _stagger), hit * (1f - _attack));
            Pose(3, _frame / 30f, _attack);
            _graph.Evaluate(0f);
            PlaceShield();
        }

        private void PlaceShield()
        {
            Vector3 hand = transform.InverseTransformPoint(wrist.position);
            Vector3 arm = transform.InverseTransformPoint(elbow.position);
            Vector3 right = transform.InverseTransformPoint(otherHand.position);
            float grip = _attack * Mathf.SmoothStep(0f, 1f, (_frame - 30f) / 8f)
                * Mathf.SmoothStep(1f, 0f, (_frame - 64f) / 22f);
            // Follow one wrist until the hands meet. Never centre a raised shield between outstretched arms.
            Vector3 guard = Vector3.Lerp(hand, arm, Mathf.Lerp(.48f, .32f, _walk));
            Vector3 anchor = Vector3.Lerp(Vector3.Lerp(guard, hand, _attack), (hand + right) * .5f, grip);
            float lift = Mathf.SmoothStep(0f, 1f, (_frame - 8f) / 7f);
            float swing = Mathf.SmoothStep(0f, 1f, (_frame - 35f) / 9f);
            float returnUp = Mathf.SmoothStep(1f, 0f, (_frame - 66f) / 24f);
            float pitch = Mathf.Lerp(-90f * lift, 90f, swing) * returnUp * _attack;
            Quaternion rotation = Quaternion.Euler(pitch, 0f, -52f * _stagger);
            float overhead = _attack * lift * (1f - swing);
            Vector3 centre = anchor + rotation * Vector3.forward * (.205f + .115f * overhead);
            centre.x -= .16f * _stagger;
            centre.y -= .18f * _stagger;
            Vector3 up = rotation * Vector3.up;
            float floor = .8f * Mathf.Abs(up.y) + .139f * Mathf.Abs((rotation * Vector3.forward).y)
                + .35f * Mathf.Abs((rotation * Vector3.right).y);
            float strike = _attack * Mathf.SmoothStep(0f, 1f, (_frame - 42f) / 2f)
                * Mathf.SmoothStep(1f, 0f, (_frame - 47f) / 10f);
            centre.y = Mathf.Lerp(Mathf.Max(floor, centre.y), floor, strike);
            shield.SetLocalPositionAndRotation(centre, rotation);
            bool defending = owner.IsGuardUp;
            if (marker.gameObject.activeSelf != defending) marker.gameObject.SetActive(defending);
            face.position = defending ? marker.position : head.position + transform.TransformVector(Vector3.forward * .18f);
        }
    }
}
