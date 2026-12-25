using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using UnityEngine;

namespace RetroFPS.UI.HUD
{
    /// <summary>Synthesizes and plays 2D unpaused audio cues for the arena-clear card offer sequence.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class CardOfferAudio : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const int VoicePoolSize = 4;

        [SerializeField] private AudioSource source;

        private readonly AudioSource[] voices = new AudioSource[VoicePoolSize];
        private int nextVoice;
        private float uiVolume = 0.8f;

        private AudioClip slowMoDropClip;
        private AudioClip freezeBeatClip;
        private AudioClip resumeRampClip;
        private AudioClip cardRevealClip;
        private AudioClip rarityShimmerClip;
        private AudioClip hoverTickClip;
        private AudioClip rerollClip;
        private AudioClip confirmSealClip;
        private AudioClip refuseClip;

        private void Awake()
        {
            EnsureVoices();
            EnsureClips();
        }

        private void OnEnable()
        {
            EnsureVoices();
            EnsureClips();
            RunEvents.OnArenaClearSlowMoStarted += PlaySlowMoDrop;
            RunEvents.OnArenaClearFreezeBeat += PlayFreezeBeat;
            RunEvents.OnArenaClearResumeStarted += PlayResumeRamp;
            GameSettings.Changed += ApplySettings;
            ApplySettings(GameSettings.Current);
        }

        private void OnDisable()
        {
            RunEvents.OnArenaClearSlowMoStarted -= PlaySlowMoDrop;
            RunEvents.OnArenaClearFreezeBeat -= PlayFreezeBeat;
            RunEvents.OnArenaClearResumeStarted -= PlayResumeRamp;
            GameSettings.Changed -= ApplySettings;
        }

        private void OnDestroy()
        {
            DestroyClip(ref slowMoDropClip);
            DestroyClip(ref freezeBeatClip);
            DestroyClip(ref resumeRampClip);
            DestroyClip(ref cardRevealClip);
            DestroyClip(ref rarityShimmerClip);
            DestroyClip(ref hoverTickClip);
            DestroyClip(ref rerollClip);
            DestroyClip(ref confirmSealClip);
            DestroyClip(ref refuseClip);
        }

        /// <summary>Plays the slow-motion time-dilation drop cue.</summary>
        public void PlaySlowMoDrop() => PlayClip(slowMoDropClip, 0.90f, 1.0f);

        /// <summary>Plays the freeze-beat resonant impact cue right before the modal opens.</summary>
        public void PlayFreezeBeat() => PlayClip(freezeBeatClip, 0.95f, 1.0f);

        /// <summary>Plays the rising time-acceleration swell when returning to full gameplay speed.</summary>
        public void PlayResumeRamp() => PlayClip(resumeRampClip, 0.78f, 1.0f);

        /// <summary>Plays the staggered card reveal whoosh/chime and optional rarity shimmer.</summary>
        public void PlayCardReveal(int index, CardRarity rarity)
        {
            float pitch = 1.0f + Mathf.Clamp(index, 0, 2) * 0.12f;
            PlayClip(cardRevealClip, 0.82f, pitch);

            if (rarity == CardRarity.Rare)
                PlayClip(rarityShimmerClip, 0.68f, 1.0f);
            else if (rarity == CardRarity.Relic)
                PlayClip(rarityShimmerClip, 0.84f, 1.18f);
        }

        /// <summary>Plays a subtle tick when focus changes between choices.</summary>
        public void PlayHoverTick() => PlayClip(hoverTickClip, 0.52f, 1.0f);

        /// <summary>Plays a quick 3-step shuffling chime when rerolling an offer.</summary>
        public void PlayReroll() => PlayClip(rerollClip, 0.82f, 1.0f);

        /// <summary>Plays the confirm seal-lock chord or dismissive refuse thud.</summary>
        public void PlayConfirm(bool isRefuse)
        {
            if (isRefuse)
                PlayClip(refuseClip, 0.80f, 1.0f);
            else
                PlayClip(confirmSealClip, 0.92f, 1.0f);
        }

