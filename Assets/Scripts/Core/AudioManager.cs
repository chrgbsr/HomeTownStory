using UnityEngine;

namespace HomeTownStory.Core
{
    /// <summary>
    /// Procedural SFX & vehicle engine audio manager (100% original synthesized sounds,
    /// zero external downloads or copyright issues). Works offline on Android immediately.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public bool IsMuted { get; private set; }

        private AudioSource _sfxSource;
        private AudioSource _engineSource;
        private AudioSource _ambienceSource;

        private AudioClip _clickClip;
        private AudioClip _introClip;
        private AudioClip _footstepClip;
        private AudioClip _jumpClip;
        private AudioClip _landClip;
        private AudioClip _doorClip;
        private AudioClip _hornClip;
        private AudioClip _crashClip;
        private AudioClip _carEngineClip;
        private AudioClip _bikeEngineClip;
        private AudioClip _windClip;

        private bool _engineIsBike;

        public static AudioManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _engineSource = gameObject.AddComponent<AudioSource>();
            _engineSource.loop = true;
            _engineSource.playOnAwake = false;
            _engineSource.volume = 0f;
            _engineSource.spatialBlend = 0f;

            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.loop = true;
            _ambienceSource.playOnAwake = false;
            _ambienceSource.volume = 0.06f;

            BuildClips();

