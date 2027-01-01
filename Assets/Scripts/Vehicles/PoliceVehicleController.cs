using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.Systems;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    public enum PoliceUnitKind { PatrolSUV, HeavySWATVan, PoliceHeli, PoliceTank }

    /// <summary>
    /// Escalating Police Fleet:
    /// - PatrolSUV (2★+): White/Navy SUV with flashing lightbar & bullbar
    /// - HeavySWATVan (3★+): Massive Armored Riot Truck with high mass & ramming AI
    /// - PoliceHeli (4★+): Flying overhead chopper with spinning rotors & searchlight bursts
    /// - PoliceTank (5★): Heavy Armored Tank with rotating turret & explosive cannon shells
    /// All ground vehicles are stealable when you hop in!
    /// </summary>
    public class PoliceVehicleController : MonoBehaviour
    {
        public PoliceUnitKind unitKind = PoliceUnitKind.PatrolSUV;
        public Renderer redLight;
        public Renderer blueLight;
        public Transform rotorPivot;
        public Transform turretPivot;
        public PlayerController chaseTarget;
        public bool isActivePatrol;
        public float chaseSpeed = 14f;

        private Rigidbody _rb;
        private BlockyCarController _carCtrl;
        private Material _redOn, _redOff, _blueOn, _blueOff;
        private float _blinkTimer;
        private float _fireCooldown = 3.5f;
        private bool _redPhase;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _carCtrl = GetComponent<BlockyCarController>();
            _redOn   = Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true);
            _redOff  = Palette.CreateMaterial(Palette.Hex("#551111"), 0.2f);
            _blueOn  = Palette.CreateMaterial(Palette.ArmourBlue, 0.9f, 0f, true);
            _blueOff = Palette.CreateMaterial(Palette.Hex("#112255"), 0.2f);
        }

        private void Update()
        {
            bool wanted = WantedSystem.Instance != null && WantedSystem.Instance.Stars > 0;
            bool sirenOn = wanted || isActivePatrol;

            if (sirenOn)
            {
                _blinkTimer -= Time.deltaTime;
                if (_blinkTimer <= 0f)
                {
                    _blinkTimer = 0.16f;
                    _redPhase = !_redPhase;
                    if (redLight != null) redLight.sharedMaterial = _redPhase ? _redOn : _redOff;
                    if (blueLight != null) blueLight.sharedMaterial = _redPhase ? _blueOff : _blueOn;
                }
            }
            else
            {
                if (redLight != null) redLight.sharedMaterial = _redOff;
                if (blueLight != null) blueLight.sharedMaterial = _blueOff;
            }

            if (rotorPivot != null)
                rotorPivot.Rotate(0f, 820f * Time.deltaTime, 0f, Space.Self);

            if (!isActivePatrol || chaseTarget == null || !wanted) return;
            if (_carCtrl != null && _carCtrl.HasDriver) return; // Player hijacked it!

            Vector3 pPos = chaseTarget.transform.position;

            if (unitKind == PoliceUnitKind.PoliceHeli)
            {
                float orbitAng = Time.time * 0.55f;
                Vector3 desired = new Vector3(pPos.x + Mathf.Cos(orbitAng) * 26f, 22f, pPos.z + Mathf.Sin(orbitAng) * 26f);
                transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * 1.9f);
                Vector3 look = pPos - transform.position; look.y = 0f;
                if (look.sqrMagnitude > 0.1f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 3.5f);

                _fireCooldown -= Time.deltaTime;
                if (_fireCooldown <= 0f && Vector3.Distance(transform.position, pPos) < 42f)
                {
                    _fireCooldown = 2.6f;
                    AudioManager.Instance?.PlaySMG();
                    Vector3 muzzle = transform.position + transform.forward * 2f + Vector3.down * 0.5f;
                    WeaponSystem.SpawnTracer(muzzle, pPos + Vector3.up * 0.9f, Palette.SunWarm);
                    if (Random.value < 0.45f) chaseTarget.ApplyDamage(6f);
                }
                return;
            }

            if (_rb == null) return;
            Vector3 to = pPos - transform.position; to.y = 0f;
            float dist = to.magnitude;
            if (dist > (unitKind == PoliceUnitKind.PoliceTank ? 16f : 7.0f))
            {
                Vector3 d = to / dist;
#if UNITY_6000_0_OR_NEWER
                _rb.linearVelocity = new Vector3(d.x * chaseSpeed, _rb.linearVelocity.y, d.z * chaseSpeed);
#else
                _rb.velocity = new Vector3(d.x * chaseSpeed, _rb.velocity.y, d.z * chaseSpeed);
#endif
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * (unitKind == PoliceUnitKind.PoliceTank ? 2.0f : 4.2f));
            }

            if (unitKind == PoliceUnitKind.PoliceTank)
            {
                if (turretPivot != null && to.sqrMagnitude > 0.5f)
                    turretPivot.rotation = Quaternion.Slerp(turretPivot.rotation, Quaternion.LookRotation(to.normalized), Time.deltaTime * 3f);

                _fireCooldown -= Time.deltaTime;
                if (_fireCooldown <= 0f && dist < 48f)
                {
                    _fireCooldown = 4.6f;
                    Vector3 impact = pPos + new Vector3(Random.Range(-4.5f, 4.5f), 0.3f, Random.Range(-4.5f, 4.5f));
                    WeaponSystem.SpawnTracer(transform.position + Vector3.up * 1.6f, impact, Palette.CarRed);
                    WeaponSystem.SpawnExplosionAt(impact, 6.2f, 22f, false);
                    if (Vector3.Distance(impact, pPos) < 5.5f) chaseTarget.ApplyDamage(18f);
                }
            }
        }

        public static GameObject SpawnPoliceUnit(PoliceUnitKind kind, Vector3 pos, float yaw, Transform parent, PlayerController chaseTarget = null, bool activePatrol = false)
        {
            if (kind == PoliceUnitKind.HeavySWATVan) return SpawnSWATVan(pos, yaw, parent, chaseTarget, activePatrol);
            if (kind == PoliceUnitKind.PoliceHeli) return SpawnPoliceHeli(pos, parent, chaseTarget);
            if (kind == PoliceUnitKind.PoliceTank) return SpawnPoliceTank(pos, yaw, parent, chaseTarget);
            return SpawnPoliceSUV(pos, yaw, parent, chaseTarget, activePatrol);
        }

        public static GameObject SpawnPoliceSUV(Vector3 pos, float yaw, Transform parent, PlayerController chaseTarget = null, bool activePatrol = false)
        {
            var go = new GameObject(activePatrol ? "PolicePatrolSUV" : "PoliceStationJeep");
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 0.55f;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(2.1f, 1.85f, 4.4f); col.center = new Vector3(0f, 0.72f, 0f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1550f; rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            var ctrl = go.AddComponent<BlockyCarController>();
            ctrl.displayName = "Police Patrol SUV";
            ctrl.acceleration = 30f; ctrl.maxForwardSpeed = 34f; ctrl.steerSpeed = 115f;
            var seat = new GameObject("SeatMount").transform;
            seat.SetParent(go.transform, false); seat.localPosition = new Vector3(-0.35f, 0.35f, 0.1f);
            ctrl.SeatMount = seat;

            Material whiteMat = Palette.CreateMaterial(Palette.WallCream, 0.45f);
            Material navyMat  = Palette.CreateMaterial(Palette.Hex("#1A2E5A"), 0.45f);
            Material darkMat  = Palette.CreateMaterial(Palette.TireDark, 0.15f);
            Material glassMat = Palette.CreateMaterial(Palette.WindowGlass, 0.85f, 0.25f);
            Material chrome   = Palette.CreateMaterial(Palette.ChromeSilver, 0.7f, 0.7f);
            Material lightMat = Palette.CreateMaterial(Palette.HeadlightGlow, 0.6f, 0f, true);

            B(go.transform, new Vector3(0f, 0.45f, 0f), new Vector3(2.05f, 0.76f, 4.35f), whiteMat);
            B(go.transform, new Vector3(0f, 0.44f, 0f), new Vector3(2.09f, 0.22f, 4.20f), navyMat);
            B(go.transform, new Vector3(0f, 1.24f, -0.22f), new Vector3(1.90f, 0.84f, 2.95f), whiteMat);
            B(go.transform, new Vector3(0f, 1.26f, 1.26f), new Vector3(1.66f, 0.56f, 0.10f), glassMat);
            B(go.transform, new Vector3(0f, 1.26f, -1.70f), new Vector3(1.64f, 0.52f, 0.10f), glassMat);
            B(go.transform, new Vector3(0f, 0.34f, 2.22f), new Vector3(1.85f, 0.44f, 0.18f), chrome);
            B(go.transform, new Vector3(0f, 0.56f, 2.19f), new Vector3(0.96f, 0.28f, 0.08f), darkMat);
            B(go.transform, new Vector3(0f, 0.24f, 2.21f), new Vector3(0.62f, 0.16f, 0.04f), whiteMat);
            B(go.transform, new Vector3(0f, 0.24f, -2.20f), new Vector3(0.62f, 0.16f, 0.04f), whiteMat);
            B(go.transform, new Vector3(-1.02f, 1.02f, 0.95f), new Vector3(0.24f, 0.16f, 0.14f), darkMat);
            B(go.transform, new Vector3(1.02f, 1.02f, 0.95f), new Vector3(0.24f, 0.16f, 0.14f), darkMat);
            B(go.transform, new Vector3(-0.96f, 1.24f, -0.22f), new Vector3(0.06f, 0.54f, 2.35f), glassMat);
            B(go.transform, new Vector3(0.96f, 1.24f, -0.22f), new Vector3(0.06f, 0.54f, 2.35f), glassMat);
            B(go.transform, new Vector3(0f, 1.70f, -0.65f), new Vector3(1.42f, 0.08f, 1.40f), darkMat);
            B(go.transform, new Vector3(0f, 0.72f, -2.26f), new Vector3(0.86f, 0.86f, 0.26f), darkMat);
            B(go.transform, new Vector3(-0.68f, 0.52f, 2.20f), new Vector3(0.38f, 0.24f, 0.10f), lightMat);
            B(go.transform, new Vector3(0.68f, 0.52f, 2.20f), new Vector3(0.38f, 0.24f, 0.10f), lightMat);
            B(go.transform, new Vector3(-0.68f, 0.56f, -2.19f), new Vector3(0.36f, 0.22f, 0.08f), Palette.CreateMaterial(Palette.TailLightRed, 0.5f, 0f, true));
            B(go.transform, new Vector3(0.68f, 0.56f, -2.19f), new Vector3(0.36f, 0.22f, 0.08f), Palette.CreateMaterial(Palette.TailLightRed, 0.5f, 0f, true));

            B(go.transform, new Vector3(0f, 1.72f, 0.25f), new Vector3(1.25f, 0.10f, 0.30f), darkMat);
            var redB = B(go.transform, new Vector3(-0.42f, 1.80f, 0.25f), new Vector3(0.46f, 0.16f, 0.28f), Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true));
            var blueB = B(go.transform, new Vector3(0.42f, 1.80f, 0.25f), new Vector3(0.46f, 0.16f, 0.28f), Palette.CreateMaterial(Palette.ArmourBlue, 0.9f, 0f, true));

            AddWheels(go.transform, ctrl, new[] {
                new Vector3(-1.05f, -0.02f, 1.38f), new Vector3(1.05f, -0.02f, 1.38f),
                new Vector3(-1.05f, -0.02f, -1.38f), new Vector3(1.05f, -0.02f, -1.38f)
            }, 0.92f, 0.20f, darkMat);

            var pv = go.AddComponent<PoliceVehicleController>();
            pv.unitKind = PoliceUnitKind.PatrolSUV;
            pv.redLight = redB.GetComponent<Renderer>();
            pv.blueLight = blueB.GetComponent<Renderer>();
            pv.chaseTarget = chaseTarget;
            pv.isActivePatrol = activePatrol;
            pv.chaseSpeed = 14.5f;
            return go;
        }

        private static GameObject SpawnSWATVan(Vector3 pos, float yaw, Transform parent, PlayerController chaseTarget, bool activePatrol)
        {
            var go = new GameObject("HeavySWATVan");
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 0.72f;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(2.6f, 2.5f, 6.2f); col.center = new Vector3(0f, 1.15f, 0f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 4500f; rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            var ctrl = go.AddComponent<BlockyCarController>();
            ctrl.displayName = "SWAT Riot Van";
            ctrl.acceleration = 22f; ctrl.maxForwardSpeed = 28f; ctrl.steerSpeed = 88f;
            var seat = new GameObject("SeatMount").transform;
            seat.SetParent(go.transform, false); seat.localPosition = new Vector3(-0.45f, 0.8f, 1.2f);
            ctrl.SeatMount = seat;

            Material armor = Palette.CreateMaterial(Palette.Hex("#1A202C"), 0.35f, 0.45f);
            Material stripe = Palette.CreateMaterial(Palette.ArmourBlue, 0.45f);
            Material dark = Palette.CreateMaterial(Palette.TireDark, 0.15f);
            Material chrome = Palette.CreateMaterial(Palette.ChromeSilver, 0.6f, 0.6f);
            Material glass = Palette.CreateMaterial(Palette.WindowGlass, 0.85f, 0.25f);

            B(go.transform, new Vector3(0f, 1.25f, 0f), new Vector3(2.55f, 2.1f, 5.9f), armor);
            B(go.transform, new Vector3(0f, 1.15f, 0f), new Vector3(2.60f, 0.26f, 5.7f), stripe);
            B(go.transform, new Vector3(0f, 1.65f, 2.96f), new Vector3(2.1f, 0.56f, 0.12f), glass);
            B(go.transform, new Vector3(0f, 0.60f, 3.10f), new Vector3(2.55f, 0.72f, 0.34f), chrome); // Heavy ram bumper!
            B(go.transform, new Vector3(0f, 2.40f, 1.2f), new Vector3(1.5f, 0.12f, 0.34f), dark);
            var redB = B(go.transform, new Vector3(-0.5f, 2.50f, 1.2f), new Vector3(0.55f, 0.20f, 0.30f), Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true));
            var blueB = B(go.transform, new Vector3(0.5f, 2.50f, 1.2f), new Vector3(0.55f, 0.20f, 0.30f), Palette.CreateMaterial(Palette.ArmourBlue, 0.9f, 0f, true));

            AddWheels(go.transform, ctrl, new[] {
                new Vector3(-1.32f, 0.10f, 1.95f), new Vector3(1.32f, 0.10f, 1.95f),
                new Vector3(-1.32f, 0.10f, -1.95f), new Vector3(1.32f, 0.10f, -1.95f)
            }, 1.15f, 0.28f, dark);

            var pv = go.AddComponent<PoliceVehicleController>();
            pv.unitKind = PoliceUnitKind.HeavySWATVan;
            pv.redLight = redB.GetComponent<Renderer>();
            pv.blueLight = blueB.GetComponent<Renderer>();
            pv.chaseTarget = chaseTarget;
            pv.isActivePatrol = activePatrol;
            pv.chaseSpeed = 12.0f;
            return go;
        }

        private static GameObject SpawnPoliceHeli(Vector3 pos, Transform parent, PlayerController chaseTarget)
        {
            var go = new GameObject("PoliceHelicopter");
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 22f;

            Material navy = Palette.CreateMaterial(Palette.Hex("#1A2E5A"), 0.45f);
            Material white = Palette.CreateMaterial(Palette.WallCream, 0.45f);
            Material glass = Palette.CreateMaterial(Palette.WindowGlass, 0.85f, 0.3f);
            Material dark = Palette.CreateMaterial(Palette.TireDark, 0.2f);
            Material beamMat = Palette.CreateMaterial(new Color(1f, 0.96f, 0.72f, 0.28f), 0.9f, 0f, true);

            B(go.transform, new Vector3(0f, 0f, 0f), new Vector3(2.2f, 1.6f, 3.6f), navy);
            B(go.transform, new Vector3(0f, -0.25f, 0f), new Vector3(2.24f, 0.32f, 3.4f), white);
            B(go.transform, new Vector3(0f, 0.18f, 1.85f), new Vector3(1.8f, 0.95f, 0.18f), glass);
            B(go.transform, new Vector3(0f, 0.25f, -3.2f), new Vector3(0.45f, 0.45f, 3.8f), navy);
            B(go.transform, new Vector3(-1.0f, -0.95f, 0f), new Vector3(0.18f, 0.16f, 3.4f), dark);
            B(go.transform, new Vector3(1.0f, -0.95f, 0f), new Vector3(0.18f, 0.16f, 3.4f), dark);
            var redB = B(go.transform, new Vector3(-0.6f, -0.82f, 1.6f), new Vector3(0.32f, 0.24f, 0.24f), Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true));
            var blueB = B(go.transform, new Vector3(0.6f, -0.82f, 1.6f), new Vector3(0.32f, 0.24f, 0.24f), Palette.CreateMaterial(Palette.ArmourBlue, 0.9f, 0f, true));

            var rotor = new GameObject("RotorPivot").transform;
            rotor.SetParent(go.transform, false); rotor.localPosition = new Vector3(0f, 1.0f, 0f);
            B(rotor, Vector3.zero, new Vector3(7.4f, 0.12f, 0.42f), dark);
            B(rotor, Vector3.zero, new Vector3(0.42f, 0.12f, 7.4f), dark);

            // Searchlight glow
            B(go.transform, new Vector3(0f, -0.95f, 1.75f), new Vector3(0.55f, 0.40f, 0.35f), beamMat);

            var pv = go.AddComponent<PoliceVehicleController>();
            pv.unitKind = PoliceUnitKind.PoliceHeli;
            pv.rotorPivot = rotor;
            pv.redLight = redB.GetComponent<Renderer>();
            pv.blueLight = blueB.GetComponent<Renderer>();
            pv.chaseTarget = chaseTarget;
            pv.isActivePatrol = true;
            return go;
        }

        private static GameObject SpawnPoliceTank(Vector3 pos, float yaw, Transform parent, PlayerController chaseTarget)
        {
            var go = new GameObject("PoliceArmoredTank");
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 0.72f;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(3.4f, 2.2f, 6.2f); col.center = new Vector3(0f, 0.9f, 0f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 12000f; rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            Material hull = Palette.CreateMaterial(Palette.Hex("#3A4638"), 0.28f, 0.35f);
            Material tread = Palette.CreateMaterial(Palette.TireDark, 0.12f);
            Material dark = Palette.CreateMaterial(Palette.Hex("#1E241E"), 0.25f);

            B(go.transform, new Vector3(0f, 0.68f, 0f), new Vector3(2.8f, 1.0f, 5.8f), hull);
            B(go.transform, new Vector3(-1.45f, 0.35f, 0f), new Vector3(0.75f, 0.95f, 6.1f), tread);
            B(go.transform, new Vector3(1.45f, 0.35f, 0f), new Vector3(0.75f, 0.95f, 6.1f), tread);

            var turret = new GameObject("TurretPivot").transform;
            turret.SetParent(go.transform, false); turret.localPosition = new Vector3(0f, 1.48f, -0.2f);
            B(turret, Vector3.zero, new Vector3(2.2f, 0.85f, 2.6f), hull);
            B(turret, new Vector3(0f, 0.10f, 2.95f), new Vector3(0.28f, 0.28f, 3.8f), dark); // Cannon barrel!
            var redB = B(turret, new Vector3(-0.6f, 0.55f, 0f), new Vector3(0.35f, 0.20f, 0.35f), Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true));
            var blueB = B(turret, new Vector3(0.6f, 0.55f, 0f), new Vector3(0.35f, 0.20f, 0.35f), Palette.CreateMaterial(Palette.ArmourBlue, 0.9f, 0f, true));

            var pv = go.AddComponent<PoliceVehicleController>();
            pv.unitKind = PoliceUnitKind.PoliceTank;
            pv.turretPivot = turret;
            pv.redLight = redB.GetComponent<Renderer>();
            pv.blueLight = blueB.GetComponent<Renderer>();
            pv.chaseTarget = chaseTarget;
            pv.isActivePatrol = true;
            pv.chaseSpeed = 8.5f;
            return go;
        }

        private static void AddWheels(Transform parent, BlockyCarController ctrl, Vector3[] ws, float diam, float halfW, Material mat)
        {
            ctrl.wheels = new Transform[ws.Length];
            for (int i = 0; i < ws.Length; i++)
            {
                var wp = new GameObject($"PW_{i}").transform;
                wp.SetParent(parent, false); wp.localPosition = ws[i];
                var tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tire.transform.SetParent(wp, false); tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tire.transform.localScale = new Vector3(diam, halfW, diam);
                tire.GetComponent<Renderer>().sharedMaterial = mat;
                Destroy(tire.GetComponent<Collider>());
                ctrl.wheels[i] = wp;
            }
        }

        private static GameObject B(Transform p, Vector3 pos, Vector3 scale, Material m)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.transform.SetParent(p, false); c.transform.localPosition = pos; c.transform.localScale = scale;
            c.GetComponent<Renderer>().sharedMaterial = m;
            Destroy(c.GetComponent<Collider>());
            return c;
        }
    }
}