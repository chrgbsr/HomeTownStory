using UnityEngine;

namespace HomeTownStory.Police
{
    [CreateAssetMenu(menuName = "HomeTown Story/Config/Wanted & Police", fileName = "WantedConfig")]
    public class WantedConfig : ScriptableObject
    {
        [Header("Escape Timers per Star (20-90s, Section 9)")]
        public float[] escapeSecondsByStar = { 0f, 20f, 35f, 50f, 70f, 90f };
        public float[] searchRadiusByStar = { 0f, 65f, 95f, 130f, 175f, 220f };

        [Header("Max Responders per Star")]
        public int[] maxUnitsByStar = { 0, 1, 3, 4, 5, 6 };

        [Header("Unit Tuning")]
        public float constableSpeed = 4.6f;
        public float armedUnitSpeed = 6.2f;
        public float arrestDistanceMeters = 2.4f;
        public float lathiDamage = 10f;
        public float bulletDamage = 12f;
        public float unitAttackCooldown = 1.15f;
        public float lineOfSightDistance = 52f;
        public float spawnMinDist = 28f;
        public float spawnMaxDist = 62f;

        [Header("Fictional FIR Fines & Bail")]
        public int[] baseFineByStar = { 0, 300, 750, 1500, 3000, 5000 };
        public int[] baseBailByStar = { 0, 500, 1200, 2500, 5000, 8500 };

        [Header("Lawyer Fees (Section 9)")]
        public int cheapLawyerFee = 250;
        public int normalLawyerFee = 800;
        public int expertLawyerFee = 2000;

        public float GetEscapeSeconds(int stars) => escapeSecondsByStar[Mathf.Clamp(stars, 0, escapeSecondsByStar.Length - 1)];
        public float GetSearchRadius(int stars) => searchRadiusByStar[Mathf.Clamp(stars, 0, searchRadiusByStar.Length - 1)];
        public int GetMaxUnits(int stars) => maxUnitsByStar[Mathf.Clamp(stars, 0, maxUnitsByStar.Length - 1)];
        public int GetFine(int stars) => baseFineByStar[Mathf.Clamp(stars, 0, baseFineByStar.Length - 1)];
        public int GetBail(int stars) => baseBailByStar[Mathf.Clamp(stars, 0, baseBailByStar.Length - 1)];

        public static string GetResponseLabel(int stars)
        {
            switch (stars)
            {
                case 1:  return "CONSTABLE • FINE OFFERED";
                case 2:  return "BIKES & JEEPS CHASE";
                case 3:  return "ROADBLOCKS • ARMED POLICE";
                case 4:  return "SPIKE STRIPS • VANS";
                case 5:  return "HELICOPTER • SPECIAL FORCE";
                default: return string.Empty;
            }
        }
    }
}
