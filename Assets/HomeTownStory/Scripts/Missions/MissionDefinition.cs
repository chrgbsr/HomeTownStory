using System;
using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.World;

namespace HomeTownStory.Missions
{
    [Serializable]
    public struct MissionObjective
    {
        public string instruction;
        public Vector3 worldPosition;
        [Min(2f)] public float triggerRadiusMeters;
        public bool forceWeatherOnStart;
        public WeatherType forcedWeather;
        public int triggerWantedStars;
    }

    /// <summary>
    /// Section 10 data-driven mission definition (giver, objectives, checkpoints,
    /// fail limit before skip, rewards, intro & outro cutscenes).
    /// </summary>
    [CreateAssetMenu(menuName = "HomeTown Story/Missions/Mission Definition", fileName = "Mission_New")]
    public class MissionDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string missionId = "m1_shop_opening";
        public string title = "Shop Opening";
        public string giverName = "Veer";
        [TextArea(1, 3)] public string summary = "Open Shreenath Tech Hub and run your first delivery.";

        [Header("Objectives & Rules")]
        public List<MissionObjective> objectives = new List<MissionObjective>();
        [Min(0f)] public float timeLimitSeconds = 0f;
        [Range(1, 5)] public int failLimitBeforeSkip = 3;

        [Header("Rewards")]
        public int rewardMoney = 1200;
        public int rewardRespect = 10;

        [Header("Cutscenes")]
        public List<CutsceneShot> introShots = new List<CutsceneShot>();
        public List<CutsceneShot> outroShots = new List<CutsceneShot>();
    }
}
