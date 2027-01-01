using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.Systems;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Flashing Red/Blue rooftop Police Siren lightbar + optional Police Patrol chase SUV!
    /// Drives automatically when Wanted Stars > 0, plays wailing siren SFX!
    /// </summary>
    public class PoliceVehicleController : MonoBehaviour
    {
        public Renderer redLight;
        public Renderer blueLight;
        public PlayerController chaseTarget;
        public bool isActivePatrol;
        public float chaseSpeed = 14f;

        private Rigidbody _rb;
        private BlockyCarController _carCtrl;
        private Material _redOn, _redOff, _blueOn, _blueOff;
        private float _blinkTimer;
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
                    _blinkTimer = 0.18f;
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

            if (isActivePatrol && chaseTarget != null && wanted && _rb != null && (_carCtrl == null || !_carCtrl.HasDriver))
            {
                Vector3 to = chaseTarget.transform.position - transform.position; to.y = 0f;
                float dist = to.magnitude;
                if (dist > 7.5f)
                {
                    Vector3 d = to / dist;
#if UNITY_6000_0_OR_NEWER
                    _rb.linearVelocity = new Vector3(d.x * chaseSpeed, _rb.linearVelocity.y, d.z * chaseSpeed);
#else
                    _rb.velocity = new Vector3(d.x * chaseSpeed, _rb.velocity.y, d.z * chaseSpeed);
#endif
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f);
                }
            }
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
            B(go.transform, new Vector3(0f, 0.44f, 0f), new Vector3(2.09f, 0.22f, 4.20f), navyMat); // Police side stripe
            B(go.transform, new Vector3(0f, 1.24f, -0.22f), new Vector3(1.90f, 0.84f, 2.95f), whiteMat);
            B(go.transform, new Vector3(0f, 1.26f, 1.26f), new Vector3(1.66f, 0.56f, 0.10f), glassMat);
            B(go.transform, new Vector3(0f, 1.26f, -1.70f), new Vector3(1.64f, 0.52f, 0.10f), glassMat);
            B(go.transform, new Vector3(0f, 0.34f, 2.22f), new Vector3(1.85f, 0.44f, 0.18f), chrome); // Bullbar!
            B(go.transform, new Vector3(0f, 0.56f, 2.19f), new Vector3(0.96f, 0.28f, 0.08f), darkMat); // Front grille
            B(go.transform, new Vector3(0f, 0.24f, 2.21f), new Vector3(0.62f, 0.16f, 0.04f), whiteMat); // Front plate
            B(go.transform, new Vector3(0f, 0.24f, -2.20f), new Vector3(0.62f, 0.16f, 0.04f), whiteMat); // Rear plate
            B(go.transform, new Vector3(-1.02f, 1.02f, 0.95f), new Vector3(0.24f, 0.16f, 0.14f), darkMat); // Side mirror L
            B(go.transform, new Vector3(1.02f, 1.02f, 0.95f), new Vector3(0.24f, 0.16f, 0.14f), darkMat); // Side mirror R
            B(go.transform, new Vector3(-0.96f, 1.24f, -0.22f), new Vector3(0.06f, 0.54f, 2.35f), glassMat); // Side window L
            B(go.transform, new Vector3(0.96f, 1.24f, -0.22f), new Vector3(0.06f, 0.54f, 2.35f), glassMat); // Side window R
            B(go.transform, new Vector3(0f, 1.70f, -0.65f), new Vector3(1.42f, 0.08f, 1.40f), darkMat); // Roof carrier
            B(go.transform, new Vector3(0f, 0.72f, -2.26f), new Vector3(0.86f, 0.86f, 0.26f), darkMat); // Spare tire
            B(go.transform, new Vector3(-0.68f, 0.52f, 2.20f), new Vector3(0.38f, 0.24f, 0.10f), lightMat);
            B(go.transform, new Vector3(0.68f, 0.52f, 2.20f), new Vector3(0.38f, 0.24f, 0.10f), lightMat);
            B(go.transform, new Vector3(-0.68f, 0.56f, -2.19f), new Vector3(0.36f, 0.22f, 0.08f), Palette.CreateMaterial(Palette.TailLightRed, 0.5f, 0f, true));
            B(go.transform, new Vector3(0.68f, 0.56f, -2.19f), new Vector3(0.36f, 0.22f, 0.08f), Palette.CreateMaterial(Palette.TailLightRed, 0.5f, 0f, true));

            // Flashing red/blue rooftop lightbar
            B(go.transform, new Vector3(0f, 1.72f, 0.25f), new Vector3(1.25f, 0.10f, 0.30f), darkMat);
            var redB = B(go.transform, new Vector3(-0.42f, 1.80f, 0.25f), new Vector3(0.46f, 0.16f, 0.28f), Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true));
            var blueB = B(go.transform, new Vector3(0.42f, 1.80f, 0.25f), new Vector3(0.46f, 0.16f, 0.28f), Palette.CreateMaterial(Palette.ArmourBlue, 0.9f, 0f, true));

            // Wheels
            Vector3[] ws = { new Vector3(-1.05f, -0.02f, 1.38f), new Vector3(1.05f, -0.02f, 1.38f), new Vector3(-1.05f, -0.02f, -1.38f), new Vector3(1.05f, -0.02f, -1.38f) };
            ctrl.wheels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var wp = new GameObject($"PW_{i}").transform;
                wp.SetParent(go.transform, false); wp.localPosition = ws[i];
                var tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tire.transform.SetParent(wp, false); tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tire.transform.localScale = new Vector3(0.92f, 0.20f, 0.92f);
                tire.GetComponent<Renderer>().sharedMaterial = darkMat;
                Destroy(tire.GetComponent<Collider>());
                ctrl.wheels[i] = wp;
            }

            var pv = go.AddComponent<PoliceVehicleController>();
            pv.redLight = redB.GetComponent<Renderer>();
            pv.blueLight = blueB.GetComponent<Renderer>();
            pv.chaseTarget = chaseTarget;
            pv.isActivePatrol = activePatrol;
            return go;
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
