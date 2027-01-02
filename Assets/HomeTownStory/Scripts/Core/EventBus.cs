using System;
using System.Collections.Generic;

namespace HomeTownStory.Core
{
    public interface IGameEvent { }

    public readonly struct PlayerStatsChangedEvent : IGameEvent
    {
        public readonly float Health;
        public readonly float MaxHealth;
        public readonly float Armour;
        public readonly float MaxArmour;
        public readonly float Stamina;
        public readonly float MaxStamina;
        public readonly float Breath;
        public readonly float MaxBreath;
        public readonly bool IsUnderwater;

        public PlayerStatsChangedEvent(
            float health, float maxHealth,
            float armour, float maxArmour,
            float stamina, float maxStamina,
            float breath, float maxBreath,
            bool isUnderwater)
        {
            Health = health;
            MaxHealth = maxHealth;
            Armour = armour;
            MaxArmour = maxArmour;
            Stamina = stamina;
            MaxStamina = maxStamina;
            Breath = breath;
            MaxBreath = maxBreath;
            IsUnderwater = isUnderwater;
        }
    }

    public readonly struct InteractionPromptEvent : IGameEvent
    {
        public readonly bool Visible;
        public readonly string Label;

        public InteractionPromptEvent(bool visible, string label)
        {
            Visible = visible;
            Label = label ?? string.Empty;
        }
    }

    public readonly struct DialogueSubtitleEvent : IGameEvent
    {
        public readonly bool Visible;
        public readonly string Speaker;
        public readonly string Text;

        public DialogueSubtitleEvent(bool visible, string speaker, string text)
        {
            Visible = visible;
            Speaker = speaker ?? string.Empty;
            Text = text ?? string.Empty;
        }
    }

    public readonly struct QualityChangedEvent : IGameEvent
    {
        public readonly GraphicsPreset Preset;
        public QualityChangedEvent(GraphicsPreset preset) => Preset = preset;
    }

    public readonly struct GamePausedEvent : IGameEvent
    {
        public readonly bool IsPaused;
        public GamePausedEvent(bool isPaused) => IsPaused = isPaused;
    }

    public readonly struct PlayerSafeResetEvent : IGameEvent
    {
        public readonly string Reason;
        public PlayerSafeResetEvent(string reason) => Reason = reason;
    }

    public readonly struct RegionChangedEvent : IGameEvent
    {
        public readonly string RegionId;
        public readonly string DisplayName;
        public readonly string Attribution;
        public RegionChangedEvent(string regionId, string displayName, string attribution)
        {
            RegionId = regionId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Attribution = attribution ?? string.Empty;
        }
    }

    public readonly struct WaypointChangedEvent : IGameEvent
    {
        public readonly bool Active;
        public readonly UnityEngine.Vector3 WorldPosition;
        public readonly string Label;
        public readonly float DistanceMeters;
        public WaypointChangedEvent(bool active, UnityEngine.Vector3 worldPosition, string label, float distanceMeters)
        {
            Active = active;
            WorldPosition = worldPosition;
            Label = label ?? string.Empty;
            DistanceMeters = distanceMeters;
        }
    }

    public readonly struct ChunkStreamStatsEvent : IGameEvent
    {
        public readonly int LoadedChunks;
        public readonly int TotalChunks;
        public readonly int ChunkX;
        public readonly int ChunkZ;
        public ChunkStreamStatsEvent(int loadedChunks, int totalChunks, int chunkX, int chunkZ)
        {
            LoadedChunks = loadedChunks;
            TotalChunks = totalChunks;
            ChunkX = chunkX;
            ChunkZ = chunkZ;
        }
    }

    public readonly struct FullMapToggledEvent : IGameEvent
    {
        public readonly bool IsOpen;
        public FullMapToggledEvent(bool isOpen) => IsOpen = isOpen;
    }

    public readonly struct TimeOfDayChangedEvent : IGameEvent
    {
        public readonly float Hour24;
        public readonly int DayIndex;
        public readonly string FormattedTime;
        public readonly bool IsNight;
        public TimeOfDayChangedEvent(float hour24, int dayIndex, string formattedTime, bool isNight)
        {
            Hour24 = hour24;
            DayIndex = dayIndex;
            FormattedTime = formattedTime ?? "09:00";
            IsNight = isNight;
        }
    }

    public readonly struct WeatherChangedEvent : IGameEvent
    {
        public readonly string WeatherLabel;
        public readonly float TyreGripMultiplier;
        public readonly bool IsRaining;
        public WeatherChangedEvent(string weatherLabel, float tyreGripMultiplier, bool isRaining)
        {
            WeatherLabel = weatherLabel ?? "CLEAR";
            TyreGripMultiplier = tyreGripMultiplier;
            IsRaining = isRaining;
        }
    }

    public readonly struct NoiseEvent : IGameEvent
    {
        public readonly UnityEngine.Vector3 Position;
        public readonly float Radius;
        public readonly string Kind;
        public NoiseEvent(UnityEngine.Vector3 position, float radius, string kind)
        {
            Position = position;
            Radius = radius;
            Kind = kind ?? "horn";
        }
    }

    public readonly struct WeaponStateChangedEvent : IGameEvent
    {
        public readonly string WeaponName;
        public readonly int WeaponIndex;
        public readonly int MagazineAmmo;
        public readonly int ReserveAmmo;
        public readonly bool IsReloading;
        public readonly bool BlockedBySafeZone;
        public readonly bool IsMeleeOrUnlimited;
        public WeaponStateChangedEvent(
            string weaponName, int weaponIndex, int mag, int reserve,
            bool reloading, bool safeZoneBlocked, bool unlimited)
        {
            WeaponName = weaponName ?? "Fists";
            WeaponIndex = weaponIndex;
            MagazineAmmo = mag;
            ReserveAmmo = reserve;
            IsReloading = reloading;
            BlockedBySafeZone = safeZoneBlocked;
            IsMeleeOrUnlimited = unlimited;
        }
    }

