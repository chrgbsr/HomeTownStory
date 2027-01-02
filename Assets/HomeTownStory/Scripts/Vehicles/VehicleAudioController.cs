using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Self-contained vehicle audio controller: synthesizes clean procedural
    /// fallback loops (engine, horn, impact, door, explosion) when custom clips
    /// are not yet assigned, and crossfades RPM/load cleanly.
    /// </summary>
    public class VehicleAudioController : MonoBehaviour
    {
        [Header("Optional Custom Clips (Procedural fallback generated if empty)")]
        [SerializeField] private AudioClip customEngineLoop;
        [SerializeField] private AudioClip customHornClip;
        [SerializeField] private AudioClip customImpactClip;
        [SerializeField] private AudioClip customDoorClip;
        [SerializeField] private AudioClip customExplosionClip;

        private AudioSource _engineSrc;
        private AudioSource _fxSrc;
        private VehicleConfig _cfg;
        private AudioClip _hornClip;
        private AudioClip _impactClip;
        private AudioClip _doorClip;
        private AudioClip _explosionClip;
        private bool _engineRunning;

        public void Initialize(VehicleConfig cfg)
        {
            _cfg = cfg;
            _engineSrc = gameObject.AddComponent<AudioSource>();
            _engineSrc.loop = true;
            _engineSrc.playOnAwake = false;
            _engineSrc.spatialBlend = 0.85f;
            _engineSrc.maxDistance = 45f;
            _engineSrc.clip = customEngineLoop != null
                ? customEngineLoop
                : CreateEngineTone(cfg.isTwoWheeler ? 92f : 58f, cfg.isTwoWheeler);

            _fxSrc = gameObject.AddComponent<AudioSource>();
            _fxSrc.playOnAwake = false;
            _fxSrc.spatialBlend = 0.75f;
            _fxSrc.maxDistance = 55f;

            _hornClip = customHornClip != null ? customHornClip : CreateHornTone(cfg.hornFrequencyHz, cfg.isTwoWheeler);
            _impactClip = customImpactClip != null ? customImpactClip : CreateNoiseBurst(0.26f, 450f);
            _doorClip = customDoorClip != null ? customDoorClip : CreateDoorThud();
            _explosionClip = customExplosionClip != null ? customExplosionClip : CreateNoiseBurst(0.95f, 240f);
        }

        public void SetEngineRunning(bool running)
        {
            _engineRunning = running;
            if (_engineSrc == null) return;
            if (running && !_engineSrc.isPlaying) _engineSrc.Play();
            else if (!running && _engineSrc.isPlaying) _engineSrc.Stop();
        }

        public void UpdateEngine(float speedRatio, float throttleAbs, bool damaged)
        {
            if (!_engineRunning || _engineSrc == null || _cfg == null) return;
            float volScale = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.85f;
            float targetPitch = Mathf.Lerp(_cfg.engineBasePitch, _cfg.engineMaxPitch, Mathf.Clamp01(speedRatio));
            if (damaged) targetPitch *= 0.88f + Mathf.Sin(Time.time * 22f) * 0.06f;
            _engineSrc.pitch = Mathf.Lerp(_engineSrc.pitch, targetPitch, Time.deltaTime * 8f);
            _engineSrc.volume = Mathf.Clamp01((0.16f + throttleAbs * 0.20f + speedRatio * 0.14f) * volScale);
        }

        public void PlayHorn() => PlayClip(_hornClip, 0.75f);
        public void PlayImpact(float intensity01) => PlayClip(_impactClip, Mathf.Clamp(0.25f + intensity01 * 0.65f, 0.2f, 0.95f));
        public void PlayDoor() => PlayClip(_doorClip, 0.65f);
        public void PlayExplosion() => PlayClip(_explosionClip, 1.0f);

        private void PlayClip(AudioClip clip, float vol)
        {
            if (_fxSrc == null || clip == null) return;
            float sfx = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : 0.85f;
            _fxSrc.PlayOneShot(clip, Mathf.Clamp01(vol * sfx));
        }

        private static AudioClip CreateEngineTone(float baseHz, bool bikeThump)
        {
            int sr = 22050;
            int len = sr;
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float saw = Mathf.Sin(2f * Mathf.PI * baseHz * t) * 0.55f
                          + Mathf.Sin(4f * Mathf.PI * baseHz * t) * 0.28f
                          + Mathf.Sin(6f * Mathf.PI * baseHz * t) * 0.14f;
                float pulse = bikeThump ? (0.65f + 0.35f * Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 11f * t))) : 1f;
                data[i] = saw * pulse * 0.45f;
            }
            var clip = AudioClip.Create("EngineSynth", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateHornTone(float hz, bool single)
        {
            int sr = 22050;
            int len = (int)(sr * 0.38f);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Min(1f, (0.38f - t) / 0.05f);
                float sig = Mathf.Sin(2f * Mathf.PI * hz * t) * 0.6f;
                if (!single) sig += Mathf.Sin(2f * Mathf.PI * (hz * 1.26f) * t) * 0.4f;
                data[i] = Mathf.Clamp(sig * 1.4f, -0.8f, 0.8f) * env * 0.5f;
            }
            var clip = AudioClip.Create("HornSynth", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDoorThud()
        {
            int sr = 22050;
            int len = (int)(sr * 0.16f);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                data[i] = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 44f, t / 0.16f) * t) * Mathf.Exp(-t * 22f) * 0.7f;
            }
            var clip = AudioClip.Create("DoorThud", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseBurst(float dur, float cutoffHint)
        {
            int sr = 22050;
            int len = (int)(sr * dur);
            var data = new float[len];
            float last = 0f;
            float alpha = Mathf.Clamp01(cutoffHint / (sr * 0.5f));
            var rng = new System.Random(42);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                last = Mathf.Lerp(last, n, alpha);
                data[i] = last * Mathf.Exp(-t * 3.8f) * 0.9f;
            }
            var clip = AudioClip.Create("ImpactExplosionSynth", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
