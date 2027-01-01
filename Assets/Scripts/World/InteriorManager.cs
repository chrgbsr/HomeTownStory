using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.TownSystem;
using UnityEngine;

namespace HomeTownStory.World
{
    public class EnterableDoor
    {
        public string buildingName;
        public BuildingCategory category;
        public Vector3 outsidePos;
        public Vector3 insideSpawnPos;
        public Vector3 insideExitPos;
    }

    /// <summary>
    /// Phase 2 Enterable Building Interiors Manager.
    /// Builds cozy furnished voxel rooms below the world (y = -140) for every
    /// enterable building (Shreenath Computers, Hospital, Police Station, Garage,
    /// Clothing Store, Gear & Arms, House) with zero scene reloads!
    /// </summary>
    public class InteriorManager : MonoBehaviour
    {
        public static InteriorManager Instance { get; private set; }

        public bool IsInsideInterior { get; private set; }
        public EnterableDoor ActiveDoor { get; private set; }
        public EnterableDoor NearbyDoor { get; private set; }

        private readonly List<EnterableDoor> _doors = new List<EnterableDoor>();
        private Transform _interiorsRoot;
        private PlayerController _player;

        public void Initialize(PlayerController player, List<TownBuildingSpec> placedBuildings)
        {
            Instance = this;
            _player = player;
            _doors.Clear();

            if (_interiorsRoot != null) Destroy(_interiorsRoot.gameObject);
            _interiorsRoot = new GameObject("InteriorsRoot").transform;
            _interiorsRoot.SetParent(transform, false);

            int roomIdx = 0;
            foreach (var b in placedBuildings)
            {
                if (!b.isEnterable) continue;
                Vector3 roomOrigin = new Vector3(roomIdx * 36f, -140f, 0f);
                BuildInteriorRoom(roomOrigin, b);

                Vector3 frontDoorWorld = new Vector3(b.centerXZ.x, 0.2f, b.centerXZ.y - b.sizeXZ.y * 0.5f - 2.0f);
                _doors.Add(new EnterableDoor
                {
                    buildingName = b.displayName,
                    category = b.category,
                    outsidePos = frontDoorWorld,
                    insideSpawnPos = roomOrigin + new Vector3(0f, 0.3f, -3.5f),
                    insideExitPos = roomOrigin + new Vector3(0f, 0.5f, -5.2f)
                });
                roomIdx++;
            }
        }

        private void Update()
        {
            if (_player == null || _player.IsInVehicle)
            {
                NearbyDoor = null;
                return;
            }

            if (IsInsideInterior && ActiveDoor != null)
            {
                float d = Vector3.Distance(_player.transform.position, ActiveDoor.insideExitPos);
                NearbyDoor = d < 3.6f ? ActiveDoor : null;
                return;
            }

            EnterableDoor best = null;
            float bestD = 4.2f;
            foreach (var door in _doors)
            {
                float d = Vector3.Distance(_player.transform.position, door.outsidePos);
                if (d < bestD) { bestD = d; best = door; }
            }
            NearbyDoor = best;
        }

        public void ToggleEnterOrExit()
        {
            if (_player == null) return;
            AudioManager.Instance?.PlayDoor();
            if (IsInsideInterior && ActiveDoor != null)
            {
                _player.Teleport(ActiveDoor.outsidePos, 180f);
                IsInsideInterior = false;
                ActiveDoor = null;
            }
            else if (NearbyDoor != null)
            {
                ActiveDoor = NearbyDoor;
                _player.Teleport(ActiveDoor.insideSpawnPos, 0f);
                IsInsideInterior = true;
            }
        }

