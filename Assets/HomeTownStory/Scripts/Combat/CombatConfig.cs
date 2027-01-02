using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.Combat
{
    [CreateAssetMenu(menuName = "HomeTown Story/Config/Combat Config", fileName = "CombatConfig")]
    public class CombatConfig : ScriptableObject
    {
        [Header("Default Roster (Section 6)")]
        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();

        [Header("Aim Assist & Raycast")]
        public bool enableAimAssist = true;
        [Range(1f, 14f)] public float aimAssistMaxAngleDegrees = 6.5f;
        [Min(5f)] public float aimAssistMaxDistance = 48f;
        public LayerMask hitMask = ~0;

        [Header("FX Budgets (Stylised, Zero Gore)")]
        [Min(4)] public int tracerLifetimeMs = 90;
        [Min(4)] public int maxImpactFxPerSecond = 16;
        public Color impactSparkColor = new Color(1.0f, 0.84f, 0.30f);
        public Color blastColor = new Color(1.0f, 0.48f, 0.12f);
        public Color petrolFireColor = new Color(1.0f, 0.36f, 0.08f);
    }
}
