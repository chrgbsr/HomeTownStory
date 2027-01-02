using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Missions;
using HomeTownStory.Police;
using HomeTownStory.Vehicles;
using HomeTownStory.World;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Section 15 lightweight Debug Overlay (FPS, chunks, memory, teleport, spawn, wanted, mission jump).
    /// Drawn with zero Canvas overhead when toggled open; costs almost nothing when hidden.
    /// </summary>
    public class DebugOverlayMenu : MonoBehaviour
    {
        public static DebugOverlayMenu Instance { get; private set; }

        [SerializeField] private bool showOverlay;
        [SerializeField] private Transform playerTransform;

        private float _fpsSmooth = 60f;
        private float _sampleTimer;
        private string _cachedLine = string.Empty;

        public void Configure(Transform player) => playerTransform = player;
        public void ToggleOverlay() => showOverlay = !showOverlay;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f) _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / dt, 0.08f);

            if (!showOverlay) return;
            _sampleTimer += dt;
            if (_sampleTimer >= 0.25f)
            {
                _sampleTimer = 0f;
                int chunks = WorldChunkStreamer.Instance != null ? WorldChunkStreamer.Instance.LoadedChunkCount : 0;
                int stars = WantedManager.Instance != null ? WantedManager.Instance.Stars : 0;
                int mIdx = MissionManager.Instance != null ? MissionManager.Instance.CurrentMissionIndex + 1 : 0;
                long memMb = System.GC.GetTotalMemory(false) / (1024 * 1024);
                _cachedLine = $"FPS: {_fpsSmooth:0} ({(1000f / Mathf.Max(1f, _fpsSmooth)):0.0} ms)  |  Chunks: {chunks}  |  GC Mem: {memMb} MB  |  ★ {stars}  |  M#{mIdx}";
            }
        }

        private void OnGUI()
        {
            if (GUI.Button(new Rect(10, Screen.height - 46, 66, 36), showOverlay ? "DBG X" : "DBG"))
                showOverlay = !showOverlay;

            if (!showOverlay) return;

            GUI.Box(new Rect(10, 10, 560, 118), "HomeTown Story — Debug & QA");
            GUI.Label(new Rect(22, 34, 536, 24), _cachedLine);

            if (GUI.Button(new Rect(22, 66, 100, 38), "SPAWN GT"))
                VehicleFleetManager.Instance?.SpawnNearPlayer("supercar", playerTransform, 6f);
            if (GUI.Button(new Rect(128, 66, 100, 38), "HELI"))
                VehicleFleetManager.Instance?.SpawnNearPlayer("helicopter", playerTransform, 9f);
            if (GUI.Button(new Rect(234, 66, 100, 38), "+1 STAR"))
                WantedManager.Instance?.AddStars(1);
            if (GUI.Button(new Rect(340, 66, 100, 38), "CLEAR ★"))
                WantedManager.Instance?.ClearWanted();
            if (GUI.Button(new Rect(446, 66, 110, 38), "NEXT MISSION"))
                MissionManager.Instance?.SkipActiveMission();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
