using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.NPC
{
    public enum NpcRole
    {
        Shopkeeper = 0,
        Farmer = 1,
        Student = 2,
        OfficeWorker = 3,
        Vendor = 4,
        Driver = 5,
        Doctor = 6,
        Lawyer = 7,
        Judge = 8,
        Police = 9,
        GangMember = 10,
        Villager = 11
    }

    public enum NpcState
    {
        Idle = 0,
        Walk = 1,
        Talk = 2,
        Work = 3,
        Flee = 4,
        Cower = 5,
        Fight = 6,
        CallPolice = 7,
        Injured = 8,
        Recover = 9
    }

    [CreateAssetMenu(menuName = "HomeTown Story/Config/NPC Population", fileName = "NpcConfig")]
    public class NpcConfig : ScriptableObject
    {
        [Header("Population Caps (Section 7)")]
        [Range(4, 30)] public int lowMaxActiveNpcs = 16;
        [Range(8, 40)] public int mediumMaxActiveNpcs = 26;
        [Range(12, 50)] public int highMaxActiveNpcs = 40;
        [Min(20)] public int totalSimulatedCitizens = 48;

        [Header("Spawn & Despawn Ring (m)")]
        public float spawnMinDistance = 42f;
        public float spawnMaxDistance = 125f;
        public float despawnDistance = 165f;

        [Header("Movement & Senses")]
        public float walkSpeed = 1.9f;
        public float rainWalkSpeed = 3.2f;
        public float fleeSpeed = 4.6f;
        [Range(30f, 120f)] public float sightConeDegrees = 60f;
        public float sightRangeMeters = 22f;
        public float hearingRangeMeters = 18f;
        public float memorySeconds = 60f;

        [Header("Anti-Glitch Timers")]
        public float stuckRepathSeconds = 5f;
        public float stuckDespawnSeconds = 15f;
        public float routineTickInterval = 0.5f;

        public int GetMaxActive(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:    return lowMaxActiveNpcs;
                case GraphicsPreset.Medium: return mediumMaxActiveNpcs;
                default:                    return highMaxActiveNpcs;
            }
        }
    }
}