        private void ApplySettings(GameSettingsData data)
        {
            float previous = uiVolume;
            uiVolume = Mathf.Clamp01(data.UiVolume);
            float ratio = previous > 0.001f ? uiVolume / previous : 0f;
            for (int i = 0; i < VoicePoolSize; i++)
            {
                AudioSource voice = voices[i];
                if (voice != null && voice.isPlaying)
                    voice.volume = previous > 0.001f ? Mathf.Clamp01(voice.volume * ratio) : uiVolume;
            }
        }

        private void EnsureVoices()
        {
            if (source == null)
            {
                if (!TryGetComponent(out source))
                    source = gameObject.AddComponent<AudioSource>();
            }
            ConfigureSource(source);
            voices[0] = source;

            if (!Application.isPlaying) return;

            for (int i = 1; i < VoicePoolSize; i++)
            {
                if (voices[i] != null) continue;
                GameObject voiceGo = new GameObject("CardOfferVoice_" + i);
                voiceGo.hideFlags = HideFlags.DontSave;
                voiceGo.transform.SetParent(transform, false);
                AudioSource voice = voiceGo.AddComponent<AudioSource>();
                ConfigureSource(voice);
                voices[i] = voice;
            }
        }

        private static void ConfigureSource(AudioSource target)
        {
            if (target == null) return;
            target.ignoreListenerPause = true;
            target.playOnAwake = false;
            target.spatialBlend = 0f;
            target.loop = false;
        }

        private void EnsureClips()
        {
            if (slowMoDropClip == null) slowMoDropClip = CreateSlowMoDropClip();
            if (freezeBeatClip == null) freezeBeatClip = CreateFreezeBeatClip();
            if (resumeRampClip == null) resumeRampClip = CreateResumeRampClip();
            if (cardRevealClip == null) cardRevealClip = CreateCardRevealClip();
            if (rarityShimmerClip == null) rarityShimmerClip = CreateRarityShimmerClip();
            if (hoverTickClip == null) hoverTickClip = CreateHoverTickClip();
            if (rerollClip == null) rerollClip = CreateRerollClip();
            if (confirmSealClip == null) confirmSealClip = CreateConfirmSealClip();
            if (refuseClip == null) refuseClip = CreateRefuseClip();
        }

        private void PlayClip(AudioClip clip, float volumeScale, float pitch)
        {
            if (clip == null || !isActiveAndEnabled || !gameObject.activeInHierarchy) return;
            AudioSource voice = AcquireVoice();
            if (voice == null || !voice.gameObject.activeInHierarchy) return;
            voice.Stop();
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = Mathf.Clamp01(uiVolume * volumeScale);
            voice.Play();
        }

        private AudioSource AcquireVoice()
        {
            for (int i = 0; i < VoicePoolSize; i++)
            {
                int idx = (nextVoice + i) % VoicePoolSize;
                AudioSource candidate = voices[idx];
                if (candidate != null && !candidate.isPlaying)
                {
                    nextVoice = (idx + 1) % VoicePoolSize;
                    return candidate;
                }
            }
            AudioSource stolen = voices[nextVoice];
            nextVoice = (nextVoice + 1) % VoicePoolSize;
            return stolen != null ? stolen : source;
        }

        private static void DestroyClip(ref AudioClip clip)
        {
            if (clip == null) return;
            if (Application.isPlaying) Destroy(clip);
            else DestroyImmediate(clip);
            clip = null;
        }

