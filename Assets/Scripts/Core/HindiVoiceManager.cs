using UnityEngine;

namespace HomeTownStory.Core
{
    public enum VoicePersona
    {
        VillagerMale,
        VillagerFemale,
        Police,
        Boss,
        Zombie
    }

    /// <summary>
    /// Gender-aware Realistic Hindi Voice Engine:
    /// 1. FIRST checks for real recorded / AI-generated Hindi audio clips inside:
    ///    - Assets/Resources/Voices/Male/
    ///    - Assets/Resources/Voices/Female/
    ///    - Assets/Resources/Voices/Police/
    ///    - Assets/Resources/Voices/Boss/
    ///    - Assets/Resources/Voices/Zombie/
    ///    Drop any .mp3 / .wav / .ogg clips there and the game plays them automatically!
    /// 2. If no recorded clips exist yet on the device, falls back cleanly to Android's
    ///    native hi-IN neural voice (when installed) matched strictly to speaker gender.
    /// </summary>
    public class HindiVoiceManager : MonoBehaviour
    {
        public static HindiVoiceManager Instance { get; private set; }
        public bool IsMuted { get; set; }

        private AudioSource _voiceSrc;
        private AudioClip[] _maleClips;
        private AudioClip[] _femaleClips;
        private AudioClip[] _policeClips;
        private AudioClip[] _bossClips;
        private AudioClip[] _zombieClips;
        private float _lastSpeakTime = -10f;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _tts;
        private bool _initialized;

        private class TTSInitListener : AndroidJavaProxy
        {
            private readonly HindiVoiceManager _owner;
            public TTSInitListener(HindiVoiceManager owner) : base("android.speech.tts.TextToSpeech$OnInitListener") => _owner = owner;
            public void onInit(int status) { if (status == 0) _owner.OnTTSReady(); }
        }
#endif

        public static HindiVoiceManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("HindiVoiceManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<HindiVoiceManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _voiceSrc = gameObject.AddComponent<AudioSource>();
            _voiceSrc.playOnAwake = false;
            _voiceSrc.spatialBlend = 0f;

            // Load real voice-actor / ElevenLabs / Sarvam AI Hindi clips if present
            _maleClips   = Resources.LoadAll<AudioClip>("Voices/Male");
            _femaleClips = Resources.LoadAll<AudioClip>("Voices/Female");
            _policeClips = Resources.LoadAll<AudioClip>("Voices/Police");
            _bossClips   = Resources.LoadAll<AudioClip>("Voices/Boss");
            _zombieClips = Resources.LoadAll<AudioClip>("Voices/Zombie");

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = up.GetStatic<AndroidJavaObject>("currentActivity");
                    _tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new TTSInitListener(this));
                }
            }
            catch (System.Exception ex) { Debug.LogWarning($"[HindiVoice] Init skipped: {ex.Message}"); }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void OnTTSReady()
        {
            try
            {
                using (var locale = new AndroidJavaObject("java.util.Locale", "hi", "IN"))
                {
                    _initialized = _tts.Call<int>("setLanguage", locale) >= 0;
                }
            }
            catch { }
        }
#endif

        public void Speak(string hindiLine, VoicePersona persona, bool forceInterrupt = false)
        {
            if (IsMuted) return;
            if (!forceInterrupt && Time.unscaledTime - _lastSpeakTime < 2.3f) return;
            _lastSpeakTime = Time.unscaledTime;

            // 1. Prefer real recorded / AI-generated voice clips by gender & role!
            AudioClip[] pool = persona == VoicePersona.VillagerFemale ? _femaleClips :
                               persona == VoicePersona.Police         ? _policeClips :
                               persona == VoicePersona.Boss           ? _bossClips   :
                               persona == VoicePersona.Zombie         ? _zombieClips :
                                                                        _maleClips;
            if (pool != null && pool.Length > 0 && _voiceSrc != null)
            {
                if (forceInterrupt) _voiceSrc.Stop();
                _voiceSrc.pitch = 1f;
                _voiceSrc.PlayOneShot(pool[Random.Range(0, pool.Length)], 0.92f);
                return;
            }

            // 2. Fallback to Android hi-IN voice tuned by gender (no silent text bubbles!)
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts != null && _initialized && !string.IsNullOrWhiteSpace(hindiLine))
            {
                float pitch = 1.0f;
                float rate = 1.0f;
                switch (persona)
                {
                    case VoicePersona.VillagerMale:   pitch = Random.Range(0.84f, 0.98f); rate = 1.0f; break;
                    case VoicePersona.VillagerFemale: pitch = Random.Range(1.24f, 1.38f); rate = 1.03f; break;
                    case VoicePersona.Police:         pitch = 0.80f; rate = 1.06f; break;
                    case VoicePersona.Boss:           pitch = 0.70f; rate = 0.88f; break;
                    case VoicePersona.Zombie:         pitch = 0.60f; rate = 0.72f; break;
                }
                try
                {
                    _tts.Call<int>("setPitch", pitch);
                    _tts.Call<int>("setSpeechRate", rate);
                    _tts.Call<int>("speak", hindiLine, forceInterrupt ? 0 : 1, null, "hts_v");
                }
                catch { }
            }
#else
            Debug.Log($"[HindiVoice/{persona}] {hindiLine}");
#endif
        }

        private void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { if (_tts != null) { _tts.Call<int>("stop"); _tts.Call("shutdown"); _tts.Dispose(); _tts = null; } } catch { }
#endif
        }
    }
}
