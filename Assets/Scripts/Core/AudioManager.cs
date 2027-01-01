using UnityEngine;

namespace HomeTownStory.Core
{
    /// <summary>
    /// 44.1 kHz studio-style procedural DSP SFX engine:
    /// - Filtered multi-layer gunshots (Pistol, SMG, Shotgun, Launcher/Explosion)
    /// - Realistic crunching car crash + glass shatter
    /// - Punch impact thwack, footsteps, jump, heavy car door clunk
    /// - Looping wailing Indian Police Siren (when Wanted > 0)
    /// - Rich multi-harmonic Car engine & single-cylinder Bike exhaust thump
    /// - Dual-tone town horn, cow moo, dog bark, goat bleat
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public bool IsMuted { get; private set; }

        private AudioSource _sfx;
        private AudioSource _engine;
        private AudioSource _siren;
        private AudioSource _ambience;

        private AudioClip _click, _intro, _footstep, _jump, _land, _door, _horn;
        private AudioClip _punch, _pistol, _smg, _shotgun, _explosion, _crash;
        private AudioClip _carEngine, _supercarEngine, _bikeEngine, _superbikeEngine, _autoEngine, _tractorEngine, _heliEngine, _planeEngine, _boatEngine;
        private AudioClip _hornSport, _hornBike, _hornAuto, _hornTruck, _hornBoat;
        private AudioClip _sirenClip, _wind;
        private AudioClip _moo, _bark, _bleat, _splash, _busted, _starPickup;

        private string _activeEngineKey = "";
        private const int Rate = 44100;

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
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _sfx = AddSrc(false, 1f);
            _engine = AddSrc(true, 0f);
            _siren = AddSrc(true, 0f);
            _ambience = AddSrc(true, 0.045f);

            BuildAllClips();

