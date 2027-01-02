using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.Player;

namespace HomeTownStory.Missions
{
    [Serializable]
    public struct CutsceneShot
    {
        public string speaker;
        [TextArea(1, 3)] public string subtitle;
        public Vector3 cameraStartPos;
        public Vector3 cameraEndPos;
        public Vector3 lookTarget;
        [Min(1f)] public float durationSeconds;
        public AudioClip optionalVoiceClip;
    }

    /// <summary>
    /// Lightweight letterbox cutscene controller (Section 11):
    /// dolly camera rails, single-channel subtitles, Skip button, and guaranteed safe restore.
    /// Zero dependency on external Timeline/Cinemachine packages.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        public static CutscenePlayer Instance { get; private set; }

        [SerializeField] private GameObject letterboxOverlay;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;

        public bool IsPlaying { get; private set; }

        private Coroutine _activeRoutine;
        private Action _onCompleteCallback;

        public void Configure(GameObject overlay, Camera cam, ThirdPersonCamera tpc)
        {
            letterboxOverlay = overlay;
            mainCamera = cam;
            thirdPersonCamera = tpc;
            if (overlay != null) overlay.SetActive(false);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void PlayShots(IReadOnlyList<CutsceneShot> shots, Action onComplete)
        {
            if (shots == null || shots.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _onCompleteCallback = onComplete;
            if (mainCamera == null) mainCamera = Camera.main;
            if (thirdPersonCamera == null && mainCamera != null) thirdPersonCamera = mainCamera.GetComponent<ThirdPersonCamera>();

            IsPlaying = true;
            InputManager.Instance?.ResetAllInputs();
            if (thirdPersonCamera != null) thirdPersonCamera.enabled = false;
            if (letterboxOverlay != null) letterboxOverlay.SetActive(true);
            _activeRoutine = StartCoroutine(RunShots(shots));
        }

        public void Skip()
        {
            if (!IsPlaying) return;
            FinishCutscene();
        }

        private IEnumerator RunShots(IReadOnlyList<CutsceneShot> shots)
        {
            for (int i = 0; i < shots.Count; i++)
            {
                var s = shots[i];
                float dur = Mathf.Max(1.0f, s.durationSeconds);
                if (!string.IsNullOrEmpty(s.subtitle))
                    AudioManager.Instance?.PlayInteractionDialogue(s.speaker, s.subtitle, s.optionalVoiceClip);

                float t = 0f;
                while (t < dur)
                {
                    t += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float smooth = u * u * (3f - 2f * u);
                    if (mainCamera != null)
                    {
                        mainCamera.transform.position = Vector3.Lerp(s.cameraStartPos, s.cameraEndPos, smooth);
                        mainCamera.transform.LookAt(s.lookTarget);
                    }
                    yield return null;
                }
            }
            FinishCutscene();
        }

        private void FinishCutscene()
        {
            if (_activeRoutine != null) { StopCoroutine(_activeRoutine); _activeRoutine = null; }
            IsPlaying = false;
            if (letterboxOverlay != null) letterboxOverlay.SetActive(false);
            if (thirdPersonCamera != null) thirdPersonCamera.enabled = true;
            AudioManager.Instance?.StopDialogue();
            InputManager.Instance?.ResetAllInputs();

            var cb = _onCompleteCallback;
            _onCompleteCallback = null;
            cb?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