            _ambienceSource.clip = _windClip;
            _ambienceSource.Play();
        }

        private void BuildClips()
        {
            _clickClip = CreateTone("Click", 0.055f, t =>
                Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(920f, 420f, t / 0.055f) * t) * Mathf.Exp(-t * 45f) * 0.45f);

            // Warm golden-hour pentatonic intro chime
            _introClip = CreateTone("IntroChime", 1.35f, t =>
            {
                float env = Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-t * 2.1f);
                float n1 = Mathf.Sin(2f * Mathf.PI * 261.63f * t);
                float n2 = t > 0.14f ? Mathf.Sin(2f * Mathf.PI * 329.63f * (t - 0.14f)) * Mathf.Exp(-(t - 0.14f) * 2.4f) : 0f;
                float n3 = t > 0.28f ? Mathf.Sin(2f * Mathf.PI * 392.00f * (t - 0.28f)) * Mathf.Exp(-(t - 0.28f) * 2.2f) : 0f;
                float n4 = t > 0.42f ? Mathf.Sin(2f * Mathf.PI * 523.25f * (t - 0.42f)) * Mathf.Exp(-(t - 0.42f) * 2.0f) : 0f;
                return (n1 * env * 0.28f) + (n2 * 0.24f) + (n3 * 0.24f) + (n4 * 0.28f);
            });

            _footstepClip = CreateTone("Footstep", 0.09f, t =>
            {
                float noise = (Mathf.PerlinNoise(t * 240f, 1.3f) * 2f - 1f);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(150f, 55f, t / 0.09f) * t);
                return (noise * 0.35f + thud * 0.55f) * Mathf.Exp(-t * 38f) * 0.4f;
            });

            _jumpClip = CreateTone("Jump", 0.16f, t =>
                Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(190f, 440f, t / 0.16f) * t) * Mathf.Sin(Mathf.PI * t / 0.16f) * 0.35f);

            _landClip = CreateTone("Land", 0.13f, t =>
            {
                float noise = (Mathf.PerlinNoise(t * 180f, 4.7f) * 2f - 1f);
                float bass = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 40f, t / 0.13f) * t);
                return (bass * 0.7f + noise * 0.3f) * Mathf.Exp(-t * 28f) * 0.55f;
            });

            _doorClip = CreateTone("Door", 0.14f, t =>
            {
                float s1 = Mathf.Sin(2f * Mathf.PI * 140f * t) * Mathf.Exp(-t * 42f);
                float s2 = t > 0.055f ? Mathf.Sin(2f * Mathf.PI * 95f * (t - 0.055f)) * Mathf.Exp(-(t - 0.055f) * 35f) : 0f;
                return (s1 + s2 * 1.2f) * 0.45f;
            });

            // Friendly Indian town vehicle horn (dual tone)
            _hornClip = CreateTone("Horn", 0.38f, t =>
            {
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.38f - t) / 0.05f);
                float a = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 392f * t)) * 0.25f + Mathf.Sin(2f * Mathf.PI * 392f * t) * 0.25f;
                float b = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 493.8f * t)) * 0.22f + Mathf.Sin(2f * Mathf.PI * 493.8f * t) * 0.22f;
                return (a + b) * env * 0.42f;
            });

            _crashClip = CreateTone("Crash", 0.45f, t =>
            {
                float env = Mathf.Exp(-t * 7.5f);
                float n1 = Mathf.Sin(t * 4321f) * Mathf.Cos(t * 1793f);
                float n2 = Mathf.PerlinNoise(t * 500f, 8.2f) * 2f - 1f;
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 32f, t / 0.45f) * t);
                return (n1 * 0.35f + n2 * 0.35f + boom * 0.65f) * env * 0.72f;
            });

            _carEngineClip = CreateTone("CarEngine", 0.5f, t =>
            {
                float baseF = 58f;
                float w = Mathf.Sin(2f * Mathf.PI * baseF * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * baseF * 2f * t) * 0.25f
                        + Mathf.Sin(2f * Mathf.PI * baseF * 3f * t) * 0.12f;
                float rumble = Mathf.Sin(2f * Mathf.PI * 14f * t) * 0.15f + 0.85f;
                return w * rumble * 0.45f;
            });

            _bikeEngineClip = CreateTone("BikeEngine", 0.4f, t =>
            {
                float baseF = 92f;
                float saw = (Mathf.Repeat(t * baseF, 1f) * 2f - 1f) * 0.28f;
                float sin = Mathf.Sin(2f * Mathf.PI * baseF * t) * 0.45f
                          + Mathf.Sin(2f * Mathf.PI * baseF * 2.0f * t) * 0.22f;
                float putter = Mathf.Sin(2f * Mathf.PI * 22f * t) * 0.18f + 0.82f;
                return (saw + sin) * putter * 0.40f;
            });

            _windClip = CreateTone("Wind", 2.0f, t =>
            {
                float n = Mathf.PerlinNoise(t * 6.5f, 3.1f) * 2f - 1f;
                float swell = Mathf.Sin(2f * Mathf.PI * t / 2.0f) * 0.25f + 0.75f;
                return n * swell * 0.3f;
            });
        }

        private AudioClip CreateTone(string name, float duration, System.Func<float, float> sampler)
        {
            const int rate = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(duration * rate));
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                data[i] = Mathf.Clamp(sampler(t), -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        public void PlayClick() => PlayOneShot(_clickClip, 0.55f, Random.Range(0.95f, 1.06f));
        public void PlayIntroChime() => PlayOneShot(_introClip, 0.75f, 1f);
        public void PlayFootstep() => PlayOneShot(_footstepClip, 0.32f, Random.Range(0.88f, 1.14f));
        public void PlayJump() => PlayOneShot(_jumpClip, 0.42f, Random.Range(0.96f, 1.06f));
        public void PlayLand() => PlayOneShot(_landClip, 0.50f, Random.Range(0.90f, 1.08f));
        public void PlayDoor() => PlayOneShot(_doorClip, 0.65f, 1f);
        public void PlayHorn() => PlayOneShot(_hornClip, 0.72f, 1f);

        public void PlayCrash(float intensity01)
        {
            float v = Mathf.Lerp(0.35f, 0.95f, Mathf.Clamp01(intensity01));
            PlayOneShot(_crashClip, v, Random.Range(0.84f, 1.05f));
        }

        public void UpdateEngine(bool active, bool isBike, float speedRatio01)
        {
            if (_engineSource == null) return;
            if (!active)
            {
                _engineSource.volume = Mathf.MoveTowards(_engineSource.volume, 0f, Time.deltaTime * 3f);
                if (_engineSource.volume <= 0.005f && _engineSource.isPlaying)
                    _engineSource.Stop();
                return;
            }

            if (_engineIsBike != isBike || !_engineSource.isPlaying)
            {
                _engineIsBike = isBike;
                _engineSource.clip = isBike ? _bikeEngineClip : _carEngineClip;
                _engineSource.Play();
            }

            float targetPitch = isBike
                ? Mathf.Lerp(0.82f, 2.15f, speedRatio01)
                : Mathf.Lerp(0.75f, 1.85f, speedRatio01);
            float targetVol = Mathf.Lerp(0.16f, 0.38f, speedRatio01);
            _engineSource.pitch = Mathf.Lerp(_engineSource.pitch, targetPitch, Time.deltaTime * 6f);
            _engineSource.volume = Mathf.Lerp(_engineSource.volume, targetVol, Time.deltaTime * 5f);
        }

        private void PlayOneShot(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _sfxSource == null || IsMuted) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volume);
        }
    }
}
