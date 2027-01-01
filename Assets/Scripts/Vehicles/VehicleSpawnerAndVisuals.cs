using HomeTownStory.Core;
using HomeTownStory.TownSystem;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Builds crisp voxel Car & Bike prefabs with smooth rounded collision bellies
    /// (zero snagging off-road!) and proper seated positions inside/on each vehicle.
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
            root.transform.position = spec.position + Vector3.up * 0.48f;
            root.transform.rotation = Quaternion.Euler(0f, spec.rotationY, 0f);

            // Slightly raised BoxCollider prevents flat bottom snagging
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(1.95f, 1.15f, 4.05f);
            col.center = new Vector3(0f, 0.58f, 0f);

            var car = root.AddComponent<BlockyCarController>();
            car.vehicleId = spec.spawnId;
            car.displayName = spec.kind == VehicleKind.Supercar ? "Vortex GT Supercar" : "Town Hatchback";
            car.kind = spec.kind;
            if (spec.kind == VehicleKind.Supercar)
            {
                car.acceleration = 38f;
                car.maxForwardSpeed = 42f;
                car.steerSpeed = 126f;
                car.grip = 12f;
            }

            Material bodyMat = Palette.CreateMaterial(spec.kind == VehicleKind.Supercar ? Palette.CarYellow : Palette.CarRed, 0.45f, 0.1f);
            Material trimMat = Palette.CreateMaterial(Palette.TireDark, 0.18f);
            Material glassMat = Palette.CreateMaterial(Palette.WindowGlass, 0.85f, 0.25f);
            Material tireMat = Palette.CreateMaterial(Palette.TireDark, 0.12f);
            Material rimMat = Palette.CreateMaterial(Palette.ChromeSilver, 0.65f, 0.55f);
            Material lightMat = Palette.CreateMaterial(Palette.HeadlightGlow, 0.6f, 0f, true);
            Material tailMat = Palette.CreateMaterial(Palette.TailLightRed, 0.5f, 0f, true);

            // Planted contact shadow beneath car so it never looks like it floats!
            MakeBlock("ContactShadow", root.transform, new Vector3(0f, -0.45f, 0f), new Vector3(2.25f, 0.02f, 4.45f), Palette.CreateMaterial(new Color(0.04f, 0.04f, 0.06f, 0.45f), 0f));

            MakeBlock("Chassis", root.transform, new Vector3(0f, 0.34f, 0f), new Vector3(1.96f, 0.66f, 4.15f), bodyMat);
            MakeBlock("DoorHandleL", root.transform, new Vector3(-1.00f, 0.56f, -0.10f), new Vector3(0.05f, 0.06f, 0.24f), rimMat);
            MakeBlock("DoorHandleR", root.transform, new Vector3(1.00f, 0.56f, -0.10f), new Vector3(0.05f, 0.06f, 0.24f), rimMat);
            MakeBlock("WiperL", root.transform, new Vector3(-0.34f, 0.72f, 0.96f), new Vector3(0.46f, 0.03f, 0.04f), trimMat);
            MakeBlock("WiperR", root.transform, new Vector3(0.34f, 0.72f, 0.96f), new Vector3(0.46f, 0.03f, 0.04f), trimMat);
            MakeBlock("Antenna", root.transform, new Vector3(0f, 1.56f, -1.05f), new Vector3(0.03f, 0.44f, 0.03f), rimMat);
            MakeBlock("SkirtL", root.transform, new Vector3(-1.00f, 0.14f, 0f), new Vector3(0.08f, 0.12f, 3.10f), trimMat);
            MakeBlock("SkirtR", root.transform, new Vector3(1.00f, 0.14f, 0f), new Vector3(0.08f, 0.12f, 3.10f), trimMat);
            MakeBlock("HoodScoop", root.transform, new Vector3(0f, 0.70f, 1.38f), new Vector3(1.22f, 0.12f, 1.18f), spec.kind == VehicleKind.Supercar ? trimMat : bodyMat);
            MakeBlock("FrontGrille", root.transform, new Vector3(0f, 0.32f, 2.09f), new Vector3(0.92f, 0.24f, 0.08f), trimMat);
            MakeBlock("PlateF", root.transform, new Vector3(0f, 0.16f, 2.18f), new Vector3(0.60f, 0.15f, 0.04f), rimMat);
            MakeBlock("PlateR", root.transform, new Vector3(0f, 0.20f, -2.18f), new Vector3(0.60f, 0.15f, 0.04f), rimMat);
            MakeBlock("BumperF", root.transform, new Vector3(0f, 0.16f, 2.08f), new Vector3(1.98f, 0.22f, 0.20f), trimMat);
            MakeBlock("BumperR", root.transform, new Vector3(0f, 0.16f, -2.08f), new Vector3(1.98f, 0.22f, 0.20f), trimMat);
            MakeBlock("Cabin", root.transform, new Vector3(0f, 0.98f, -0.25f), new Vector3(1.76f, 0.66f, 2.30f), bodyMat);
            MakeBlock("Windshield", root.transform, new Vector3(0f, 0.98f, 0.90f), new Vector3(1.56f, 0.48f, 0.12f), glassMat);
            MakeBlock("APillarL", root.transform, new Vector3(-0.82f, 0.98f, 0.89f), new Vector3(0.10f, 0.56f, 0.14f), trimMat);
            MakeBlock("APillarR", root.transform, new Vector3(0.82f, 0.98f, 0.89f), new Vector3(0.10f, 0.56f, 0.14f), trimMat);
            MakeBlock("MirrorL", root.transform, new Vector3(-1.02f, 0.78f, 0.72f), new Vector3(0.24f, 0.14f, 0.14f), trimMat);
            MakeBlock("MirrorR", root.transform, new Vector3(1.02f, 0.78f, 0.72f), new Vector3(0.24f, 0.14f, 0.14f), trimMat);
            MakeBlock("RearGlass", root.transform, new Vector3(0f, 0.98f, -1.40f), new Vector3(1.52f, 0.46f, 0.12f), glassMat);
            MakeBlock("SideGlassL", root.transform, new Vector3(-0.89f, 1.00f, -0.25f), new Vector3(0.06f, 0.40f, 1.85f), glassMat);
            MakeBlock("SideGlassR", root.transform, new Vector3(0.89f, 1.00f, -0.25f), new Vector3(0.06f, 0.40f, 1.85f), glassMat);
            MakeBlock("ExhaustR", root.transform, new Vector3(0.55f, 0.12f, -2.18f), new Vector3(0.18f, 0.12f, 0.22f), rimMat);
            if (spec.kind == VehicleKind.Supercar)
            {
                // Rear aerodynamic wing + carbon splitter + rear diffuser + side intake vents + quad exhaust + racing stripe
                MakeBlock("SplitterF", root.transform, new Vector3(0f, 0.07f, 2.18f), new Vector3(2.04f, 0.06f, 0.28f), trimMat);
                MakeBlock("DiffuserR", root.transform, new Vector3(0f, 0.09f, -2.14f), new Vector3(1.68f, 0.14f, 0.22f), trimMat);
                MakeBlock("VentL", root.transform, new Vector3(-1.00f, 0.40f, -0.58f), new Vector3(0.07f, 0.28f, 0.54f), trimMat);
                MakeBlock("VentR", root.transform, new Vector3(1.00f, 0.40f, -0.58f), new Vector3(0.07f, 0.28f, 0.54f), trimMat);
                MakeBlock("SpoilerL", root.transform, new Vector3(-0.68f, 0.86f, -1.88f), new Vector3(0.10f, 0.34f, 0.22f), trimMat);
                MakeBlock("SpoilerR", root.transform, new Vector3(0.68f, 0.86f, -1.88f), new Vector3(0.10f, 0.34f, 0.22f), trimMat);
                MakeBlock("SpoilerWing", root.transform, new Vector3(0f, 1.02f, -1.90f), new Vector3(2.02f, 0.08f, 0.42f), trimMat);
                MakeBlock("Stripe", root.transform, new Vector3(0f, 0.68f, 0.15f), new Vector3(0.32f, 0.02f, 3.80f), trimMat);
                MakeBlock("ExhaustL", root.transform, new Vector3(-0.55f, 0.12f, -2.18f), new Vector3(0.18f, 0.12f, 0.22f), rimMat);
                MakeBlock("ExhaustL2", root.transform, new Vector3(-0.34f, 0.12f, -2.18f), new Vector3(0.14f, 0.10f, 0.22f), rimMat);
                MakeBlock("ExhaustR2", root.transform, new Vector3(0.34f, 0.12f, -2.18f), new Vector3(0.14f, 0.10f, 0.22f), rimMat);
            }
            else
            {
                MakeBlock("RoofRack", root.transform, new Vector3(0f, 1.34f, -0.25f), new Vector3(1.52f, 0.06f, 1.75f), trimMat);
            }

            MakeBlock("HeadL", root.transform, new Vector3(-0.66f, 0.40f, 2.09f), new Vector3(0.38f, 0.22f, 0.10f), lightMat);
            MakeBlock("HeadR", root.transform, new Vector3(0.66f, 0.40f, 2.09f), new Vector3(0.38f, 0.22f, 0.10f), lightMat);
            MakeBlock("TailL", root.transform, new Vector3(-0.66f, 0.40f, -2.09f), new Vector3(0.42f, 0.22f, 0.10f), tailMat);
            MakeBlock("TailR", root.transform, new Vector3(0.66f, 0.40f, -2.09f), new Vector3(0.42f, 0.22f, 0.10f), tailMat);

            Vector3[] wheelOffsets =
            {
                new Vector3(-0.98f, -0.04f, 1.28f), new Vector3(0.98f, -0.04f, 1.28f),
                new Vector3(-0.98f, -0.04f, -1.28f), new Vector3(0.98f, -0.04f, -1.28f)
            };
            car.wheels = new Transform[4];
            for (int i = 0; i < 4; i++)
                car.wheels[i] = MakeWheel($"Wheel_{i}", root.transform, wheelOffsets[i], 0.43f, 0.34f, tireMat, rimMat);

            // Driver sits LOW inside enclosed cabin (visual hidden automatically when inside car!)
            var seat = new GameObject("SeatMount").transform;
            seat.SetParent(root.transform, false);
            seat.localPosition = new Vector3(-0.35f, 0.22f, 0.0f);
            car.SeatMount = seat;
            return car;
        }

        private static VehicleBase SpawnBike(TownVehicleSpawnSpec spec, Transform parent)
        {
            var root = new GameObject($"Bike_{spec.spawnId}");
            root.transform.SetParent(parent, false);
            root.transform.position = spec.position + Vector3.up * 0.46f;
            root.transform.rotation = Quaternion.Euler(0f, spec.rotationY, 0f);

            // Smooth rounded CapsuleCollider along Z -> NEVER snags off-road seams!
            var col = root.AddComponent<CapsuleCollider>();
            col.direction = 2; // Z axis
            col.radius = 0.42f;
            col.height = 2.2f;
            col.center = new Vector3(0f, 0.35f, 0f);

            var bike = root.AddComponent<BlockyBikeController>();
            bike.vehicleId = spec.spawnId;
            bike.displayName = spec.kind == VehicleKind.Superbike ? "Apex 1000 Superbike" : "Town Bike";
            bike.kind = spec.kind;
            if (spec.kind == VehicleKind.Superbike)
            {
                bike.acceleration = 46f;
                bike.maxForwardSpeed = 46f;
                bike.steerSpeed = 152f;
                bike.leanAngle = 34f;
            }

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            bike.bodyVisual = visual;

            Material bodyMat = Palette.CreateMaterial(Palette.BikeTeal, 0.42f, 0.1f);
            Material darkMat = Palette.CreateMaterial(Palette.TireDark, 0.15f);
            Material chromeMat = Palette.CreateMaterial(Palette.ChromeSilver, 0.65f, 0.65f);
            Material lightMat = Palette.CreateMaterial(Palette.HeadlightGlow, 0.6f, 0f, true);
            Material tailMat = Palette.CreateMaterial(Palette.TailLightRed, 0.5f, 0f, true);

            MakeBlock("ContactShadow", visual, new Vector3(0f, -0.44f, 0f), new Vector3(0.85f, 0.02f, 2.35f), Palette.CreateMaterial(new Color(0.04f, 0.04f, 0.06f, 0.42f), 0f));
            MakeBlock("Frame", visual, new Vector3(0f, 0.38f, 0f), new Vector3(0.38f, 0.40f, 1.50f), bodyMat);
            MakeBlock("Engine", visual, new Vector3(0f, 0.24f, 0.08f), new Vector3(0.46f, 0.32f, 0.56f), chromeMat);
            MakeBlock("Seat", visual, new Vector3(0f, 0.62f, -0.26f), new Vector3(0.40f, 0.15f, 0.80f), darkMat);
            MakeBlock("Tank", visual, new Vector3(0f, 0.72f, 0.30f), new Vector3(0.46f, 0.28f, 0.56f), bodyMat);
            MakeBlock("TankCap", visual, new Vector3(0f, 0.87f, 0.32f), new Vector3(0.12f, 0.04f, 0.12f), chromeMat);
            MakeBlock("FenderF", visual, new Vector3(0f, 0.36f, 0.88f), new Vector3(0.28f, 0.10f, 0.52f), bodyMat);
            MakeBlock("FenderR", visual, new Vector3(0f, 0.44f, -0.84f), new Vector3(0.30f, 0.10f, 0.56f), bodyMat);
            MakeBlock("Fork", visual, new Vector3(0f, 0.55f, 0.78f), new Vector3(0.16f, 0.78f, 0.16f), chromeMat);
            MakeBlock("Handlebar", visual, new Vector3(0f, 0.96f, 0.68f), new Vector3(0.92f, 0.09f, 0.09f), chromeMat);
            MakeBlock("MirrorL", visual, new Vector3(-0.46f, 1.09f, 0.68f), new Vector3(0.14f, 0.10f, 0.06f), darkMat);
            MakeBlock("MirrorR", visual, new Vector3(0.46f, 1.09f, 0.68f), new Vector3(0.14f, 0.10f, 0.06f), darkMat);
            MakeBlock("Headlight", visual, new Vector3(0f, 0.80f, 0.90f), new Vector3(0.26f, 0.22f, 0.10f), lightMat);
            MakeBlock("TailLight", visual, new Vector3(0f, 0.64f, -0.82f), new Vector3(0.24f, 0.12f, 0.08f), tailMat);
            MakeBlock("Exhaust", visual, new Vector3(0.28f, 0.20f, -0.45f), new Vector3(0.12f, 0.12f, 0.85f), chromeMat);
            if (spec.kind == VehicleKind.Superbike)
            {
                MakeBlock("Fairing", visual, new Vector3(0f, 0.68f, 0.68f), new Vector3(0.56f, 0.52f, 0.58f), bodyMat);
                MakeBlock("Visor", visual, new Vector3(0f, 0.96f, 0.76f), new Vector3(0.40f, 0.22f, 0.20f), Palette.CreateMaterial(Palette.WindowGlass, 0.85f, 0.2f));
                MakeBlock("ExhaustL", visual, new Vector3(-0.28f, 0.20f, -0.45f), new Vector3(0.12f, 0.12f, 0.85f), chromeMat);
            }

            bike.wheels = new Transform[2];
            bike.wheels[0] = MakeWheel("Wheel_Front", visual, new Vector3(0f, -0.05f, 0.88f), 0.39f, 0.22f, darkMat, chromeMat);
            bike.wheels[1] = MakeWheel("Wheel_Rear", visual, new Vector3(0f, -0.05f, -0.84f), 0.39f, 0.26f, darkMat, chromeMat);

            // Rider sits snugly RIGHT ON the saddle (y = 0.05 -> torso/pelvis meets saddle at y = 0.68!)
            var seat = new GameObject("SeatMount").transform;
            seat.SetParent(visual, false);
            seat.localPosition = new Vector3(0f, -0.02f, -0.22f);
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

        private static Transform MakeWheel(string name, Transform parent, Vector3 pos, float radius, float width, Material tireMat, Material rimMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;

            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "Tire";
            cyl.transform.SetParent(pivot, false);
            cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            cyl.transform.localScale = new Vector3(radius * 2f, width * 0.5f, radius * 2f);
            cyl.GetComponent<Renderer>().sharedMaterial = tireMat;
            Object.Destroy(cyl.GetComponent<Collider>());

            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Hub";
            hub.transform.SetParent(pivot, false);
            hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hub.transform.localScale = new Vector3(radius * 1.1f, width * 0.54f, radius * 1.1f);
            hub.GetComponent<Renderer>().sharedMaterial = rimMat;
            Object.Destroy(hub.GetComponent<Collider>());
            return pivot;
        }
    }
}
