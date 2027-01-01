using System;
using System.Collections.Generic;
using System.IO;
using HomeTownStory.Character;
using UnityEngine;

namespace HomeTownStory.Core
{
    [Serializable]
    public class SavedTouchButtonOffset
    {
        public string buttonId;
        public float offsetX;
        public float offsetY;
    }

    [Serializable]
    public class GameSaveData
    {
        public int saveVersion = 1;
        public string currentTownId = "";
        public int money = 500;
        public float health = 100f;
        public float armour = 25f;
        public float stamina = 100f;
        public bool hasCompletedCustomization = false;
        public CharacterCustomizationData character = new CharacterCustomizationData();
        public List<string> inventoryItems = new List<string>();
        public List<string> ownedVehicleIds = new List<string>();
        public List<string> visitedTownIds = new List<string>();
        public int graphicsQuality = 1; // 0=Low, 1=Medium, 2=High
        public bool useTiltSteering = false;
        public List<SavedTouchButtonOffset> touchOffsets = new List<SavedTouchButtonOffset>();
        public long lastSavedUnix = 0;
    }

    /// <summary>
    /// Offline JSON autosave persisting player stats, money, inventory,
    /// character customization, graphics tier, and touch layout across towns.
    /// </summary>
    public static class SaveManager
    {
        private const string FileName = "hometown_save.json";
        private static GameSaveData _data;

        public static GameSaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static event Action OnSaved;

        public static GameSaveData Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _data = JsonUtility.FromJson<GameSaveData>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed reading save, creating fresh data: {ex.Message}");
            }

            if (_data == null)
                _data = new GameSaveData();

            if (_data.character == null)
                _data.character = new CharacterCustomizationData();
            if (_data.inventoryItems == null)
                _data.inventoryItems = new List<string>();
            if (_data.ownedVehicleIds == null)
                _data.ownedVehicleIds = new List<string>();
            if (_data.visitedTownIds == null)
                _data.visitedTownIds = new List<string>();
            if (_data.touchOffsets == null)
                _data.touchOffsets = new List<SavedTouchButtonOffset>();

            return _data;
        }

        public static void Save()
        {
            try
            {
                Data.lastSavedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string json = JsonUtility.ToJson(Data, true);
                string tempPath = SavePath + ".tmp";
                File.WriteAllText(tempPath, json);
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tempPath, SavePath);
                OnSaved?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed saving game: {ex.Message}");
            }
        }

        public static void ResetAll()
        {
            _data = new GameSaveData();
            Save();
        }

        public static Vector2 GetTouchOffset(string buttonId)
        {
            foreach (var entry in Data.touchOffsets)
            {
                if (entry.buttonId == buttonId)
                    return new Vector2(entry.offsetX, entry.offsetY);
            }
            return Vector2.zero;
        }

        public static void SetTouchOffset(string buttonId, Vector2 offset)
        {
            foreach (var entry in Data.touchOffsets)
            {
                if (entry.buttonId == buttonId)
                {
                    entry.offsetX = offset.x;
                    entry.offsetY = offset.y;
                    return;
                }
            }
            Data.touchOffsets.Add(new SavedTouchButtonOffset
            {
                buttonId = buttonId,
                offsetX = offset.x,
                offsetY = offset.y
            });
        }
    }
}
