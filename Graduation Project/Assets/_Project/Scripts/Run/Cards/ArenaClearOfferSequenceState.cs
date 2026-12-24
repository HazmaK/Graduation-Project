using System;

namespace RetroFPS.Run.Cards
{
    /// <summary>Time ownership stages around an arena reward.</summary>
    public enum ArenaClearSequencePhase { Idle, SlowMoRamp, FreezeBeat, AwaitingOfferClose, ResumeRamp }

    /// <summary>Advances the arena reward timeline using only unscaled seconds.</summary>
    public sealed class ArenaClearOfferSequenceState
    {
        /// <summary>Clock values and one-shot signals for a single transition.</summary>
        public readonly struct StepResult
        {
            /// <summary>True on the first frozen frame.</summary>
            public bool EnteredFreezeBeat { get; }
            /// <summary>Open the offer after applying the returned clock values.</summary>
            public bool ReadyToOpenOffer { get; }
            /// <summary>True on the first resume frame.</summary>
            public bool EnteredResumeRamp { get; }
            /// <summary>True when the sequence finishes normally.</summary>
            public bool Completed { get; }
            /// <summary>Whether the caller owns the clock for this step.</summary>
            public bool ApplyTimeScale { get; }
            /// <summary>Requested simulation speed.</summary>
            public float TimeScale { get; }
            /// <summary>Requested physics interval.</summary>
            public float FixedDeltaTime { get; }

            internal StepResult(float scale, float fixedDelta, bool freeze = false,
                bool open = false, bool resume = false, bool completed = false)
            {
                ApplyTimeScale = true;
                TimeScale = scale;
                FixedDeltaTime = fixedDelta;
                EnteredFreezeBeat = freeze;
                ReadyToOpenOffer = open;
                EnteredResumeRamp = resume;
                Completed = completed;
            }
        }

        private readonly float _slowDuration, _target, _freezeDuration, _resumeStart, _resumeDuration;
        private readonly float _shortSlow, _shortTarget, _shortFreeze, _shortResume;
        private bool _reduced;
        private float _elapsed, _duration;

        /// <summary>Configures unscaled durations and speed ratios for both motion profiles.</summary>
        public ArenaClearOfferSequenceState(float slowMoDuration = 1.40f, float slowMoTargetScale = 0.05f,
            float freezeBeatDuration = 0.24f, float resumeStartScale = 0.05f, float resumeDuration = 1.40f,
            float reducedSlowMoDuration = 0.30f, float reducedSlowMoTargetScale = 0.30f,
            float reducedFreezeBeatDuration = 0.08f, float reducedResumeDuration = 0.30f)
        {
            _slowDuration = slowMoDuration;
            _target = slowMoTargetScale;
            _freezeDuration = freezeBeatDuration;
            _resumeStart = resumeStartScale;
            _resumeDuration = resumeDuration;
            _shortSlow = reducedSlowMoDuration;
            _shortTarget = reducedSlowMoTargetScale;
            _shortFreeze = reducedFreezeBeatDuration;
            _shortResume = reducedResumeDuration;
        }

        /// <summary>Current timeline stage.</summary>
        public ArenaClearSequencePhase Phase { get; private set; }
        /// <summary>Whether a reward is in progress.</summary>
        public bool IsActive => Phase != ArenaClearSequencePhase.Idle;
        /// <summary>Last requested simulation speed.</summary>
        public float CurrentTimeScale { get; private set; }
        /// <summary>Simulation speed captured before the ramp.</summary>
        public float BaselineTimeScale { get; private set; }
        /// <summary>Physics interval captured before the ramp.</summary>
        public float BaselineFixedDeltaTime { get; private set; }
        /// <summary>Fraction of the timed stage elapsed, or zero outside timed stages.</summary>
        public float PhaseNormalizedProgress => _duration > 0f ? Math.Min(1f, _elapsed / _duration) : 0f;

        /// <summary>Captures the clock once and starts a fresh ramp.</summary>
        public bool TryBegin(float baselineTimeScale, float baselineFixedDeltaTime, bool reduceMotion)
        {
            if (IsActive) return false;
            CurrentTimeScale = BaselineTimeScale = baselineTimeScale >= 0.05f ? baselineTimeScale : 0.05f;
            BaselineFixedDeltaTime = baselineFixedDeltaTime > 0f ? baselineFixedDeltaTime : 0.02f;
            _reduced = reduceMotion;
            Enter(ArenaClearSequencePhase.SlowMoRamp, _reduced ? _shortSlow : _slowDuration);
            return true;
        }

        /// <summary>Advances at most one stage so a long frame cannot skip the freeze.</summary>
        public StepResult Tick(float unscaledDeltaTime)
        {
            if (!IsActive || Phase == ArenaClearSequencePhase.AwaitingOfferClose) return default;
            if (unscaledDeltaTime > 0f) _elapsed += unscaledDeltaTime;
            float t = PhaseNormalizedProgress;
            float smooth = t * t * (3f - 2f * t);
            switch (Phase)
            {
                case ArenaClearSequencePhase.SlowMoRamp:
                    if (_elapsed < _duration)
                    {
                        float floor = _reduced ? _shortTarget : _target;
                        return Scale(1f - (1f - floor) * smooth);
                    }
                    Enter(ArenaClearSequencePhase.FreezeBeat, _reduced ? _shortFreeze : _freezeDuration);
                    CurrentTimeScale = 0f;
                    return new StepResult(0f, BaselineFixedDeltaTime, freeze: true);

                case ArenaClearSequencePhase.FreezeBeat:
                    if (_elapsed < _duration) return new StepResult(0f, BaselineFixedDeltaTime);
                    // The view snapshots the clock synchronously when the offer opens.
                    Enter(ArenaClearSequencePhase.AwaitingOfferClose);
                    CurrentTimeScale = BaselineTimeScale;
                    return new StepResult(CurrentTimeScale, BaselineFixedDeltaTime, open: true);

                case ArenaClearSequencePhase.ResumeRamp:
                    if (_elapsed >= _duration) return Finish(true);
                    float start = _reduced ? _shortTarget : _resumeStart;
                    return Scale(start + (1f - start) * smooth);

                default:
                    return default;
            }
        }

        /// <summary>Reclaims the clock from the offer and optionally eases back to gameplay.</summary>
        public StepResult NotifyOfferClosed(bool startResumeRamp)
        {
            if (Phase != ArenaClearSequencePhase.AwaitingOfferClose) return default;
            if (!startResumeRamp) return Finish(true);
            Enter(ArenaClearSequencePhase.ResumeRamp, _reduced ? _shortResume : _resumeDuration);
            float start = _reduced ? _shortTarget : _resumeStart;
            return Scale(start, true);
        }

        /// <summary>Releases an active timeline and returns the original clock values.</summary>
        public StepResult Cancel() => IsActive ? Finish(false) : default;

        private void Enter(ArenaClearSequencePhase phase, float duration = 0f)
        {
            Phase = phase;
            _duration = duration;
            _elapsed = 0f;
        }

        private StepResult Scale(float ratio, bool resume = false)
        {
            CurrentTimeScale = BaselineTimeScale * ratio;
            return new StepResult(CurrentTimeScale, Math.Max(0.000001f, BaselineFixedDeltaTime * ratio),
                resume: resume);
        }

        private StepResult Finish(bool completed)
        {
            Enter(ArenaClearSequencePhase.Idle);
            CurrentTimeScale = BaselineTimeScale;
            return new StepResult(CurrentTimeScale, BaselineFixedDeltaTime, completed: completed);
        }
    }
}
