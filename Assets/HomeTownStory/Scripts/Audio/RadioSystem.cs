using UnityEngine;

namespace HomeTownStory.Audio
{
    public enum RadioStation
    {
        Off = 0,
        Folk = 1,
        DevotionalNeutral = 2,
        Pop = 3,
        RetroSynth = 4,
        NewsComedy = 5
    }

    /// <summary>
    /// Section 14 Original Radio System with 5 stations (synthesized placeholder loops
    /// + optional custom CC0/original AudioClip slots). Zero copyrighted music.
    /// </summary>
    public class RadioSystem : MonoBehaviour
    {
        public static RadioSystem Instance { get; private set; }

        [Header("Optional Custom Tracks (CC0 / Original Only)")]
        [SerializeField] private AudioClip folkClip;
        [SerializeField] private AudioClip devotionalClip;
        [SerializeField] private AudioClip popClip;
        [SerializeField] private AudioClip retroClip;
        [SerializeField] private AudioClip newsComedyClip;

        public RadioStation CurrentStation { get; private set; } = RadioStation.Off;

        private AudioSource _source;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.24f;
        }

        public string CycleStation()
        {
            int next = ((int)CurrentStation + 1) % 6;
            SetStation((RadioStation)next);
            return GetStationLabel(CurrentStation);
        }

        public void SetStation(RadioStation station)
        {
            CurrentStation = station;
            if (station == RadioStation.Off)
            {
                _source.Stop();
                _source.clip = null;
                return;
            }

            AudioClip clip = GetCustomClip(station);
            if (clip == null) clip = BuildProceduralLoop(station);
            _source.clip = clip;
            _source.Play();
        }

        private AudioClip GetCustomClip(RadioStation s)
        {
            switch (s)
            {
                case RadioStation.Folk:              return folkClip;
                case RadioStation.DevotionalNeutral: return devotionalClip;
                case RadioStation.Pop:               return popClip;
                case RadioStation.RetroSynth:        return retroClip;
                case RadioStation.NewsComedy:        return newsComedyClip;
                default:                             return null;
            }
        }

        public static string GetStationLabel(RadioStation s)
        {
            switch (s)
            {
                case RadioStation.Folk:              return "RADIO: FOLK 91.2";
                case RadioStation.DevotionalNeutral: return "RADIO: SHANTI 94.6";
                case RadioStation.Pop:               return "RADIO: DESI POP 98.4";
                case RadioStation.RetroSynth:        return "RADIO: RETRO 102.0";
                case RadioStation.NewsComedy:        return "RADIO: BAKCHODI NEWS";
                default:                             return "RADIO: OFF";
            }
        }

        private static AudioClip BuildProceduralLoop(RadioStation s)
        {
            int sr = 16000;
            int len = sr * 4;
            var data = new float[len];
            float[] notes;
            switch (s)
            {
                case RadioStation.Folk:              notes = new[] { 220f, 261.6f, 293.6f, 329.6f }; break;
                case RadioStation.DevotionalNeutral: notes = new[] { 196f, 246.9f, 293.6f, 246.9f }; break;
                case RadioStation.Pop:               notes = new[] { 261.6f, 329.6f, 392f, 349.2f }; break;
                case RadioStation.RetroSynth:        notes = new[] { 146.8f, 220f, 261.6f, 196f }; break;
                default:                             notes = new[] { 300f, 330f, 280f, 350f }; break;
            }

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float beat = (t * 2f) % 4f;
                float f = notes[Mathf.Clamp(Mathf.FloorToInt(beat), 0, notes.Length - 1)];
                float env = Mathf.Exp(-(beat - Mathf.Floor(beat)) * 3.8f);
                data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.22f;
            }
            var clip = AudioClip.Create($"Radio_{s}", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
