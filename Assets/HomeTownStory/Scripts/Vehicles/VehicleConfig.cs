using UnityEngine;

namespace HomeTownStory.Vehicles
{
    public enum VehicleType
    {
        Bicycle = 0,
        Scooter = 1,
        CommuterBike = 2,
        CruiserBike = 3,
        Superbike = 4,
        AutoRickshaw = 5,
        HatchbackCar = 6,
        SuvJeep = 7,
        Supercar = 8,
        Pickup = 9,
        Tractor = 10,
        Bus = 11,
        Truck = 12,
        PoliceJeep = 13,
        PoliceBike = 14,
        Ambulance = 15,
        FireTruck = 16,
        JCB = 17,
        AnimalCart = 18,
        Boat = 19,
        Speedboat = 20,
        Helicopter = 21,
        SmallPlane = 22,
        Jetpack = 23
    }

    public enum SurfaceType
    {
        Asphalt,
        Dirt,
        Mud,
        WetAsphalt
    }

    [CreateAssetMenu(menuName = "HomeTown Story/Config/Vehicle", fileName = "VehicleConfig")]
    public class VehicleConfig : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Vayu Hatch";
        public VehicleType vehicleType = VehicleType.HatchbackCar;
        public bool isTwoWheeler = false;

        [Header("Physics (Master Prompt Section 5)")]
        public float massKg = 900f;
        public float topSpeedKmh = 150f;
        public float reverseTopSpeedKmh = 38f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.45f, 0.1f);
        public float motorTorque = 1650f;
        public float brakeTorque = 2800f;
        public float handbrakeTorque = 4200f;
        public float maxSteerAngle = 32f;
        public float minSteerAngleAtTopSpeed = 12f;
        public float downforceCoefficient = 18f;
        public float antiRollStiffness = 4500f;
        public float maxLinearVelocityMs = 95f;
        public float maxAngularVelocity = 5.5f;

        [Header("Torque Curve (Speed Ratio 0..1 -> Multiplier)")]
        public AnimationCurve torqueCurve = new AnimationCurve(
            new Keyframe(0f, 1.0f),
            new Keyframe(0.45f, 0.92f),
            new Keyframe(0.85f, 0.62f),
            new Keyframe(1f, 0.25f));

        [Header("Gears")]
        public float[] gearTopSpeedKmh = { 28f, 55f, 92f, 128f, 155f };

        [Header("Suspension")]
        public float suspensionDistance = 0.22f;
        public float springStrength = 28000f;
        public float damperStrength = 3400f;

        [Header("Surface Grip Multipliers")]
        public float asphaltGrip = 1.0f;
        public float dirtGrip = 0.7f;
        public float mudGrip = 0.5f;
        public float wetGrip = 0.75f;

        [Header("Bike Balance Assist")]
        public float bikeUprightStrength = 18f;
        public float bikeUprightDamping = 6f;
        public float bikeMaxLeanDegrees = 28f;

        [Header("Damage (1000 Points)")]
        public float maxHealth = 1000f;
        public float minImpactSpeedKmh = 20f;
        public float impactMassFactor = 1.25f;
        public float smokeThresholdRatio = 0.40f;
        public float fireThresholdRatio = 0.15f;
        public float fireExplosionDelaySeconds = 6.0f;
        public float explosionRadius = 9.0f;
        public float explosionForce = 950f;
        public float explosionPlayerDamage = 65f;
        public float burstTyrePullSteer = 9f;

        [Header("Fuel & Flip")]
        public float maxFuel = 100f;
        public float fuelBurnPerMeter = 0.015f;
        public float upsideDownFlipDelay = 3.0f;

        [Header("Audio")]
        public float engineBasePitch = 0.75f;
        public float engineMaxPitch = 2.15f;
        public float hornFrequencyHz = 415f;

        public float GetSurfaceGrip(SurfaceType surface)
        {
            switch (surface)
            {
                case SurfaceType.Dirt: return dirtGrip;
                case SurfaceType.Mud: return mudGrip;
                case SurfaceType.WetAsphalt: return wetGrip;
                default: return asphaltGrip;
            }
        }
    }
}
