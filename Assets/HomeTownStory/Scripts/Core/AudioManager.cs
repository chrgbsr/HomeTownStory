using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.Core
{
    /// <summary>
    /// Audio manager with pooled 3D SFX sources and a STRICT SINGLE-CHANNEL
    /// interaction-only voice channel so dialogue lines NEVER talk over each other.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioConfig config;
        private AudioSource _voiceSource;
        private readonly Queue<AudioSource> _sfxPool = new Queue<AudioSource>();
        private Coroutine _subtitleRoutine;

        public float MasterVolume => config != null ? config.masterVolume : 1f;
        public float VoiceVolume => config != null ? config.voiceVolume : 1f;
        public float SfxVolume => config != null ? config.sfxVolume : 0.85f;
        public bool IsVoicePlaying => _voiceSource != null && _voiceSource.isPlaying;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (config == null)
                config = ScriptableObject.CreateInstance<AudioConfig>();

            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;

            for (int i = 0; i < config.sfxPoolSize; i++)
            {
                var go = new GameObject($"SFX_Source_{i}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.maxDistance = 35f;
                _sfxPool.Enqueue(src);
            }
        }

        public void SetMasterVolume(float value)
        {
            if (config == null) return;
            config.masterVolume = Mathf.Clamp01(value);
            AudioListener.volume = config.masterVolume;
        }

        public void PlayOneShot3D(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (clip == null || _sfxPool.Count == 0) return;
            var src = _sfxPool.Dequeue();
            src.transform.position = position;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume * config.sfxVolume);
            src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            src.Play();
            StartCoroutine(ReturnSfxWhenDone(src, clip.length / src.pitch + 0.05f));
        }

        private IEnumerator ReturnSfxWhenDone(AudioSource src, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (src != null)
            {
                src.Stop();
                src.clip = null;
                _sfxPool.Enqueue(src);
            }
        }

        /// <summary>
        /// Interaction-only voice playback. Cancels any prior voice cleanly
        /// so two TTS/voice lines can NEVER overlap.
        /// </summary>
        public void PlayInteractionDialogue(string speaker, string subtitle, AudioClip clip)
        {
            StopDialogue();

            float displaySeconds = config.fallbackSubtitleDuration;
            if (clip != null)
            {
                _voiceSource.clip = clip;
                _voiceSource.volume = config.voiceVolume * config.masterVolume;
                _voiceSource.Play();
                displaySeconds = clip.length + config.subtitleHoldAfterClip;
            }

            EventBus.Publish(new DialogueSubtitleEvent(true, speaker, subtitle));
            _subtitleRoutine = StartCoroutine(HideSubtitleAfter(displaySeconds));
        }

        public void StopDialogue()
        {
            if (_subtitleRoutine != null)
            {
                StopCoroutine(_subtitleRoutine);
                _subtitleRoutine = null;
            }
            if (_voiceSource != null && _voiceSource.isPlaying)
                _voiceSource.Stop();
            EventBus.Publish(new DialogueSubtitleEvent(false, string.Empty, string.Empty));
        }

        private IEnumerator HideSubtitleAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, seconds));
            EventBus.Publish(new DialogueSubtitleEvent(false, string.Empty, string.Empty));
            _subtitleRoutine = null;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