        private void BuildInteriorRoom(Vector3 origin, TownBuildingSpec b)
        {
            var r = new GameObject($"Interior_{b.displayName}").transform;
            r.SetParent(_interiorsRoot, false);
            r.position = origin;

            Color floorCol = b.category == BuildingCategory.Hospital ? Palette.WallCream : Palette.WallSandstone;
            Color wallCol = b.category == BuildingCategory.PoliceStation ? Palette.WallIndigo :
                            b.category == BuildingCategory.Safehouse ? Palette.WallCream : Palette.WallCream;

            Material floorMat = Palette.CreateMaterial(floorCol, 0.18f);
            Material wallMat = Palette.CreateMaterial(wallCol, 0.1f);
            Material woodMat = Palette.CreateMaterial(Palette.DoorWood, 0.2f);
            Material glowMat = Palette.CreateMaterial(Palette.HeadlightGlow, 0.6f, 0f, true);
            Material exitMat = Palette.CreateMaterial(Palette.SafehouseGreen, 0.4f, 0f, true);

            // Floor + walls + ceiling
            Box(r, new Vector3(0f, -0.25f, 0f), new Vector3(14f, 0.5f, 12f), floorMat, true);
            Box(r, new Vector3(0f, 4.25f, 0f), new Vector3(14f, 0.5f, 12f), wallMat, false);
            Box(r, new Vector3(0f, 2f, 6f), new Vector3(14f, 4f, 0.4f), wallMat, true);
            Box(r, new Vector3(0f, 2f, -6f), new Vector3(14f, 4f, 0.4f), wallMat, true);
            Box(r, new Vector3(-7f, 2f, 0f), new Vector3(0.4f, 4f, 12f), wallMat, true);
            Box(r, new Vector3(7f, 2f, 0f), new Vector3(0.4f, 4f, 12f), wallMat, true);

            // Exit door glowing strip + interior light fixture
            Box(r, new Vector3(0f, 1.3f, -5.75f), new Vector3(2.2f, 2.6f, 0.18f), exitMat, false);
            Box(r, new Vector3(0f, 3.85f, 0f), new Vector3(3.2f, 0.15f, 0.8f), glowMat, false);

            var ptLight = new GameObject("RoomLight").AddComponent<Light>();
            ptLight.transform.SetParent(r, false);
            ptLight.transform.localPosition = new Vector3(0f, 3.4f, 0f);
            ptLight.type = LightType.Point;
            ptLight.color = Palette.SunWarm;
            ptLight.range = 20f;
            ptLight.intensity = 2.0f;

            // Furnishing by building type
            if (b.category == BuildingCategory.Safehouse)
            {
                // Shreenath Computers: PC desks, glowing monitors, cozy bed, rug!
                Box(r, new Vector3(-3.8f, 0.55f, 3.8f), new Vector3(3.6f, 1.1f, 1.4f), woodMat, true);
                Box(r, new Vector3(-4.5f, 1.45f, 4.0f), new Vector3(1.1f, 0.75f, 0.12f), Palette.CreateMaterial(Palette.ArmourBlue, 0.5f, 0f, true), false);
                Box(r, new Vector3(-3.0f, 1.45f, 4.0f), new Vector3(1.1f, 0.75f, 0.12f), Palette.CreateMaterial(Palette.ArmourBlue, 0.5f, 0f, true), false);
                Box(r, new Vector3(4.2f, 0.45f, 3.5f), new Vector3(2.8f, 0.9f, 4.2f), Palette.CreateMaterial(Palette.CarRed, 0.15f), true);
                Box(r, new Vector3(0f, 0.04f, 0f), new Vector3(5.5f, 0.06f, 4.2f), Palette.CreateMaterial(Palette.AccentMarigold, 0.1f), false);
            }
            else if (b.category == BuildingCategory.Hospital)
            {
                Box(r, new Vector3(-3.8f, 0.55f, 3.2f), new Vector3(2.4f, 0.9f, 4.0f), Palette.CreateMaterial(Palette.ArmourBlue, 0.2f), true);
                Box(r, new Vector3(3.8f, 0.55f, 3.2f), new Vector3(2.4f, 0.9f, 4.0f), Palette.CreateMaterial(Palette.ArmourBlue, 0.2f), true);
                Box(r, new Vector3(0f, 0.6f, 4.5f), new Vector3(3.2f, 1.2f, 1.2f), woodMat, true);
            }
            else
            {
                // Shop / Garage / Police / House counter + display shelves
                Box(r, new Vector3(0f, 0.6f, 2.8f), new Vector3(6.5f, 1.2f, 1.3f), woodMat, true);
                Box(r, new Vector3(-4.8f, 1.3f, 4.5f), new Vector3(3.2f, 2.6f, 1.0f), Palette.CreateMaterial(Palette.AccentMarigold, 0.2f), true);
                Box(r, new Vector3(4.8f, 1.3f, 4.5f), new Vector3(3.2f, 2.6f, 1.0f), Palette.CreateMaterial(Palette.WallMint, 0.2f), true);
            }

            var titleGo = new GameObject("RoomTitle");
            titleGo.transform.SetParent(r, false);
            titleGo.transform.localPosition = new Vector3(0f, 3.2f, 5.6f);
            var tm = titleGo.AddComponent<TextMesh>();
            tm.text = b.displayName;
            tm.fontSize = 36; tm.characterSize = 0.2f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = Palette.AccentMarigold;
        }

        private void Box(Transform parent, Vector3 pos, Vector3 scale, Material mat, bool solid)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = scale;
            c.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) Destroy(c.GetComponent<Collider>());
        }
    }
}