        private static float NextNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFF) / 32767.5f - 1f;
        }

        private static AudioClip CreateSlowMoDropClip()
        {
            const float duration = 2.05f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];
            uint rng = 0x51A7BEEFu;
            float phase = 0f;
            float filteredNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float smooth = u * u * (3f - 2f * u);
                float freq = Mathf.Lerp(118f, 30f, smooth);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float attack = Mathf.Clamp01(t / 0.04f);
                float tail = Mathf.Clamp01((1f - u) / 0.25f);
                float env = attack * tail * Mathf.Lerp(0.95f, 0.55f, smooth);
                float sub = Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2f) * 0.14f;

                float cutoff = Mathf.Lerp(0.28f, 0.02f, smooth);
                filteredNoise = Mathf.Lerp(filteredNoise, NextNoise(ref rng), cutoff);
                float whoosh = filteredNoise * Mathf.Sin(u * Mathf.PI) * 0.38f;

                samples[i] = Mathf.Clamp((sub + whoosh) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_SlowMoDrop", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateResumeRampClip()
        {
            const float duration = 1.80f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];
            uint rng = 0x91C4A20Du;
            float phase = 0f;
            float filteredNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float smooth = u * u * (3f - 2f * u);
                float freq = Mathf.Lerp(32f, 114f, smooth);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Lerp(0.55f, 0.92f, smooth);
                float sub = Mathf.Sin(phase) * 0.58f + Mathf.Sin(phase * 2f) * 0.16f;

                float cutoff = Mathf.Lerp(0.02f, 0.26f, smooth);
                filteredNoise = Mathf.Lerp(filteredNoise, NextNoise(ref rng), cutoff);
                float whoosh = filteredNoise * Mathf.Sin(u * Mathf.PI) * 0.34f;

                samples[i] = Mathf.Clamp((sub + whoosh) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_ResumeRamp", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateFreezeBeatClip()
        {
            const float duration = 0.25f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];
            uint rng = 0x77E32A11u;
            float thudPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float thudFreq = Mathf.Lerp(140f, 44f, Mathf.Clamp01(t / 0.07f));
                thudPhase += 2f * Mathf.PI * thudFreq / SampleRate;

                float thud = Mathf.Sin(thudPhase) * Mathf.Exp(-t * 22f) * 0.78f;
                float bell = (Mathf.Sin(2f * Mathf.PI * 311f * t) * 0.40f
                    + Mathf.Sin(2f * Mathf.PI * 735f * t) * 0.25f
                    + Mathf.Sin(2f * Mathf.PI * 1390f * t) * 0.14f) * Mathf.Exp(-t * 14f);
                float click = NextNoise(ref rng) * Mathf.Exp(-t * 95f) * 0.35f;

                float attack = Mathf.Clamp01(t / 0.004f);
                float tail = Mathf.Clamp01((1f - u) * 4f);
                samples[i] = Mathf.Clamp((thud + bell + click) * attack * tail, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_FreezeBeat", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateCardRevealClip()
        {
            const float duration = 0.22f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];
            uint rng = 0x2468ACE1u;
            float smoothedNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;

                smoothedNoise = Mathf.Lerp(smoothedNoise, NextNoise(ref rng), 0.35f);
                float whooshEnv = Mathf.Sin(Mathf.Clamp01(t / 0.10f) * Mathf.PI);
                float whoosh = smoothedNoise * whooshEnv * 0.38f;

                float chimeTime = Mathf.Max(0f, t - 0.018f);
                float chimeGate = t >= 0.018f ? 1f : 0f;
                float chimeEnv = chimeGate * Mathf.Clamp01(chimeTime / 0.006f) * Mathf.Exp(-chimeTime * 16f);
                float chime = (Mathf.Sin(2f * Mathf.PI * 880f * chimeTime) * 0.50f
                    + Mathf.Sin(2f * Mathf.PI * 1320f * chimeTime) * 0.32f
                    + Mathf.Sin(2f * Mathf.PI * 1760f * chimeTime) * 0.18f) * chimeEnv;

                float fadeOut = Mathf.Clamp01((1f - u) * 5f);
                samples[i] = Mathf.Clamp((whoosh + chime) * fadeOut, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_Reveal", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateRarityShimmerClip()
        {
            const float duration = 0.32f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;

                float n1 = NoteHarmonic(t, 0.00f, 587.33f, 12f) * 0.32f;
                float n2 = NoteHarmonic(t, 0.045f, 880.00f, 11f) * 0.34f;
                float n3 = NoteHarmonic(t, 0.090f, 1174.66f, 10f) * 0.30f;
                float n4 = NoteHarmonic(t, 0.135f, 1760.00f, 9f) * 0.24f;

                float tail = Mathf.Clamp01((1f - u) * 4f);
                samples[i] = Mathf.Clamp((n1 + n2 + n3 + n4) * tail, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_RarityShimmer", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float NoteHarmonic(float t, float start, float freq, float decay)
        {
            if (t < start) return 0f;
            float dt = t - start;
            float env = Mathf.Clamp01(dt / 0.008f) * Mathf.Exp(-dt * decay);
            float main = Mathf.Sin(2f * Mathf.PI * freq * dt);
            float detune = Mathf.Sin(2f * Mathf.PI * (freq * 1.004f) * dt) * 0.45f;
            return (main + detune) * 0.7f * env;
        }

        private static AudioClip CreateHoverTickClip()
        {
            const float duration = 0.045f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];
            uint rng = 0x91827364u;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 95f);
                float wood = Mathf.Sin(2f * Mathf.PI * 460f * t) * 0.50f;
                float metal = Mathf.Sin(2f * Mathf.PI * 1580f * t) * 0.38f;
                float click = NextNoise(ref rng) * Mathf.Exp(-t * 180f) * 0.25f;
                samples[i] = Mathf.Clamp((wood + metal + click) * env, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_HoverTick", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateRerollClip()
        {
            const float duration = 0.22f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];
            uint rng = 0xCAFEBABEu;
            float smoothedNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                smoothedNoise = Mathf.Lerp(smoothedNoise, NextNoise(ref rng), 0.45f);

                float step1 = RerollStep(t, 0.000f, 660f, smoothedNoise);
                float step2 = RerollStep(t, 0.065f, 830f, smoothedNoise);
                float step3 = RerollStep(t, 0.130f, 1046.5f, smoothedNoise);

                samples[i] = Mathf.Clamp(step1 + step2 + step3, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_Reroll", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float RerollStep(float t, float start, float freq, float noise)
        {
            if (t < start) return 0f;
            float dt = t - start;
            if (dt > 0.085f) return 0f;
            float env = Mathf.Clamp01(dt / 0.004f) * Mathf.Exp(-dt * 42f);
            float tone = Mathf.Sin(2f * Mathf.PI * freq * dt) * 0.50f
                + Mathf.Sin(2f * Mathf.PI * freq * 1.5f * dt) * 0.25f;
            return (tone + noise * 0.30f) * env;
        }

        private static AudioClip CreateConfirmSealClip()
        {
            const float duration = 0.35f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];
            uint rng = 0xDEADBEEFu;
            float thudPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float thudFreq = Mathf.Lerp(96f, 38f, Mathf.Clamp01(t / 0.09f));
                thudPhase += 2f * Mathf.PI * thudFreq / SampleRate;

                float lockThud = Mathf.Sin(thudPhase) * Mathf.Exp(-t * 14f) * 0.65f;
                float transient = NextNoise(ref rng) * Mathf.Exp(-t * 70f) * 0.28f;

                float chordEnv = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 7.5f);
                float chord = (Mathf.Sin(2f * Mathf.PI * 196.00f * t) * 0.38f
                    + Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.30f
                    + Mathf.Sin(2f * Mathf.PI * 392.00f * t) * 0.24f
                    + Mathf.Sin(2f * Mathf.PI * 587.33f * t) * 0.16f) * chordEnv;

                float tail = Mathf.Clamp01((1f - u) * 3.5f);
                samples[i] = Mathf.Clamp((lockThud + transient + chord) * tail, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_ConfirmSeal", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateRefuseClip()
        {
            const float duration = 0.18f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float freq = Mathf.Lerp(145f, 56f, u);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float attack = Mathf.Clamp01(t / 0.008f);
                float env = attack * Mathf.Exp(-t * 18f);
                float thud = Mathf.Sin(phase) * 0.72f + Mathf.Sin(2f * Mathf.PI * 210f * t) * 0.18f;
                samples[i] = Mathf.Clamp(thud * env * Mathf.Clamp01((1f - u) * 4f), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CardOffer_Refuse", count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