            _siren.clip = _sirenClip;
            _ambience.clip = _wind;
            _ambience.Play();
        }

        private AudioSource AddSrc(bool loop, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.volume = vol; s.spatialBlend = 0f;
            return s;
        }

        private float Noise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return ((state & 0xFFFF) / 32768f) - 1f;
        }

        private AudioClip Synth(string name, float duration, System.Action<float[]> fill)
        {
            int len = Mathf.Max(128, Mathf.RoundToInt(duration * Rate));
            var data = new float[len];
            fill(data);
            // Soft limiter + anti-click fade out
            int fade = Mathf.Min(120, len / 10);
            for (int i = 0; i < len; i++)
            {
                float v = data[i];
                if (i >= len - fade) v *= (float)(len - i) / fade;
                data[i] = (float)System.Math.Tanh(v * 1.15f);
            }
            var c = AudioClip.Create(name, len, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        private void BuildAllClips()
        {
            uint rng = 1234567u;

            // Crisp soft UI click
            _click = Synth("Click", 0.045f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    d[i] = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1150f, 520f, t / 0.045f) * t) * Mathf.Exp(-t * 75f) * 0.45f;
                }
            });

            // Warm Rajasthani sunset chord intro
            _intro = Synth("Intro", 1.8f, d =>
            {
                float[] notes = { 261.63f, 329.63f, 392.00f, 523.25f };
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float sum = 0f;
                    for (int n = 0; n < notes.Length; n++)
                    {
                        float st = n * 0.14f;
                        if (t > st)
                        {
                            float lt = t - st;
                            float env = Mathf.Clamp01(lt / 0.03f) * Mathf.Exp(-lt * 2.0f);
                            sum += (Mathf.Sin(2f * Mathf.PI * notes[n] * lt) + 0.3f * Mathf.Sin(4f * Mathf.PI * notes[n] * lt)) * env;
                        }
                    }
                    d[i] = sum * 0.28f;
                }
            });

            // Gravel/tarmac layered footstep (low heel thump + filtered crunch)
            _footstep = Synth("Footstep", 0.11f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float n = Noise(ref rng);
                    lp = Mathf.Lerp(lp, n, 0.22f);
                    float heel = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(135f, 48f, t / 0.11f) * t) * Mathf.Exp(-t * 44f);
                    d[i] = (heel * 0.65f + lp * Mathf.Exp(-t * 28f) * 0.45f) * 0.55f;
                }
            });

            _jump = Synth("Jump", 0.17f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    lp = Mathf.Lerp(lp, Noise(ref rng), 0.12f);
                    d[i] = (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 340f, t / 0.17f) * t) * 0.28f + lp * 0.25f) * Mathf.Sin(Mathf.PI * t / 0.17f);
                }
            });

            _land = Synth("Land", 0.16f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    lp = Mathf.Lerp(lp, Noise(ref rng), 0.18f);
                    float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(115f, 36f, t / 0.16f) * t) * Mathf.Exp(-t * 24f);
                    d[i] = (thud * 0.85f + lp * Mathf.Exp(-t * 22f) * 0.45f) * 0.72f;
                }
            });

            // Heavy solid car door slam
            _door = Synth("Door", 0.18f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    lp = Mathf.Lerp(lp, Noise(ref rng), 0.25f);
                    float latch = Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 58f) * 0.5f;
                    float slam = t > 0.045f ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(125f, 45f, (t - 0.045f) / 0.135f) * (t - 0.045f)) * Mathf.Exp(-(t - 0.045f) * 26f) : 0f;
                    d[i] = (latch + slam * 0.95f + lp * Mathf.Exp(-t * 34f) * 0.3f) * 0.68f;
                }
            });

            // Classic Indian dual-tone car horn
            _horn = Synth("Horn", 0.42f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((0.42f - t) / 0.04f);
                    float f1 = 415f, f2 = 523f;
                    float h = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.45f + Mathf.Sin(4f * Mathf.PI * f1 * t) * 0.22f
                            + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.40f + Mathf.Sin(4f * Mathf.PI * f2 * t) * 0.18f;
                    d[i] = h * env * 0.48f;
                }
            });

            // Meaty punch thwack
            _punch = Synth("Punch", 0.15f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    lp = Mathf.Lerp(lp, Noise(ref rng), 0.35f);
                    float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 52f, t / 0.15f) * t) * Mathf.Exp(-t * 32f);
                    d[i] = (body * 0.95f + lp * Mathf.Exp(-t * 48f) * 0.65f) * 0.78f;
                }
            });

            // Sharp Pistol gunshot (transient crack + low pop + tail)
            _pistol = Synth("Pistol", 0.28f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float n = Noise(ref rng);
                    lp = Mathf.Lerp(lp, n, Mathf.Lerp(0.65f, 0.08f, Mathf.Clamp01(t / 0.12f)));
                    float crack = n * Mathf.Exp(-t * 95f) * 0.95f;
                    float pop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 58f, t / 0.12f) * t) * Mathf.Exp(-t * 34f) * 0.85f;
                    float echo = lp * Mathf.Exp(-t * 14f) * 0.45f;
                    d[i] = (crack + pop + echo) * 0.85f;
                }
            });

            _smg = Synth("SMG", 0.14f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float n = Noise(ref rng);
                    lp = Mathf.Lerp(lp, n, 0.45f);
                    d[i] = (n * Mathf.Exp(-t * 110f) * 0.85f + lp * Mathf.Exp(-t * 28f) * 0.55f + Mathf.Sin(2f * Mathf.PI * 165f * t) * Mathf.Exp(-t * 45f) * 0.7f) * 0.78f;
                }
            });

            _shotgun = Synth("Shotgun", 0.46f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float n = Noise(ref rng);
                    lp = Mathf.Lerp(lp, n, Mathf.Lerp(0.7f, 0.06f, Mathf.Clamp01(t / 0.2f)));
                    float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(145f, 34f, t / 0.35f) * t) * Mathf.Exp(-t * 12f);
                    d[i] = (n * Mathf.Exp(-t * 45f) * 0.95f + lp * Mathf.Exp(-t * 8f) * 0.7f + boom * 0.9f) * 0.95f;
                }
            });

            // Heavy cinematic Explosion
            _explosion = Synth("Explosion", 1.15f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float n = Noise(ref rng);
                    lp = Mathf.Lerp(lp, n, Mathf.Lerp(0.45f, 0.03f, Mathf.Clamp01(t / 0.6f)));
                    float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 22f, t / 0.9f) * t) * Mathf.Exp(-t * 3.8f);
                    d[i] = (n * Mathf.Exp(-t * 18f) * 0.75f + lp * Mathf.Exp(-t * 2.8f) * 0.95f + sub * 1.1f) * 0.98f;
                }
            });

            // Realistic metal crunch + glass shatter car crash
            _crash = Synth("Crash", 0.55f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float n = Noise(ref rng);
                    lp = Mathf.Lerp(lp, n, 0.25f);
                    float glass = (t > 0.03f && t < 0.35f) ? Mathf.Sin(t * 9430f) * n * Mathf.Exp(-(t - 0.03f) * 14f) * 0.45f : 0f;
                    float crunch = lp * Mathf.Exp(-t * 9f) * 0.85f;
                    float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 32f, t / 0.4f) * t) * Mathf.Exp(-t * 11f) * 0.95f;
                    d[i] = (thud + crunch + glass) * 0.88f;
                }
            });

            // Realistic Car V4 idle/rev harmonic rumble
            _carEngine = Synth("CarEng", 0.5f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float baseF = 54f;
                    float saw = Mathf.Repeat(t * baseF, 1f) * 2f - 1f;
                    float fire = Mathf.Sin(2f * Mathf.PI * baseF * 2f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * baseF * t) * 0.65f;
                    lp = Mathf.Lerp(lp, saw * 0.4f + fire + Noise(ref rng) * 0.08f, 0.14f);
                    d[i] = lp * 0.72f;
                }
            });

            // Realistic Bike single-cylinder exhaust thump
            _bikeEngine = Synth("BikeEng", 0.4f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 19f * t)), 3f);
                    float raw = (Mathf.Repeat(t * 88f, 1f) * 2f - 1f) * 0.45f + Mathf.Sin(2f * Mathf.PI * 88f * t) * 0.5f;
                    lp = Mathf.Lerp(lp, raw * (0.45f + pulse * 0.75f) + Noise(ref rng) * 0.08f, 0.18f);
                    d[i] = lp * 0.68f;
                }
            });

            // Vehicle-specific Horns!
            _hornSport = Synth("HornSport", 0.36f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.36f - t) / 0.03f);
                    float s = Mathf.Sin(2f * Mathf.PI * 523f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 659f * t) * 0.42f + Mathf.Sin(2f * Mathf.PI * 1046f * t) * 0.16f;
                    d[i] = s * env * 0.56f;
                }
            });
            _hornBike = Synth("HornBike", 0.24f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Clamp01(t / 0.008f) * Mathf.Clamp01((0.24f - t) / 0.025f);
                    d[i] = (Mathf.Sin(2f * Mathf.PI * 760f * t) * 0.72f + Mathf.Sin(2f * Mathf.PI * 1520f * t) * 0.25f) * env * 0.5f;
                }
            });
            _hornAuto = Synth("HornAuto", 0.42f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    bool beep = (t < 0.14f) || (t > 0.20f && t < 0.38f);
                    float s = beep ? (Mathf.Sin(2f * Mathf.PI * 620f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 840f * t) * 0.35f) : 0f;
                    d[i] = s * 0.52f;
                }
            });
            _hornTruck = Synth("HornTruck", 0.62f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.62f - t) / 0.06f);
                    float s = Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 207f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.25f;
                    d[i] = s * env * 0.62f;
                }
            });
            _hornBoat = Synth("HornBoat", 0.72f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((0.72f - t) / 0.1f);
                    d[i] = (Mathf.Sin(2f * Mathf.PI * 128f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 256f * t) * 0.35f) * env * 0.55f;
                }
            });

            // Vehicle-specific Engines!
            _supercarEngine = Synth("SuperEng", 0.5f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float baseF = 82f;
                    float growl = (Mathf.Repeat(t * baseF, 1f) * 2f - 1f) * 0.48f + Mathf.Sin(2f * Mathf.PI * baseF * 2f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * baseF * 3f * t) * 0.35f;
                    lp = Mathf.Lerp(lp, growl + Noise(ref rng) * 0.12f, 0.22f);
                    d[i] = lp * 0.80f;
                }
            });
            _superbikeEngine = Synth("SuperBikeEng", 0.4f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float whine = Mathf.Sin(2f * Mathf.PI * 195f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 390f * t) * 0.32f + (Mathf.Repeat(t * 195f, 1f) * 2f - 1f) * 0.32f;
                    lp = Mathf.Lerp(lp, whine + Noise(ref rng) * 0.06f, 0.26f);
                    d[i] = lp * 0.65f;
                }
            });
            _autoEngine = Synth("AutoEng", 0.4f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float putt = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 28f * t);
                    float raw = (Mathf.Repeat(t * 112f, 1f) * 2f - 1f) * putt * 0.7f;
                    lp = Mathf.Lerp(lp, raw + Noise(ref rng) * 0.12f, 0.24f);
                    d[i] = lp * 0.62f;
                }
            });
            _tractorEngine = Synth("TractorEng", 0.6f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float chug = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 9f * t)), 2f);
                    float raw = (Mathf.Sin(2f * Mathf.PI * 36f * t) * 0.7f + (Mathf.Repeat(t * 36f, 1f) * 2f - 1f) * 0.45f) * (0.4f + chug * 0.8f);
                    lp = Mathf.Lerp(lp, raw + Noise(ref rng) * 0.10f, 0.10f);
                    d[i] = lp * 0.85f;
                }
            });
            _heliEngine = Synth("HeliEng", 0.5f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float chop = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 10f * t)), 2.5f);
                    lp = Mathf.Lerp(lp, Noise(ref rng) * (0.25f + chop * 1.1f), 0.12f);
                    d[i] = (lp + Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.22f) * 0.82f;
                }
            });
            _planeEngine = Synth("PlaneEng", 0.5f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float hum = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.25f;
                    lp = Mathf.Lerp(lp, hum + Noise(ref rng) * 0.28f, 0.14f);
                    d[i] = lp * 0.72f;
                }
            });
            _boatEngine = Synth("BoatEng", 0.5f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    lp = Mathf.Lerp(lp, Mathf.Sin(2f * Mathf.PI * 66f * t) * 0.6f + Noise(ref rng) * 0.18f, 0.10f);
                    d[i] = lp * 0.68f;
                }
            });

            // Wailing Police Siren
            _sirenClip = Synth("Siren", 1.4f, d =>
            {
                float phase = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float freq = Mathf.Lerp(640f, 1080f, 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 1.4f));
                    phase += 2f * Mathf.PI * freq / Rate;
                    d[i] = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2f) * 0.15f) * 0.25f;
                }
            });

            // Soft open-world breeze
            _wind = Synth("Wind", 2.4f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    lp = Mathf.Lerp(lp, Noise(ref rng), 0.015f);
                    d[i] = lp * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / 2.4f)) * 0.65f;
                }
            });

            // Animal SFX
            _moo = Synth("Moo", 0.9f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Sin(Mathf.PI * t / 0.9f);
                    float f = Mathf.Lerp(135f, 105f, t / 0.9f);
                    d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.45f * Mathf.Sin(4f * Mathf.PI * f * t) + 0.2f * Mathf.Sin(6f * Mathf.PI * f * t)) * env * 0.35f;
                }
            });

            _bark = Synth("Bark", 0.22f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float env = Mathf.Exp(-t * 14f);
                    float f = Mathf.Lerp(420f, 190f, t / 0.22f);
                    d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.7f + Noise(ref rng) * 0.25f) * env * 0.5f;
                }
            });

            _bleat = Synth("Bleat", 0.45f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float vib = 1f + 0.08f * Mathf.Sin(2f * Mathf.PI * 16f * t);
                    float env = Mathf.Sin(Mathf.PI * t / 0.45f);
                    d[i] = (Mathf.Sin(2f * Mathf.PI * 360f * vib * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * 360f * vib * t)) * env * 0.32f;
                }
            });

            _splash = Synth("Splash", 0.34f, d =>
            {
                float lp = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float n = Noise(ref rng);
                    lp = Mathf.Lerp(lp, n, Mathf.Lerp(0.45f, 0.08f, t / 0.34f));
                    d[i] = lp * Mathf.Sin(Mathf.PI * t / 0.34f) * 0.65f;
                }
            });

            _busted = Synth("Busted", 0.85f, d =>
            {
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float f = Mathf.Lerp(320f, 110f, t / 0.85f);
                    d[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.2f) * Mathf.Exp(-t * 2.2f);
                }
            });

            _starPickup = Synth("StarPickup", 0.48f, d =>
            {
                float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    int idx = Mathf.Clamp((int)(t / 0.11f), 0, 3);
                    float lt = t - idx * 0.11f;
                    d[i] = Mathf.Sin(2f * Mathf.PI * freqs[idx] * t) * Mathf.Exp(-lt * 10f) * 0.42f;
                }
            });
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
            if (HindiVoiceManager.Instance != null) HindiVoiceManager.Instance.IsMuted = IsMuted;
        }

        public void PlayClick() => OneShot(_click, 0.50f, Random.Range(0.96f, 1.05f));
        public void PlayIntroChime() => OneShot(_intro, 0.72f, 1f);
        public void PlayFootstep() => OneShot(_footstep, 0.34f, Random.Range(0.90f, 1.12f));
        public void PlayJump() => OneShot(_jump, 0.42f, Random.Range(0.95f, 1.08f));
        public void PlayLand() => OneShot(_land, 0.55f, Random.Range(0.92f, 1.06f));
        public void PlayDoor() => OneShot(_door, 0.65f, 1f);
        public void PlayHorn() => OneShot(_horn, 0.68f, 1f);
        public void PlayHornForKind(HomeTownStory.TownSystem.VehicleKind kind)
        {
            switch (kind)
            {
                case HomeTownStory.TownSystem.VehicleKind.Supercar: OneShot(_hornSport, 0.76f, 1.0f); break;
                case HomeTownStory.TownSystem.VehicleKind.Bike: OneShot(_hornBike, 0.68f, 1.0f); break;
                case HomeTownStory.TownSystem.VehicleKind.Superbike: OneShot(_hornBike, 0.72f, 1.18f); break;
                case HomeTownStory.TownSystem.VehicleKind.AutoRickshaw: OneShot(_hornAuto, 0.74f, 1.0f); break;
                case HomeTownStory.TownSystem.VehicleKind.Tractor: OneShot(_hornTruck, 0.85f, 0.92f); break;
                case HomeTownStory.TownSystem.VehicleKind.Boat: OneShot(_hornBoat, 0.75f, 1.0f); break;
                default: OneShot(_horn, 0.68f, 1f); break;
            }
        }
        public void PlayPunch() => OneShot(_punch, 0.75f, Random.Range(0.90f, 1.10f));
        public void PlayPistol() => OneShot(_pistol, 0.80f, Random.Range(0.94f, 1.06f));
        public void PlaySMG() => OneShot(_smg, 0.70f, Random.Range(0.92f, 1.12f));
        public void PlayShotgun() => OneShot(_shotgun, 0.90f, Random.Range(0.95f, 1.04f));
        public void PlayExplosion() => OneShot(_explosion, 0.95f, Random.Range(0.90f, 1.05f));
        public void PlayCowMoo() => OneShot(_moo, 0.45f, Random.Range(0.92f, 1.08f));
        public void PlayDogBark() => OneShot(_bark, 0.50f, Random.Range(0.90f, 1.15f));
        public void PlayGoatBleat() => OneShot(_bleat, 0.45f, Random.Range(0.95f, 1.15f));
        public void PlaySplash() => OneShot(_splash, 0.55f, Random.Range(0.9f, 1.15f));
        public void PlayBusted() => OneShot(_busted, 0.85f, 1f);
        public void PlayStarPickup() => OneShot(_starPickup, 0.75f, 1f);

        public void PlayCrash(float intensity01)
        {
            OneShot(_crash, Mathf.Lerp(0.35f, 0.95f, Mathf.Clamp01(intensity01)), Random.Range(0.86f, 1.08f));
        }

        public void UpdateSiren(bool active)
        {
            if (_siren == null) return;
            if (active && !IsMuted)
            {
                if (!_siren.isPlaying) _siren.Play();
                _siren.volume = Mathf.MoveTowards(_siren.volume, 0.28f, Time.deltaTime * 2f);
            }
            else
            {
                _siren.volume = Mathf.MoveTowards(_siren.volume, 0f, Time.deltaTime * 3f);
                if (_siren.volume <= 0.005f && _siren.isPlaying) _siren.Stop();
            }
        }

        public void UpdateEngine(bool active, bool isBike, float speedRatio01)
        {
            UpdateEngineForKind(active, isBike ? HomeTownStory.TownSystem.VehicleKind.Bike : HomeTownStory.TownSystem.VehicleKind.Car, speedRatio01);
        }

        public void UpdateEngineForKind(bool active, HomeTownStory.TownSystem.VehicleKind kind, float speedRatio01)
        {
            if (_engine == null) return;
            if (!active)
            {
                _engine.volume = Mathf.MoveTowards(_engine.volume, 0f, Time.deltaTime * 3f);
                if (_engine.volume <= 0.005f && _engine.isPlaying) _engine.Stop();
                return;
            }
            string key = kind.ToString();
            if (_activeEngineKey != key || !_engine.isPlaying)
            {
                _activeEngineKey = key;
                switch (kind)
                {
                    case HomeTownStory.TownSystem.VehicleKind.Supercar: _engine.clip = _supercarEngine; break;
                    case HomeTownStory.TownSystem.VehicleKind.Bike: _engine.clip = _bikeEngine; break;
                    case HomeTownStory.TownSystem.VehicleKind.Superbike: _engine.clip = _superbikeEngine; break;
                    case HomeTownStory.TownSystem.VehicleKind.AutoRickshaw: _engine.clip = _autoEngine; break;
                    case HomeTownStory.TownSystem.VehicleKind.Tractor: _engine.clip = _tractorEngine; break;
                    case HomeTownStory.TownSystem.VehicleKind.Helicopter: _engine.clip = _heliEngine; break;
                    case HomeTownStory.TownSystem.VehicleKind.Plane: _engine.clip = _planeEngine; break;
                    case HomeTownStory.TownSystem.VehicleKind.Boat: _engine.clip = _boatEngine; break;
                    default: _engine.clip = _carEngine; break;
                }
                _engine.Play();
            }
            float minP = kind == HomeTownStory.TownSystem.VehicleKind.Tractor ? 0.68f : kind == HomeTownStory.TownSystem.VehicleKind.Superbike ? 0.86f : 0.76f;
            float maxP = kind == HomeTownStory.TownSystem.VehicleKind.Supercar ? 2.45f : kind == HomeTownStory.TownSystem.VehicleKind.Superbike ? 2.65f : kind == HomeTownStory.TownSystem.VehicleKind.Helicopter ? 1.32f : 1.95f;
            float pitch = Mathf.Lerp(minP, maxP, speedRatio01);
            float vol = Mathf.Lerp(0.18f, 0.46f, speedRatio01);
            _engine.pitch = Mathf.Lerp(_engine.pitch, pitch, Time.deltaTime * 6f);
            _engine.volume = Mathf.Lerp(_engine.volume, vol, Time.deltaTime * 5f);
        }

        private void OneShot(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _sfx == null || IsMuted) return;
            _sfx.pitch = pitch;
            _sfx.PlayOneShot(clip, volume);
        }
    }
}
