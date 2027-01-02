using UnityEngine;

namespace HomeTownStory.Core
{
    public enum GraphicsPreset
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Auto = 3
    }

    [CreateAssetMenu(menuName = "HomeTown Story/Config/Game Settings", fileName = "GameSettingsConfig")]
    public class GameSettingsConfig : ScriptableObject
    {
        [Header("Simulation")]
        [Min(0.01f)] public float fixedTimestep = 0.02f;
        public GraphicsPreset defaultPreset = GraphicsPreset.Auto;

        [Header("Frame Rate Targets")]
        public int lowTargetFps = 30;
        public int mediumTargetFps = 45;
        public int highTargetFps = 60;

        [Header("Render Scale (Mobile-First)")]
        [Range(0.6f, 1.0f)] public float lowRenderScale = 0.72f;
        [Range(0.7f, 1.0f)] public float mediumRenderScale = 0.85f;
        [Range(0.8f, 1.0f)] public float highRenderScale = 1.0f;

        [Header("Shadow Distance (m)")]
        public float lowShadowDistance = 28f;
        public float mediumShadowDistance = 48f;
        public float highShadowDistance = 75f;
    }

    [CreateAssetMenu(menuName = "HomeTown Story/Config/Player", fileName = "PlayerConfig")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Movement Speeds (m/s)")]
        public float walkSpeed = 3.6f;
        public float runSpeed = 6.2f;
        public float sprintSpeed = 9.0f;
        public float crouchSpeed = 2.1f;
        public float swimSpeed = 3.8f;
        public float diveSpeed = 3.0f;
        public float rotationSmoothSpeed = 14f;

        [Header("Jump & Gravity")]
        public float gravity = -20f;
        public float jumpHeight = 1.45f;
        public float coyoteTime = 0.14f;
        public float jumpBufferTime = 0.12f;

        [Header("Stats")]
        public float maxHealth = 100f;
        public float maxArmour = 100f;
        public float maxStamina = 100f;
        public float maxBreath = 30f;
        public float sprintStaminaDrain = 22f;
        public float staminaRegenRate = 18f;
        public float breathRegenRate = 10f;
        public float drownDamagePerSec = 10f;

        [Header("Fall Damage & Safety")]
        public float safeFallHeight = 3.0f;
        public float fallDamagePerMeter = 8.0f;
        public float safeWaterCancelDepth = 2.0f;
        public float waterSurfaceY = 0.0f;
        public float killFloorY = -15.0f;
        public float safeSampleInterval = 0.4f;

        [Header("Interaction")]
        public float interactRadius = 2.8f;
        public LayerMask interactLayer = ~0;
    }

    [CreateAssetMenu(menuName = "HomeTown Story/Config/Camera", fileName = "CameraConfig")]
    public class CameraConfig : ScriptableObject
    {
        [Header("Third Person")]
        public float defaultDistance = 5.4f;
        public float shoulderOffsetX = 0.45f;
        public float pivotHeight = 1.65f;
        public float crouchPivotHeight = 1.15f;
        public float baseFov = 58f;

        [Header("Over-Shoulder Aim")]
        public float aimDistance = 2.5f;
        public float aimOffsetX = 0.82f;
        public float aimFov = 42f;

        [Header("First Person")]
        public float firstPersonEyeHeight = 1.68f;

        [Header("Look & Clamps")]
        public float lookSensitivityX = 0.22f;
        public float lookSensitivityY = 0.18f;
        public float minPitch = -35f;
        public float maxPitch = 70f;
        public float followSmoothSpeed = 16f;

        [Header("Collision")]
        public float collisionRadius = 0.28f;
        public float minDistance = 0.7f;
        public LayerMask collisionMask = ~0;
    }

    [CreateAssetMenu(menuName = "HomeTown Story/Config/Audio", fileName = "AudioConfig")]
    public class AudioConfig : ScriptableObject
    {
        [Range(0f, 1f)] public float masterVolume = 1.0f;
        [Range(0f, 1f)] public float sfxVolume = 0.85f;
        [Range(0f, 1f)] public float voiceVolume = 1.0f;
        [Range(0f, 1f)] public float ambienceVolume = 0.45f;
        [Min(2)] public int sfxPoolSize = 8;
        public float subtitleHoldAfterClip = 0.8f;
        public float fallbackSubtitleDuration = 3.2f;
    }
}
