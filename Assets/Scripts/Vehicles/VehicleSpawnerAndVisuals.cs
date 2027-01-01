using HomeTownStory.Core;
using HomeTownStory.TownSystem;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Constructs original chunky voxel Car & Bike prefabs procedurally from Palette colors.
    /// Zero external assets required for Phase 1 testing!
    /// </summary>
    public static class VehicleSpawnerAndVisuals
    {
        public static VehicleBase SpawnVehicle(TownVehicleSpawnSpec spec, Transform parent)
        {
            if (spec.kind == VehicleKind.Bike || spec.kind == VehicleKind.Superbike)
                return SpawnBike(spec, parent);
            return SpawnCar(spec, parent);
        }

        private static VehicleBase SpawnCar(TownVehicleSpawnSpec spec, Transform parent)
        {
            var root = new GameObject($"Car_{spec.spawnId}");
            root.transform.SetParent(parent, false);
            root.transform.position = spec.position + Vector3.up * 0.55f;
            root.transform.rotation = Quaternion.Euler(0f, spec.rotationY, 0f);

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(2.0f, 1.3f, 4.2f);
            col.center = new Vector3(0f, 0.55f, 0f);

            var car = root.AddComponent<BlockyCarController>();
            car.vehicleId = spec.spawnId;
            car.displayName = spec.kind == VehicleKind.Supercar ? "Blocky GT" : "Town Hatchback";
            car.kind = spec.kind;

            Material bodyMat = Palette.CreateMaterial(spec.kind == VehicleKind.Supercar ? Palette.CarYellow : Palette.CarRed, 0.35f);
            Material glassMat = Palette.CreateMaterial(Palette.WindowGlass, 0.7f);
            Material tireMat = Palette.CreateMaterial(Palette.TireDark, 0.1f);
            Material lightMat = Palette.CreateMaterial(Palette.HeadlightGlow, 0.6f, 0f, true);
            Material tailMat = Palette.CreateMaterial(Palette.TailLightRed, 0.5f, 0f, true);

            MakeBlock("Chassis", root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.95f, 0.72f, 4.1f), bodyMat);
            MakeBlock("Cabin", root.transform, new Vector3(0f, 1.02f, -0.25f), new Vector3(1.75f, 0.70f, 2.25f), bodyMat);
            MakeBlock("Windshield", root.transform, new Vector3(0f, 1.02f, 0.88f), new Vector3(1.55f, 0.52f, 0.12f), glassMat);
            MakeBlock("RearGlass", root.transform, new Vector3(0f, 1.02f, -1.38f), new Vector3(1.50f, 0.50f, 0.12f), glassMat);

            MakeBlock("HeadL", root.transform, new Vector3(-0.65f, 0.42f, 2.06f), new Vector3(0.36f, 0.22f, 0.10f), lightMat);
            MakeBlock("HeadR", root.transform, new Vector3(0.65f, 0.42f, 2.06f), new Vector3(0.36f, 0.22f, 0.10f), lightMat);
            MakeBlock("TailL", root.transform, new Vector3(-0.65f, 0.42f, -2.06f), new Vector3(0.40f, 0.22f, 0.10f), tailMat);
            MakeBlock("TailR", root.transform, new Vector3(0.65f, 0.42f, -2.06f), new Vector3(0.40f, 0.22f, 0.10f), tailMat);

            Vector3[] wheelOffsets =
            {
                new Vector3(-1.0f, -0.05f, 1.28f), new Vector3(1.0f, -0.05f, 1.28f),
                new Vector3(-1.0f, -0.05f, -1.28f), new Vector3(1.0f, -0.05f, -1.28f)
            };
            car.wheels = new Transform[4];
            for (int i = 0; i < 4; i++)
                car.wheels[i] = MakeWheel($"Wheel_{i}", root.transform, wheelOffsets[i], 0.42f, 0.32f, tireMat);

            var seat = new GameObject("SeatMount").transform;
            seat.SetParent(root.transform, false);
            seat.localPosition = new Vector3(-0.35f, 0.55f, 0.05f);
            car.SeatMount = seat;
            return car;
        }

        private static VehicleBase SpawnBike(TownVehicleSpawnSpec spec, Transform parent)
        {
            var root = new GameObject($"Bike_{spec.spawnId}");
            root.transform.SetParent(parent, false);
            root.transform.position = spec.position + Vector3.up * 0.55f;
            root.transform.rotation = Quaternion.Euler(0f, spec.rotationY, 0f);

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.75f, 1.1f, 2.25f);
            col.center = new Vector3(0f, 0.45f, 0f);

            var bike = root.AddComponent<BlockyBikeController>();
            bike.vehicleId = spec.spawnId;
            bike.displayName = spec.kind == VehicleKind.Superbike ? "Voxel Racer" : "Town Bike";
            bike.kind = spec.kind;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            bike.bodyVisual = visual;

            Material bodyMat = Palette.CreateMaterial(Palette.BikeTeal, 0.35f);
            Material darkMat = Palette.CreateMaterial(Palette.TireDark, 0.15f);
            Material chromeMat = Palette.CreateMaterial(Palette.ChromeSilver, 0.55f, 0.6f);
            Material lightMat = Palette.CreateMaterial(Palette.HeadlightGlow, 0.6f, 0f, true);

            MakeBlock("Frame", visual, new Vector3(0f, 0.40f, 0f), new Vector3(0.36f, 0.42f, 1.45f), bodyMat);
            MakeBlock("Seat", visual, new Vector3(0f, 0.68f, -0.25f), new Vector3(0.38f, 0.16f, 0.78f), darkMat);
            MakeBlock("Tank", visual, new Vector3(0f, 0.72f, 0.32f), new Vector3(0.44f, 0.28f, 0.54f), bodyMat);
            MakeBlock("Fork", visual, new Vector3(0f, 0.55f, 0.76f), new Vector3(0.16f, 0.75f, 0.16f), chromeMat);
            MakeBlock("Handlebar", visual, new Vector3(0f, 0.94f, 0.68f), new Vector3(0.86f, 0.09f, 0.09f), chromeMat);
            MakeBlock("Headlight", visual, new Vector3(0f, 0.80f, 0.88f), new Vector3(0.24f, 0.20f, 0.10f), lightMat);

            bike.wheels = new Transform[2];
            bike.wheels[0] = MakeWheel("Wheel_Front", visual, new Vector3(0f, -0.05f, 0.86f), 0.38f, 0.22f, darkMat);
            bike.wheels[1] = MakeWheel("Wheel_Rear", visual, new Vector3(0f, -0.05f, -0.82f), 0.38f, 0.26f, darkMat);

            var seat = new GameObject("SeatMount").transform;
            seat.SetParent(visual, false);
            seat.localPosition = new Vector3(0f, 0.32f, -0.18f);
            bike.SeatMount = seat;
            return bike;
        }

        private static GameObject MakeBlock(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        private static Transform MakeWheel(string name, Transform parent, Vector3 pos, float radius, float width, Material mat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;

            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "Tire";
            cyl.transform.SetParent(pivot, false);
            cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            cyl.transform.localScale = new Vector3(radius * 2f, width * 0.5f, radius * 2f);
            cyl.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(cyl.GetComponent<Collider>());
            return pivot;
        }
    }
}
