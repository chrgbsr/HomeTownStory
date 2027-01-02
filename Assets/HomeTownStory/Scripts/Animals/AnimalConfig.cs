using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.Animals
{
    public enum AnimalSpecies
    {
        // City animals (Section 8)
        StreetDog = 0, Cow = 1, Buffalo = 2, Goat = 3, Pig = 4,
        Cat = 5, Monkey = 6, Pigeon = 7, Camel = 8, Horse = 9,
        // Wild animals (Section 8)
        Leopard = 10, Hyena = 11, Jackal = 12, WildBoar = 13, Nilgai = 14,
        Langur = 15, SlothBear = 16, Crocodile = 17, Snake = 18,
        Peacock = 19, Parrot = 20, Fish = 21,
        // Fictional Story Boss Only
        TigerBoss = 22
    }

    public enum AnimalState
    {
        Graze = 0,
        Wander = 1,
        Sleep = 2,
        Alert = 3,
        Flee = 4,
        Stalk = 5,
        Attack = 6,
        FollowOwner = 7,
        StayOwner = 8
    }

    public enum AnimalHabitat
    {
        City = 0,
        Jungle = 1,
        Water = 2,
        Sky = 3
    }

    [CreateAssetMenu(menuName = "HomeTown Story/Config/Animals", fileName = "AnimalConfig")]
    public class AnimalConfig : ScriptableObject
    {
        [Header("Population Caps")]
        [Range(8, 30)] public int lowMaxAnimals = 14;
        [Range(12, 42)] public int mediumMaxAnimals = 24;
        [Range(16, 56)] public int highMaxAnimals = 34;

        [Header("Ranges & Behavior")]
        public float spawnMinDistance = 32f;
        public float spawnMaxDistance = 125f;
        public float despawnDistance = 170f;
        public float alertRadiusMeters = 18f;
        public float predatorNightBoost = 1.45f;
        public float petFollowDistance = 3.2f;
        public float attackDamage = 12f;

        [Header("Protected Wildlife Case")]
        public int forestDeptWantedStars = 2;

        public int GetMaxActive(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:    return lowMaxAnimals;
                case GraphicsPreset.Medium: return mediumMaxAnimals;
                default:                    return highMaxAnimals;
            }
        }

        public static bool IsProtectedWildlife(AnimalSpecies s)
        {
            return s == AnimalSpecies.Leopard || s == AnimalSpecies.Nilgai ||
                   s == AnimalSpecies.Peacock || s == AnimalSpecies.SlothBear ||
                   s == AnimalSpecies.Crocodile || s == AnimalSpecies.TigerBoss;
        }

        public static bool IsPredator(AnimalSpecies s)
        {
            return s == AnimalSpecies.Leopard || s == AnimalSpecies.Hyena ||
                   s == AnimalSpecies.Jackal || s == AnimalSpecies.SlothBear ||
                   s == AnimalSpecies.Crocodile || s == AnimalSpecies.TigerBoss ||
                   s == AnimalSpecies.Snake;
        }

        public static bool IsAdoptablePet(AnimalSpecies s) => s == AnimalSpecies.StreetDog || s == AnimalSpecies.Cat;
        public static bool IsBird(AnimalSpecies s) => s == AnimalSpecies.Pigeon || s == AnimalSpecies.Parrot;
        public static bool IsWaterSpecies(AnimalSpecies s) => s == AnimalSpecies.Fish || s == AnimalSpecies.Crocodile;
    }
}
