using System;
using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.TownSystem
{
    public enum BuildingCategory
    {
        House,
        Shop,
        Safehouse,
        Fort,
        School,
        Hospital,
        PoliceStation,
        BusStand,
        Market,
        ClothingStore,
        WeaponShop,
        Garage,
        PlaceOfWorship, // Protected: never damageable in Phase 3+ combat
        Temple,         // Protected: never damageable
        Park,
        Stadium,
        Tehsil,
        Bank,
        PetrolPump,
        PostOffice
    }

    public enum VehicleKind
    {
        Car,
        Bike,
        Supercar,
        Superbike,
        AutoRickshaw,
        Tractor,
        Plane,
        Helicopter,
        Boat
    }

    public enum TravelMode
    {
        Road,
        Train,
        Plane
    }

    [Serializable]
    public class TownRoadSegment
    {
        public string roadName = "Street";
        public float width = 7f;
        public bool isMainRoad = false;
        public List<Vector2> pointsXZ = new List<Vector2>();
    }

    [Serializable]
    public class TownBuildingSpec
    {
        public string id = "bld_01";
        public string displayName = "Building";
        public BuildingCategory category = BuildingCategory.House;
        public Vector2 centerXZ;
        public Vector2 sizeXZ = new Vector2(10f, 8f);
        public float height = 5f;
        public float rotationY = 0f;
        public int colorIndex = 0;
        public bool isEnterable = false;
        public bool isProtected = false;
    }

    [Serializable]
    public class TownWaterBodySpec
    {
        public string name = "Pond";
        public List<Vector2> polygonXZ = new List<Vector2>();
        public Vector2 centerXZ;
        public Vector2 fallbackSizeXZ = new Vector2(36f, 26f);
    }

    [Serializable]
    public class TownVehicleSpawnSpec
    {
        public string spawnId = "veh_01";
        public VehicleKind kind = VehicleKind.Car;
        public Vector3 position;
        public float rotationY = 0f;
    }

    [Serializable]
    public class TownTreeSpec
    {
        public Vector2 positionXZ;
        public float scale = 1f;
    }

    [Serializable]
    public class TownTravelLink
    {
        public string targetTownId;
        public TravelMode mode = TravelMode.Road;
        public int ticketCost = 0;
    }

    /// <summary>
    /// Data-driven definition for one town or city ("Town Pack").
    /// Core scripts NEVER hard-code town names or positions; everything lives here.
    /// </summary>
    [CreateAssetMenu(fileName = "NewTownPack", menuName = "HomeTown Story/Town Pack Data")]
    public class TownPackData : ScriptableObject
    {
        [Header("Identity")]
        public string townId = "town_template";
        public string displayName = "New Town";
        public string regionLabel = "";
        public double originLatitude = 0.0;
        public double originLongitude = 0.0;
        [TextArea(2, 3)]
        public string osmAttribution = "Map data © OpenStreetMap contributors";

        [Header("Addressables / Play Asset Delivery")]
        public string addressablePackKey = "";
        public string addressableSceneKey = "";
        public bool bundledInBaseInstall = true;

        [Header("World Bounds & Spawn")]
        public Vector2 groundSizeXZ = new Vector2(220f, 220f);
        public Vector3 playerSpawnPosition = new Vector3(0f, 1.2f, -18f);
        public float playerSpawnYaw = 0f;

        [Header("Geometry & Layout")]
        public List<TownRoadSegment> roads = new List<TownRoadSegment>();
        public List<TownBuildingSpec> buildings = new List<TownBuildingSpec>();
        public List<TownWaterBodySpec> waterBodies = new List<TownWaterBodySpec>();
        public List<TownTreeSpec> trees = new List<TownTreeSpec>();

        [Header("Vehicles")]
        public List<TownVehicleSpawnSpec> vehicleSpawns = new List<TownVehicleSpawnSpec>();

        [Header("World Map Connections")]
        public List<TownTravelLink> travelLinks = new List<TownTravelLink>();

        [Header("Phase 2+ Future Hooks")]
        public List<string> missionPackIds = new List<string>();
        public List<string> npcRoutineIds = new List<string>();
        public List<string> shopIds = new List<string>();
        public float defaultTimeOfDayHours = 15.5f;
        public float monsoonChance = 0.25f;
    }
}
