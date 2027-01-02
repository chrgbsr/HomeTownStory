using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using HomeTownStory.Missions;
using HomeTownStory.World;

namespace HomeTownStory.Core
{
    [Serializable]
    public class GameSaveData
    {
        public int saveVersion = 1;
        public string savedAtIso = string.Empty;
        public string regionId = string.Empty;
        public Vector3 playerPosition;
        public float playerYaw;
        public int money = 5000;
        public int respect = 0;
        public int activeMissionIndex = 0;
        public List<string> completedMissionIds = new List<string>();
        public float timeHour24 = 9.0f;
        public int weatherType = 0;
        public int graphicsPreset = (int)GraphicsPreset.Auto;
        public string fogMaskBase64 = string.Empty;
    }

    /// <summary>
    /// Section 14 Save System: 3 slots, versioned JSON, writes to a .tmp file then renames,
    /// keeping one .bak backup so crashes/power-loss during autosave never corrupt progress.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }
        public const int MaxSlots = 3;

        [SerializeField] private Transform playerTransform;
        public int CurrentSlot { get; private set; } = 0;

        public void Configure(Transform player) => playerTransform = player;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private string GetSlotPath(int slot) => Path.Combine(Application.persistentDataPath, $"hts_save_slot{Mathf.Clamp(slot, 0, MaxSlots - 1)}.json");

        public bool SaveSlot(int slot)
        {
            CurrentSlot = Mathf.Clamp(slot, 0, MaxSlots - 1);
            string path = GetSlotPath(CurrentSlot);
            string tmpPath = path + ".tmp";
            string bakPath = path + ".bak";

            try
            {
                var data = GatherCurrentState();
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(tmpPath, json);

                if (File.Exists(path))
                {
                    if (File.Exists(bakPath)) File.Delete(bakPath);
                    File.Move(path, bakPath);
                }
                File.Move(tmpPath, path);

                EventBus.Publish(new SaveCompletedEvent(CurrentSlot, true, $"Saved Slot {CurrentSlot + 1}"));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Save failed on slot {CurrentSlot}: {ex.Message}");
                if (File.Exists(tmpPath)) { try { File.Delete(tmpPath); } catch { } }
                EventBus.Publish(new SaveCompletedEvent(CurrentSlot, false, "Save failed"));
                return false;
            }
        }

        public bool LoadSlot(int slot)
        {
            CurrentSlot = Mathf.Clamp(slot, 0, MaxSlots - 1);
            string path = GetSlotPath(CurrentSlot);
            string bakPath = path + ".bak";

            string chosen = File.Exists(path) ? path : (File.Exists(bakPath) ? bakPath : null);
            if (string.IsNullOrEmpty(chosen))
            {
                EventBus.Publish(new SaveCompletedEvent(CurrentSlot, false, $"Slot {CurrentSlot + 1} empty"));
                return false;
            }

            try
            {
                string json = File.ReadAllText(chosen);
                var data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null) return false;
                ApplyState(data);
                EventBus.Publish(new SaveCompletedEvent(CurrentSlot, true, $"Loaded Slot {CurrentSlot + 1}"));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Load failed on slot {CurrentSlot}: {ex.Message}");
                EventBus.Publish(new SaveCompletedEvent(CurrentSlot, false, "Load failed"));
                return false;
            }
        }

        public void Autosave() => SaveSlot(CurrentSlot);

        private GameSaveData GatherCurrentState()
        {
            var data = new GameSaveData
            {
                saveVersion = 1,
                savedAtIso = DateTime.UtcNow.ToString("o")
            };

            if (WorldChunkStreamer.Instance != null)
            {
                if (WorldChunkStreamer.Instance.ActiveRegion != null)
                    data.regionId = WorldChunkStreamer.Instance.ActiveRegion.regionId;
                if (WorldChunkStreamer.Instance.FogOfWar != null)
                {
                    var bytes = WorldChunkStreamer.Instance.FogOfWar.ExportMaskCopy();
                    if (bytes != null && bytes.Length > 0)
                        data.fogMaskBase64 = Convert.ToBase64String(bytes);
                }
            }

            if (playerTransform != null)
            {
                Transform rootActor = playerTransform.parent != null ? playerTransform.root : playerTransform;
                data.playerPosition = rootActor.position;
                data.playerYaw = rootActor.eulerAngles.y;
            }

            if (PlayerWallet.Instance != null) data.money = PlayerWallet.Instance.Balance;
            if (TimeManager.Instance != null) data.timeHour24 = TimeManager.Instance.Hour24;
            if (WeatherManager.Instance != null) data.weatherType = (int)WeatherManager.Instance.CurrentWeather;
            if (QualityAndPerformanceManager.Instance != null) data.graphicsPreset = (int)QualityAndPerformanceManager.Instance.CurrentPreset;

            if (MissionManager.Instance != null)
            {
                data.respect = MissionManager.Instance.Respect;
                data.activeMissionIndex = MissionManager.Instance.CurrentMissionIndex;
                data.completedMissionIds = new List<string>(MissionManager.Instance.CompletedMissionIds);
            }

            return data;
        }

        private void ApplyState(GameSaveData data)
        {
            if (playerTransform != null)
            {
                var cc = playerTransform.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerTransform.position = data.playerPosition;
                playerTransform.rotation = Quaternion.Euler(0f, data.playerYaw, 0f);
                if (cc != null) cc.enabled = true;
            }

            PlayerWallet.Instance?.SetBalance(data.money);
            TimeManager.Instance?.SetHour(data.timeHour24);
            WeatherManager.Instance?.SetWeather((WeatherType)Mathf.Clamp(data.weatherType, 0, 4));
            QualityAndPerformanceManager.Instance?.ApplyPreset((GraphicsPreset)Mathf.Clamp(data.graphicsPreset, 0, 3));

            if (!string.IsNullOrEmpty(data.fogMaskBase64) && WorldChunkStreamer.Instance?.FogOfWar != null)
            {
                try
                {
                    byte[] mask = Convert.FromBase64String(data.fogMaskBase64);
                    WorldChunkStreamer.Instance.FogOfWar.ImportMask(mask);
                }
                catch { }
            }

            MissionManager.Instance?.RestoreProgress(data.activeMissionIndex, data.completedMissionIds, data.respect);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
