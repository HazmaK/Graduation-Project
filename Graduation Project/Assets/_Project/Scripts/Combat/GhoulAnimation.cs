using RetroFPS.Pause;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace RetroFPS.Combat
{
    // Gameplay owns phase timing. Only the visual child is animated.
    [DisallowMultipleComponent, RequireComponent(typeof(BasicEnemyAI))]
    public sealed class GhoulAnimation : MonoBehaviour
    {
        private enum Pose { Idle, Run, Attack, Hit, Death }
        [SerializeField] private Animator animator;
        [SerializeField] private AnimationClip idle, run, attack, hit, death;
        [SerializeField] private Transform head, headBox, headSocket;
        [SerializeField] private float strideSpeed;
        [SerializeField] private AvatarMask lowerBody;
        private AnimationLayerMixerPlayable _layers;
        private AnimationClipPlayable _steps;
        private float _strideTime;
        private BasicEnemyAI _ai;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private readonly AnimationClipPlayable[] _inputs = new AnimationClipPlayable[5];
        private Vector3 _previous;
        private Pose _pose;
        private float _time, _speed;
        private uint _stun;

        private void Awake()
        {
            _ai = GetComponent<BasicEnemyAI>();
            _graph = PlayableGraph.Create("Ghoul");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _mixer = AnimationMixerPlayable.Create(_graph, _inputs.Length);
            _layers = AnimationLayerMixerPlayable.Create(_graph, 2);
            _steps = AnimationClipPlayable.Create(_graph, run);
            _graph.Connect(_mixer, 0, _layers, 0);
            _graph.Connect(_steps, 0, _layers, 1);
            _layers.SetInputWeight(0, 1f);
            _layers.SetLayerMaskFromAvatarMask(1, lowerBody);
            AnimationPlayableOutput.Create(_graph, "Visual", animator).SetSourcePlayable(_layers);
            Connect(Pose.Idle, idle);
            Connect(Pose.Run, run);
            Connect(Pose.Attack, attack);
            Connect(Pose.Hit, hit);
            Connect(Pose.Death, death);
        }

        private void Connect(Pose pose, AnimationClip clip)
        {
            int index = (int)pose;
            _inputs[index] = AnimationClipPlayable.Create(_graph, clip);
            _graph.Connect(_inputs[index], 0, _mixer, index);
        }

        private void OnEnable()
        {
            _previous = transform.position;
            _speed = _time = _strideTime = 0f;
            _layers.SetInputWeight(1, 0f);
            _pose = Pose.Idle;
            for (int i = 0; i < _inputs.Length; i++)
                _mixer.SetInputWeight(i, i == 0 ? 1f : 0f);
            _inputs[0].SetTime(0);
            _graph.Play();
            _graph.Evaluate(0f);
        }

        private void OnDisable()
        {
            if (_graph.IsValid()) _graph.Stop();
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (GamePause.IsSimulationBlocked || dt <= 0f) return;
            Vector3 delta = transform.position - _previous;
            _previous = transform.position;
            delta.y = 0f;
            float distance = delta.magnitude;
            _speed = Mathf.Lerp(_speed, Mathf.Min(8f, distance / dt), 1f - Mathf.Exp(-20f * dt));
            GhoulAttackLoop loop = _ai.AttackLoop;
            Pose next = !_ai.IsAlive ? Pose.Death : _ai.IsStunned ? Pose.Hit :
                loop.IsActive ? Pose.Attack : _speed > 0.3f ? Pose.Run : Pose.Idle;
            if (next != _pose || (next == Pose.Hit && _stun != _ai.StunSequence))
            {
                _time = 0f;
                _pose = next;
                _stun = _ai.StunSequence;
            }
            float blend = Mathf.Min(1f, dt / (next == Pose.Attack ? 0.065f : 0.1f));
            float remaining = 1f;
            for (int i = 0; i < _inputs.Length; i++)
            {
                if (i == (int)next) continue;
                float weight = Mathf.Max(0f, _mixer.GetInputWeight(i) - blend);
                _mixer.SetInputWeight(i, weight);
                remaining -= weight;
            }
            _mixer.SetInputWeight((int)next, remaining);
            _time += dt;
            UpdateFootwork(next, distance, dt);
            float sample = next switch
            {
                Pose.Run => _strideTime,
                Pose.Attack => AttackTime(loop) * attack.length,
                Pose.Hit => Mathf.Clamp01(_time / 0.75f) * hit.length,
                Pose.Death => Mathf.Clamp01(_time / FallSeconds) * death.length,
                _ => _time % idle.length
            };
            _inputs[(int)next].SetTime(sample);
            _graph.Evaluate(0f);
            if (_ai.IsAlive)
            {
                Vector3 center = head.position + head.up * (0.12f * transform.lossyScale.y);
                headBox.position = center;
                headSocket.position = center;
            }
        }

        // Share stride phase across chase and attack. Only actual controller
        // travel advances the feet, including partial steps against obstacles.
        private void UpdateFootwork(Pose next, float distance, float dt)
        {
            if (next == Pose.Run || next == Pose.Attack)
            {
                float metersPerSecond = strideSpeed * Mathf.Max(0.01f, transform.lossyScale.y);
                _strideTime = (_strideTime + distance / metersPerSecond) % run.length;
                _steps.SetTime(_strideTime);
            }
            float target = next == Pose.Attack ? Mathf.Clamp01(distance / (dt * 1.25f)) : 0f;
            float weight = Mathf.MoveTowards(_layers.GetInputWeight(1), target, dt / 0.075f);
            _layers.SetInputWeight(1, weight);
        }

        internal const float FallSeconds = 1.15f;

        // Both hands reach the target near 31% of Zombie Attack. Reverse the
        // follow-through for the short second windup instead of snapping back.
        private static float AttackTime(GhoulAttackLoop loop)
        {
            float t = loop.PhaseProgress;
            return loop.Phase switch
            {
                GhoulAttackPhase.ClawWindup when loop.SwipeIndex == 0 => Mathf.Lerp(0.12f, 0.30f, t),
                GhoulAttackPhase.ClawWindup => t < 0.7f ? Mathf.Lerp(0.35f, 0.23f, t / 0.7f)
                    : Mathf.Lerp(0.23f, 0.30f, (t - 0.7f) / 0.3f),
                GhoulAttackPhase.ClawStrike => Mathf.Lerp(0.30f, 0.35f, t),
                GhoulAttackPhase.LungeWindup => Mathf.Lerp(0.10f, 0.25f, t),
                GhoulAttackPhase.Lunging => Mathf.Lerp(0.25f, 0.31f, t),
                GhoulAttackPhase.LungeRecover => Mathf.Lerp(0.31f, 0.58f, t),
                _ => Mathf.Lerp(0.35f, 0.58f, t)
            };
        }
    }
}
