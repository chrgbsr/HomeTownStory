using HomeTownStory.Core;
using HomeTownStory.InputSystemBridge;
using HomeTownStory.TownSystem;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Phase 5 Specialized Vehicles with DISTINCT physics profiles:
    /// - AutoRickshaw: bouncy 3-wheeler, ultra-tight U-turn radius
    /// - Tractor: heavy massive torque, slow top speed, climbs anything
    /// - Boat: buoyant gliding on pond water
    /// - Helicopter / Plane: real vertical lift, pitch/yaw flight controls!
    /// </summary>
    public class SpecialVehicleController : VehicleBase
    {
        public float acceleration = 18f;
        public float maxSpeed = 20f;
        public float steerSpeed = 100f;
        public bool isAircraft;
        public bool isBoat;

        protected override void Awake()
        {
            base.Awake();
            switch (kind)
            {
                case VehicleKind.AutoRickshaw:
                    displayName = "Auto-Rickshaw"; hidesDriverInsideCabin = true;
                    acceleration = 18f; maxSpeed = 18f; steerSpeed = 152f;
                    Rb.mass = 450f; Rb.centerOfMass = new Vector3(0f, -0.35f, 0f);
                    break;
                case VehicleKind.Tractor:
                    displayName = "Farm Tractor"; hidesDriverInsideCabin = false;
                    acceleration = 14f; maxSpeed = 13f; steerSpeed = 72f;
                    Rb.mass = 2400f; Rb.centerOfMass = new Vector3(0f, -0.5f, 0f);
                    break;
                case VehicleKind.Boat:
                    displayName = "Pond Boat"; hidesDriverInsideCabin = false; isBoat = true;
                    acceleration = 16f; maxSpeed = 19f; steerSpeed = 88f;
                    Rb.mass = 600f; Rb.useGravity = false;
                    break;
                case VehicleKind.Helicopter:
                    displayName = "Sky Chopper"; hidesDriverInsideCabin = true; isAircraft = true;
                    acceleration = 22f; maxSpeed = 32f; steerSpeed = 95f;
                    Rb.mass = 1500f; Rb.useGravity = false;
                    break;
                case VehicleKind.Plane:
                    displayName = "Kushal Flyer"; hidesDriverInsideCabin = true; isAircraft = true;
                    acceleration = 30f; maxSpeed = 48f; steerSpeed = 78f;
                    Rb.mass = 1800f; Rb.useGravity = false;
                    break;
            }
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        private void FixedUpdate()
        {
            float throttle = HasDriver ? TouchControlsUI.ThrottleInput : 0f;
            float steer = HasDriver ? TouchControlsUI.SteerInput : 0f;

            if (isAircraft)
            {
                Vector3 fwd = transform.forward * (throttle * maxSpeed);
                float lift = HasDriver ? (TouchControlsUI.IsJumpingHeld ? 12f : (throttle > 0.2f ? 2.5f : -1.5f)) : 0f;
                if (transform.position.y < 1.0f && lift < 0f) lift = 0f;
                Vector3 targetV = new Vector3(fwd.x, lift, fwd.z);
                SetRbVelocity(Vector3.Lerp(GetRbVelocity(), targetV, Time.fixedDeltaTime * 3.5f));
                if (Mathf.Abs(steer) > 0.02f)
                    Rb.MoveRotation(Rb.rotation * Quaternion.Euler(0f, steer * steerSpeed * Time.fixedDeltaTime, 0f));
                CurrentSpeedKmh = GetRbVelocity().magnitude * 3.6f;
                if (HasDriver) AudioManager.Instance?.UpdateEngine(true, false, Mathf.Clamp01(CurrentSpeedKmh / 140f));
                return;
            }

            Vector3 vel = GetRbVelocity();
            Vector3 local = transform.InverseTransformDirection(vel);
            if (Mathf.Abs(throttle) > 0.04f) local.z += throttle * acceleration * Time.fixedDeltaTime;
            else local.z = Mathf.MoveTowards(local.z, 0f, 9f * Time.fixedDeltaTime);
            local.z = Mathf.Clamp(local.z, -8f, maxSpeed);
            local.x = Mathf.Lerp(local.x, 0f, (isBoat ? 3.5f : 9f) * Time.fixedDeltaTime);
            if (isBoat) local.y = Mathf.Sin(Time.time * 2.5f) * 0.25f;
            SetRbVelocity(transform.TransformDirection(local));

            float spdFac = Mathf.Clamp01(Mathf.Abs(local.z) / 1.8f);
            if (Mathf.Abs(steer) > 0.02f && spdFac > 0.05f)
                Rb.MoveRotation(Rb.rotation * Quaternion.Euler(0f, steer * steerSpeed * spdFac * (local.z >= -0.1f ? 1f : -1f) * Time.fixedDeltaTime, 0f));
            CurrentSpeedKmh = Mathf.Abs(local.z) * 3.6f;
            if (HasDriver) AudioManager.Instance?.UpdateEngine(true, kind == VehicleKind.AutoRickshaw, Mathf.Clamp01(Mathf.Abs(local.z) / maxSpeed));
        }

        public static VehicleBase SpawnSpecial(VehicleKind kind, Vector3 pos, float yaw, Transform parent)
        {
            var go = new GameObject($"Special_{kind}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 0.6f;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var col = go.AddComponent<BoxCollider>();
            var ctrl = go.AddComponent<SpecialVehicleController>();
            ctrl.kind = kind;
            var seat = new GameObject("SeatMount").transform;
            seat.SetParent(go.transform, false);
            ctrl.SeatMount = seat;

            Material dark = Palette.CreateMaterial(Palette.TireDark, 0.15f);
            Material glass = Palette.CreateMaterial(Palette.WindowGlass, 0.7f);
            Material chrome = Palette.CreateMaterial(Palette.ChromeSilver, 0.6f);

            if (kind == VehicleKind.AutoRickshaw)
            {
                col.size = new Vector3(1.5f, 1.7f, 2.7f); col.center = new Vector3(0f, 0.8f, 0f);
                seat.localPosition = new Vector3(0f, 0.3f, 0f);
                B(go.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.42f, 0.70f, 2.55f), Palette.CreateMaterial(Palette.Hex("#1E7E45"), 0.3f));
                B(go.transform, new Vector3(0f, 1.25f, -0.18f), new Vector3(1.44f, 0.72f, 2.05f), Palette.CreateMaterial(Palette.Hex("#F2C12E"), 0.35f));
                B(go.transform, new Vector3(0f, 1.66f, -0.18f), new Vector3(1.48f, 0.16f, 2.20f), dark);
                B(go.transform, new Vector3(0f, 1.26f, 0.88f), new Vector3(1.24f, 0.56f, 0.08f), glass); // Front windshield
                B(go.transform, new Vector3(0f, 0.58f, 1.32f), new Vector3(0.32f, 0.24f, 0.14f), Palette.CreateMaterial(Palette.HeadlightGlow, 0.7f, 0f, true)); // Nose lamp
                B(go.transform, new Vector3(0f, 0.16f, 1.05f), new Vector3(0.28f, 0.56f, 0.56f), dark); // Front wheel
                B(go.transform, new Vector3(-0.74f, 0.18f, -0.82f), new Vector3(0.26f, 0.56f, 0.56f), dark); // Rear L wheel
                B(go.transform, new Vector3(0.74f, 0.18f, -0.82f), new Vector3(0.26f, 0.56f, 0.56f), dark); // Rear R wheel
                B(go.transform, new Vector3(0f, 0.54f, -1.32f), new Vector3(0.56f, 0.56f, 0.16f), dark); // Rear spare wheel
                B(go.transform, new Vector3(-0.70f, 1.26f, 0.86f), new Vector3(0.08f, 0.68f, 0.08f), chrome); // Windshield frame L
                B(go.transform, new Vector3(0.70f, 1.26f, 0.86f), new Vector3(0.08f, 0.68f, 0.08f), chrome); // Windshield frame R
            }
            else if (kind == VehicleKind.Tractor)
            {
                col.size = new Vector3(2.2f, 2.0f, 3.8f); col.center = new Vector3(0f, 0.9f, 0f);
                seat.localPosition = new Vector3(0f, 1.05f, -0.45f);
                B(go.transform, new Vector3(0f, 0.9f, 0.2f), new Vector3(1.3f, 1.0f, 2.8f), Palette.CreateMaterial(Palette.CarRed, 0.25f));
                B(go.transform, new Vector3(0f, 1.0f, 1.62f), new Vector3(0.95f, 0.62f, 0.10f), dark); // Grille
                B(go.transform, new Vector3(-0.56f, 1.05f, 1.60f), new Vector3(0.24f, 0.22f, 0.12f), Palette.CreateMaterial(Palette.HeadlightGlow, 0.6f, 0f, true));
                B(go.transform, new Vector3(0.56f, 1.05f, 1.60f), new Vector3(0.24f, 0.22f, 0.12f), Palette.CreateMaterial(Palette.HeadlightGlow, 0.6f, 0f, true));
                B(go.transform, new Vector3(0.45f, 1.78f, 0.72f), new Vector3(0.14f, 1.15f, 0.14f), chrome); // Tall exhaust stack
                B(go.transform, new Vector3(-0.62f, 1.85f, -1.0f), new Vector3(0.12f, 1.4f, 0.12f), dark); // Rollbar L
                B(go.transform, new Vector3(0.62f, 1.85f, -1.0f), new Vector3(0.12f, 1.4f, 0.12f), dark); // Rollbar R
                B(go.transform, new Vector3(0f, 2.52f, -1.0f), new Vector3(1.36f, 0.12f, 0.14f), dark); // Rollbar Top
                B(go.transform, new Vector3(-1.05f, 0.65f, -0.8f), new Vector3(0.45f, 1.3f, 1.3f), dark);
                B(go.transform, new Vector3(1.05f, 0.65f, -0.8f), new Vector3(0.45f, 1.3f, 1.3f), dark);
                B(go.transform, new Vector3(-0.85f, 0.38f, 1.1f), new Vector3(0.32f, 0.76f, 0.76f), dark);
                B(go.transform, new Vector3(0.85f, 0.38f, 1.1f), new Vector3(0.32f, 0.76f, 0.76f), dark);
            }
            else if (kind == VehicleKind.Boat)
            {
                col.size = new Vector3(2.2f, 1.0f, 4.6f); col.center = new Vector3(0f, 0.3f, 0f);
                seat.localPosition = new Vector3(0f, 0.4f, -0.5f);
                B(go.transform, new Vector3(0f, 0.2f, 0f), new Vector3(2.1f, 0.6f, 4.5f), Palette.CreateMaterial(Palette.WallCream, 0.3f));
                B(go.transform, new Vector3(0f, 0.22f, 2.45f), new Vector3(1.35f, 0.56f, 0.85f), Palette.CreateMaterial(Palette.BikeTeal, 0.35f)); // Bow
                B(go.transform, new Vector3(0f, 0.55f, 0.4f), new Vector3(1.5f, 0.4f, 1.6f), glass);
                B(go.transform, new Vector3(0f, 0.48f, -2.35f), new Vector3(0.54f, 0.72f, 0.44f), dark); // Outboard motor
                B(go.transform, new Vector3(0f, 0.45f, -1.1f), new Vector3(1.45f, 0.22f, 0.55f), Palette.CreateMaterial(Palette.DoorWood, 0.2f)); // Bench
            }
            else if (kind == VehicleKind.Helicopter)
            {
                col.size = new Vector3(2.4f, 2.4f, 5.2f); col.center = new Vector3(0f, 1.1f, 0f);
                seat.localPosition = new Vector3(0f, 0.6f, 0.3f);
                B(go.transform, new Vector3(0f, 1.0f, 0.4f), new Vector3(2.1f, 1.5f, 3.0f), Palette.CreateMaterial(Palette.ArmourBlue, 0.4f));
                B(go.transform, new Vector3(0f, 1.18f, 1.92f), new Vector3(1.75f, 0.88f, 0.14f), glass); // Nose cockpit glass
                B(go.transform, new Vector3(-0.98f, 0.10f, 0.35f), new Vector3(0.18f, 0.14f, 3.2f), dark); // Skid L
                B(go.transform, new Vector3(0.98f, 0.10f, 0.35f), new Vector3(0.18f, 0.14f, 3.2f), dark); // Skid R
                B(go.transform, new Vector3(-0.78f, 0.38f, 0.35f), new Vector3(0.14f, 0.54f, 0.14f), chrome);
                B(go.transform, new Vector3(0.78f, 0.38f, 0.35f), new Vector3(0.14f, 0.54f, 0.14f), chrome);
                B(go.transform, new Vector3(0f, 1.94f, 0.4f), new Vector3(0.36f, 0.36f, 0.36f), chrome); // Rotor hub
                B(go.transform, new Vector3(0f, 1.2f, -2.5f), new Vector3(0.45f, 0.45f, 3.6f), chrome);
                B(go.transform, new Vector3(0.28f, 1.32f, -4.2f), new Vector3(0.10f, 1.35f, 0.24f), dark); // Tail rotor
                B(go.transform, new Vector3(0f, 2.1f, 0.4f), new Vector3(6.8f, 0.12f, 0.36f), dark);
                B(go.transform, new Vector3(0f, 2.1f, 0.4f), new Vector3(0.36f, 0.12f, 6.8f), dark);
            }
            else // Plane
            {
                col.size = new Vector3(6.8f, 2.0f, 5.8f); col.center = new Vector3(0f, 1.0f, 0f);
                seat.localPosition = new Vector3(0f, 0.8f, 0.2f);
                B(go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(1.3f, 1.2f, 5.4f), Palette.CreateMaterial(Palette.WallCream, 0.4f));
                B(go.transform, new Vector3(0f, 1.56f, 0.65f), new Vector3(1.12f, 0.52f, 1.45f), glass); // Cockpit canopy
                B(go.transform, new Vector3(0f, 0.9f, 2.86f), new Vector3(0.24f, 0.24f, 0.32f), chrome); // Spinner
                B(go.transform, new Vector3(0f, 0.9f, 3.04f), new Vector3(2.25f, 0.18f, 0.08f), dark); // Propeller
                B(go.transform, new Vector3(0f, 1.1f, 0.2f), new Vector3(7.6f, 0.18f, 1.3f), Palette.CreateMaterial(Palette.AccentMarigold, 0.35f));
                B(go.transform, new Vector3(-2.0f, 0.62f, 0.2f), new Vector3(0.10f, 0.95f, 0.10f), chrome); // Wing strut L
                B(go.transform, new Vector3(2.0f, 0.62f, 0.2f), new Vector3(0.10f, 0.95f, 0.10f), chrome); // Wing strut R
                B(go.transform, new Vector3(-0.78f, 0.24f, 0.9f), new Vector3(0.22f, 0.48f, 0.48f), dark); // Gear L
                B(go.transform, new Vector3(0.78f, 0.24f, 0.9f), new Vector3(0.22f, 0.48f, 0.48f), dark); // Gear R
                B(go.transform, new Vector3(0f, 1.5f, -2.4f), new Vector3(2.6f, 0.18f, 0.8f), Palette.CreateMaterial(Palette.CarRed, 0.35f));
                B(go.transform, new Vector3(0f, 1.9f, -2.4f), new Vector3(0.18f, 1.4f, 0.9f), Palette.CreateMaterial(Palette.CarRed, 0.35f));
            }
            return ctrl;
        }

        private static void B(Transform p, Vector3 pos, Vector3 scale, Material m)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.transform.SetParent(p, false); c.transform.localPosition = pos; c.transform.localScale = scale;
            c.GetComponent<Renderer>().sharedMaterial = m;
            Destroy(c.GetComponent<Collider>());
        }
    }
}
