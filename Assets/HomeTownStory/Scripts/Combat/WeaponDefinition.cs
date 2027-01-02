using UnityEngine;

namespace HomeTownStory.Combat
{
    public enum WeaponKind
    {
        Melee = 0,
        HitscanGun = 1,
        Shotgun = 2,
        RocketLauncher = 3,
        Grenade = 4,
        PetrolBomb = 5
    }

    /// <summary>
    /// ScriptableObject defining every tunable stat for a weapon (Master Prompt Section 6).
    /// Zero hard-coded weapon stats inside combat logic.
    /// </summary>
    [CreateAssetMenu(menuName = "HomeTown Story/Combat/Weapon Definition", fileName = "Weapon_New")]
    public class WeaponDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string weaponId = "pistol";
        public string displayName = "Pistol";
        public WeaponKind kind = WeaponKind.HitscanGun;
        public bool automatic = false;
        public bool isSilent = false;
        public bool causesKnockdown = false;

        [Header("Damage & Range (Section 6)")]
        [Min(1f)] public float damage = 25f;
        [Min(0.5f)] public float rangeMeters = 40f;
        [Range(1, 12)] public int pelletsPerShot = 1;
        [Range(0f, 12f)] public float spreadDegrees = 1.4f;
        [Min(0f)] public float areaBlastRadius = 0f;
        [Min(0f)] public float headshotMultiplier = 2.5f;

        [Header("Timing & Ammo")]
        [Min(0.05f)] public float fireCooldownSeconds = 0.24f;
        [Min(0)] public int magazineSize = 12;
        [Min(0)] public int startingReserveAmmo = 60;
        [Min(0.2f)] public float reloadSeconds = 1.25f;
        [Min(1f)] public float projectileSpeed = 36f;
        [Min(0.5f)] public float throwFuseSeconds = 2.3f;

        [Header("Feel & Visuals")]
        public float recoilPitchDegrees = 1.4f;
        public float recoilYawDegrees = 0.5f;
        public float aimFovOverride = 42f;
        public float scopeSwayAmount = 0f;
        public Color meshColor = new Color(0.22f, 0.24f, 0.28f);
        public Vector3 meshScale = new Vector3(0.09f, 0.14f, 0.36f);

        [Header("Audio")]
        public float soundFrequencyHz = 180f;
        public float soundDuration = 0.14f;
        public float noiseRadiusMeters = 45f;
        public AudioClip customFireClip;
        public AudioClip customReloadClip;
    }
}