    public readonly struct CombatHitEvent : IGameEvent
    {
        public readonly UnityEngine.Vector3 Point;
        public readonly bool IsHeadshot;
        public readonly float Damage;
        public readonly string TargetKind;
        public CombatHitEvent(UnityEngine.Vector3 point, bool isHeadshot, float damage, string targetKind)
        {
            Point = point;
            IsHeadshot = isHeadshot;
            Damage = damage;
            TargetKind = targetKind ?? "world";
        }
    }

    public readonly struct CrimeReportedEvent : IGameEvent
    {
        public readonly string OffenseType;
        public readonly int SeverityStars;
        public readonly UnityEngine.Vector3 Position;
        public readonly bool VictimIsPolice;
        public CrimeReportedEvent(string offenseType, int severityStars, UnityEngine.Vector3 position, bool victimIsPolice)
        {
            OffenseType = offenseType ?? "minor";
            SeverityStars = severityStars;
            Position = position;
            VictimIsPolice = victimIsPolice;
        }
    }

    public readonly struct WantedLevelChangedEvent : IGameEvent
    {
        public readonly int Stars;
        public readonly bool InLineOfSight;
        public readonly float EscapeRemainingSec;
        public readonly float SearchRadiusMeters;
        public readonly string ResponseLabel;
        public WantedLevelChangedEvent(int stars, bool inLos, float escapeSec, float searchRadius, string responseLabel)
        {
            Stars = stars;
            InLineOfSight = inLos;
            EscapeRemainingSec = escapeSec;
            SearchRadiusMeters = searchRadius;
            ResponseLabel = responseLabel ?? string.Empty;
        }
    }

    public readonly struct MoneyChangedEvent : IGameEvent
    {
        public readonly int Balance;
        public readonly int Delta;
        public MoneyChangedEvent(int balance, int delta)
        {
            Balance = balance;
            Delta = delta;
        }
    }

    public readonly struct PlayerArrestedEvent : IGameEvent
    {
        public readonly string FirNumber;
        public readonly string SectionCode;
        public readonly string OffenseSummary;
        public readonly int BailAmount;
        public readonly int FineAmount;
        public PlayerArrestedEvent(string fir, string section, string summary, int bail, int fine)
        {
            FirNumber = fir ?? "FIR-000";
            SectionCode = section ?? "HTS-101";
            OffenseSummary = summary ?? "Public nuisance";
            BailAmount = bail;
            FineAmount = fine;
        }
    }

    public readonly struct MissionUpdatedEvent : IGameEvent
    {
        public readonly bool Active;
        public readonly string MissionId;
        public readonly string Title;
        public readonly string ObjectiveText;
        public readonly float DistanceMeters;
        public readonly float TimeRemainingSec;
        public readonly bool CanSkip;
        public MissionUpdatedEvent(bool active, string id, string title, string objective, float dist, float timeRem, bool canSkip)
        {
            Active = active;
            MissionId = id ?? string.Empty;
            Title = title ?? string.Empty;
            ObjectiveText = objective ?? string.Empty;
            DistanceMeters = dist;
            TimeRemainingSec = timeRem;
            CanSkip = canSkip;
        }
    }

    public readonly struct MissionCompletedEvent : IGameEvent
    {
        public readonly string MissionId;
        public readonly string Title;
        public readonly int RewardMoney;
        public readonly int RewardRespect;
        public MissionCompletedEvent(string id, string title, int rewardMoney, int rewardRespect)
        {
            MissionId = id ?? string.Empty;
            Title = title ?? string.Empty;
            RewardMoney = rewardMoney;
            RewardRespect = rewardRespect;
        }
    }

    public readonly struct SaveCompletedEvent : IGameEvent
    {
        public readonly int Slot;
        public readonly bool Success;
        public readonly string Message;
        public SaveCompletedEvent(int slot, bool success, string message)
        {
            Slot = slot;
            Success = success;
            Message = message ?? string.Empty;
        }
    }

    public readonly struct PetStatusChangedEvent : IGameEvent
    {
        public readonly bool HasPet;
        public readonly string PetName;
        public readonly string Species;
        public readonly bool IsFollowing;
        public PetStatusChangedEvent(bool hasPet, string petName, string species, bool isFollowing)
        {
            HasPet = hasPet;
            PetName = petName ?? string.Empty;
            Species = species ?? string.Empty;
            IsFollowing = isFollowing;
        }
    }

    /// <summary>
    /// Lightweight typed EventBus so managers communicate without tight coupling
    /// or per-frame FindObjectOfType calls.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> Handlers = new Dictionary<Type, Delegate>(16);

        public static void Subscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            if (handler == null) return;
            var key = typeof(T);
            if (Handlers.TryGetValue(key, out var existing))
                Handlers[key] = Delegate.Combine(existing, handler);
            else
                Handlers[key] = handler;
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            if (handler == null) return;
            var key = typeof(T);
            if (!Handlers.TryGetValue(key, out var existing)) return;
            var next = Delegate.Remove(existing, handler);
            if (next == null) Handlers.Remove(key);
            else Handlers[key] = next;
        }

        public static void Publish<T>(in T evt) where T : struct, IGameEvent
        {
            if (Handlers.TryGetValue(typeof(T), out var del) && del is Action<T> action)
                action.Invoke(evt);
        }

        public static void Clear() => Handlers.Clear();
    }
}
