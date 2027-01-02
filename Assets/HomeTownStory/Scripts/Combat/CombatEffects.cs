using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.Combat
{
    /// <summary>
    /// Stylised, non-gore combat effects (tracers, cartoon impact pops, blast rings)
    /// plus cached procedural weapon SFX so zero clips allocate during gunfights.
    /// </summary>
    public class CombatEffects : MonoBehaviour
    {
        public static CombatEffects Instance { get; private set; }

        private static readonly Dictionary<string, AudioClip> ClipCache = new Dictionary<string, AudioClip>(16);
        private static AudioClip _blastClip;
        private static Material _fxMat;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (_fxMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
                _fxMat = new Material(sh) { color = new Color(1f, 0.85f, 0.35f) };
                if (_fxMat.HasProperty("_BaseColor")) _fxMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.35f));
            }
        }

        public static void SpawnTracer(Vector3 start, Vector3 end, Color color, float duration = 0.08f)
        {
            if (Instance == null) return;
            var go = new GameObject("TracerFX");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = 0.045f;
            lr.endWidth = 0.015f;
            lr.sharedMaterial = _fxMat;
            lr.startColor = color;
            lr.endColor = new Color(color.r, color.g, color.b, 0.1f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            Destroy(go, duration);
        }

        public static void SpawnImpactPop(Vector3 pos, Color color, float scale = 0.32f)
        {
            if (Instance == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ImpactPop";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var mr = go.GetComponent<Renderer>();
            mr.sharedMaterial = _fxMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Instance.StartCoroutine(Instance.ShrinkAndDestroy(go, 0.18f, scale * 1.45f));
        }

        public static void SpawnBlastSphere(Vector3 pos, float radius, Color color)
        {
            if (Instance == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BlastFX";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.6f;
            var mr = go.GetComponent<Renderer>();
            mr.sharedMaterial = _fxMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Instance.StartCoroutine(Instance.ExpandAndDestroy(go, 0.34f, radius * 1.1f));
        }

        private IEnumerator ShrinkAndDestroy(GameObject go, float duration, float peakScale)
        {
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                float u = t / duration;
                float s = u < 0.35f ? Mathf.Lerp(0.1f, peakScale, u / 0.35f) : Mathf.Lerp(peakScale, 0.01f, (u - 0.35f) / 0.65f);
                go.transform.localScale = Vector3.one * s;
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private IEnumerator ExpandAndDestroy(GameObject go, float duration, float maxScale)
        {
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                float u = t / duration;
                float s = Mathf.Lerp(0.8f, maxScale, 1f - (1f - u) * (1f - u));
                go.transform.localScale = Vector3.one * s;
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        public static void PlayWeaponSound(WeaponDefinition w, Vector3 pos)
        {
            if (w == null || AudioManager.Instance == null) return;
            AudioClip clip = w.customFireClip;
            if (clip == null)
            {
                if (!ClipCache.TryGetValue(w.weaponId, out clip))
                {
                    clip = BuildGunshotSynth(w.weaponId, w.soundFrequencyHz, w.soundDuration, w.kind == WeaponKind.Melee);
                    ClipCache[w.weaponId] = clip;
                }
            }
            AudioManager.Instance.PlayOneShot3D(clip, pos, w.isSilent ? 0.38f : 0.92f, Random.Range(0.95f, 1.05f));
        }

        public static void PlayBlastSound(Vector3 pos)
        {
            if (AudioManager.Instance == null) return;
            if (_blastClip == null) _blastClip = BuildGunshotSynth("blast_boom", 68f, 0.55f, false);
            AudioManager.Instance.PlayOneShot3D(_blastClip, pos, 1.0f, Random.Range(0.9f, 1.08f));
        }

        private static AudioClip BuildGunshotSynth(string name, float freqHz, float duration, bool isWhoosh)
        {
            int sr = 16000;
            int samples = Mathf.Max(800, Mathf.RoundToInt(sr * duration));
            var data = new float[samples];
            var rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)samples;
                float env = isWhoosh ? Mathf.Sin(u * Mathf.PI) : Mathf.Exp(-u * 6.5f);
                float tone = Mathf.Sin(2f * Mathf.PI * freqHz * t * (1f - u * 0.45f));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = (tone * (isWhoosh ? 0.25f : 0.48f) + noise * (isWhoosh ? 0.35f : 0.52f)) * env * 0.65f;
            }
            var clip = AudioClip.Create($"SFX_{name}", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
