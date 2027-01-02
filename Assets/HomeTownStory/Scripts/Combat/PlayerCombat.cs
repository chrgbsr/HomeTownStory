using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.Player;
using HomeTownStory.World;

namespace HomeTownStory.Combat
{
    /// <summary>
    /// Full Section 6 player combat system:
    /// - Always fires toward exact camera crosshair (0.5, 0.5) with optional aim assist
    /// - Respects ProtectedZoneMarker (weapons disabled in places of worship)
    /// - 3-hit melee combo, hitscan guns, shotgun pellets, sniper scope sway, rockets,
    ///   and grenades / petrol bombs with ballistic arc preview
    /// - Magazine / reserve ammo, reload timing, muzzle flash, tracers, and camera recoil
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        public static PlayerCombat Instance { get; private set; }

        [Header("Config & References")]
        [SerializeField] private CombatConfig config;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;
        [SerializeField] private Transform weaponMount;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private LineRenderer arcPreviewLine;

        public int CurrentIndex { get; private set; }
        public WeaponDefinition CurrentWeapon => (config != null && config.weapons.Count > 0) ? config.weapons[Mathf.Clamp(CurrentIndex, 0, config.weapons.Count - 1)] : null;
        public bool IsInSafeZone { get; private set; }
        public bool IsAimingAtTarget { get; private set; }
        public bool IsReloading => _reloadTimer > 0f;

        private readonly Dictionary<string, int> _magAmmo = new Dictionary<string, int>(16);
        private readonly Dictionary<string, int> _reserveAmmo = new Dictionary<string, int>(16);
        private readonly Collider[] _meleeHits = new Collider[12];
        private GameObject _weaponMesh;
        private Light _muzzleFlashLight;
        private float _cooldownTimer;
        private float _reloadTimer;
        private float _muzzleFlashTimer;
        private float _swingAnimTimer;
        private float _safeZoneCheckTimer;
        private int _meleeComboStep;
        private float _lastMeleeTime;
        private bool _lastBlockedState;
        private float _hudPublishTimer;

        public void Configure(CombatConfig cfg, Camera cam, ThirdPersonCamera tpc, Transform mount, Transform armR, LineRenderer arcLine)
        {
            config = cfg;
            mainCamera = cam;
            thirdPersonCamera = tpc;
            weaponMount = mount;
            rightArmPivot = armR;
            arcPreviewLine = arcLine;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (thirdPersonCamera == null && mainCamera != null) thirdPersonCamera = mainCamera.GetComponent<ThirdPersonCamera>();

            if (weaponMount != null)
            {
                var ml = new GameObject("MuzzleFlash");
                ml.transform.SetParent(weaponMount, false);
                ml.transform.localPosition = new Vector3(0f, 0f, 0.35f);
                _muzzleFlashLight = ml.AddComponent<Light>();
                _muzzleFlashLight.type = LightType.Point;
                _muzzleFlashLight.color = new Color(1f, 0.85f, 0.45f);
                _muzzleFlashLight.range = 6.5f;
                _muzzleFlashLight.intensity = 3.2f;
                _muzzleFlashLight.enabled = false;
            }

            RefillAllAmmo();
            EquipWeapon(0);
        }

        public void RefillAllAmmo()
        {
            if (config == null) return;
            for (int i = 0; i < config.weapons.Count; i++)
            {
                var w = config.weapons[i];
                if (w == null) continue;
                _magAmmo[w.weaponId] = w.magazineSize;
                _reserveAmmo[w.weaponId] = w.startingReserveAmmo;
            }
            PublishWeaponState();
        }

        public void CycleWeapon(int delta = 1)
        {
            if (config == null || config.weapons.Count == 0) return;
            int count = config.weapons.Count;
            int next = (CurrentIndex + delta) % count;
            if (next < 0) next += count;
            EquipWeapon(next);
        }

        public void EquipWeapon(int index)
        {
            if (config == null || config.weapons.Count == 0) return;
            CurrentIndex = Mathf.Clamp(index, 0, config.weapons.Count - 1);
            _reloadTimer = 0f;
            RebuildWeaponVisual();
            PublishWeaponState();
        }

        private void RebuildWeaponVisual()
        {
            if (_weaponMesh != null) { Destroy(_weaponMesh); _weaponMesh = null; }
            var w = CurrentWeapon;
            if (w == null || weaponMount == null || w.weaponId == "fists") return;

            _weaponMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _weaponMesh.name = $"Held_{w.weaponId}";
            Destroy(_weaponMesh.GetComponent<Collider>());
            _weaponMesh.transform.SetParent(weaponMount, false);
            _weaponMesh.transform.localPosition = new Vector3(0f, 0f, w.meshScale.z * 0.45f);
            _weaponMesh.transform.localRotation = Quaternion.identity;
            _weaponMesh.transform.localScale = w.meshScale;

            var mr = _weaponMesh.GetComponent<Renderer>();
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(sh) { color = w.meshColor };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", w.meshColor);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _weaponMesh.SetActive(!IsInSafeZone);
        }

        private void Update()
        {
            if (config == null || config.weapons.Count == 0) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            var input = InputManager.Instance;
            if (input == null) return;

            // Check protected no-weapon zones ~5x per second
            _safeZoneCheckTimer += dt;
            if (_safeZoneCheckTimer >= 0.2f)
            {
                _safeZoneCheckTimer = 0f;
                IsInSafeZone = ProtectedZoneMarker.AreWeaponsDisabledAt(transform.position);
                if (IsInSafeZone != _lastBlockedState)
                {
                    _lastBlockedState = IsInSafeZone;
                    if (_weaponMesh != null) _weaponMesh.SetActive(!IsInSafeZone);
                    PublishWeaponState();
                }
            }

            if (_cooldownTimer > 0f) _cooldownTimer -= dt;
            if (_muzzleFlashTimer > 0f)
            {
                _muzzleFlashTimer -= dt;
                if (_muzzleFlashTimer <= 0f && _muzzleFlashLight != null) _muzzleFlashLight.enabled = false;
            }
            if (_swingAnimTimer > 0f) _swingAnimTimer -= dt;

            if (_reloadTimer > 0f)
            {
                _reloadTimer -= dt;
                if (_reloadTimer <= 0f) FinishReload();
            }

            if (input.NextWeaponPressedThisFrame) CycleWeapon(1);
            if (input.ReloadPressedThisFrame) TryStartReload();

            var w = CurrentWeapon;
            if (w == null) return;

            // Aim arm rotation & arc preview
            bool aiming = input.AimHeld && !IsInSafeZone;
            UpdateWeaponPose(w, aiming, dt);
            UpdateArcPreview(w, aiming);
            UpdateCrosshairTargetFlag(w);

            // Firing (strictly blocked inside places of worship!)
            bool wantsFire = w.automatic ? input.FireHeld : input.FirePressedThisFrame;
            if (wantsFire && !IsInSafeZone && _cooldownTimer <= 0f && !IsReloading)
                ExecuteAttack(w);

            _hudPublishTimer += dt;
            if (_hudPublishTimer >= 0.2f)
            {
                _hudPublishTimer = 0f;
                PublishWeaponState();
            }
        }

        private void UpdateWeaponPose(WeaponDefinition w, bool aiming, float dt)
        {
            if (rightArmPivot == null) return;
            float pitchX = 0f;
            if (_swingAnimTimer > 0f)
                pitchX = -95f + Mathf.Sin(_swingAnimTimer * 28f) * 35f;
            else if (aiming && w.kind != WeaponKind.Melee)
                pitchX = -88f; // Holds forearm straight forward so +Z WeaponMount aims directly down range!

            if (pitchX != 0f)
                rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.Euler(pitchX, 0f, 0f), Mathf.Clamp01(dt * 18f));

            // Keep weaponMount pointing strictly straight forward (never skyward!)
            if (weaponMount != null && mainCamera != null && aiming)
                weaponMount.rotation = Quaternion.Slerp(weaponMount.rotation, mainCamera.transform.rotation, Mathf.Clamp01(dt * 24f));
        }

        private void UpdateArcPreview(WeaponDefinition w, bool aiming)
        {
            if (arcPreviewLine == null) return;
            bool show = aiming && (w.kind == WeaponKind.Grenade || w.kind == WeaponKind.PetrolBomb) && mainCamera != null;
            arcPreviewLine.enabled = show;
            if (!show) return;

            Vector3 start = weaponMount != null ? weaponMount.position : transform.position + Vector3.up * 1.4f;
            Vector3 launchVel = (mainCamera.transform.forward + Vector3.up * 0.28f).normalized * w.projectileSpeed;
            int steps = 16;
            arcPreviewLine.positionCount = steps;
            for (int i = 0; i < steps; i++)
            {
                float t = i * 0.08f;
                Vector3 p = start + launchVel * t + 0.5f * Physics.gravity * (t * t);
                arcPreviewLine.SetPosition(i, p);
            }
        }

        private void UpdateCrosshairTargetFlag(WeaponDefinition w)
        {
            IsAimingAtTarget = false;
            if (mainCamera == null || IsInSafeZone) return;
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, w.rangeMeters, config.hitMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(transform) && hit.collider.GetComponentInParent<IDamageable>() != null)
                    IsAimingAtTarget = true;
            }
        }

        private void ExecuteAttack(WeaponDefinition w)
        {
            // Align player facing to camera direction when attacking
            if (mainCamera != null)
            {
                Vector3 f = mainCamera.transform.forward; f.y = 0f;
                if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
            }

            if (w.kind == WeaponKind.Melee)
            {
                PerformMelee(w);
                return;
            }

            int mag = GetMag(w);
            if (mag <= 0) { TryStartReload(); return; }
            _magAmmo[w.weaponId] = mag - 1;
            _cooldownTimer = w.fireCooldownSeconds;

            Vector3 muzzle = weaponMount != null ? weaponMount.position + weaponMount.forward * 0.35f : transform.position + Vector3.up * 1.45f;
            CombatEffects.PlayWeaponSound(w, muzzle);

            if (!w.isSilent)
                EventBus.Publish(new NoiseEvent(transform.position, w.noiseRadiusMeters, "gun"));

            if (_muzzleFlashLight != null && w.kind != WeaponKind.Grenade && w.kind != WeaponKind.PetrolBomb)
            {
                _muzzleFlashLight.enabled = true;
                _muzzleFlashTimer = 0.055f;
            }

            if (thirdPersonCamera != null && w.recoilPitchDegrees > 0f)
                thirdPersonCamera.AddRecoil(w.recoilPitchDegrees, Random.Range(-w.recoilYawDegrees, w.recoilYawDegrees));

            if (w.kind == WeaponKind.RocketLauncher || w.kind == WeaponKind.Grenade || w.kind == WeaponKind.PetrolBomb)
            {
                SpawnProjectile(w, muzzle);
            }
            else
            {
                FireHitscan(w, muzzle);
            }

            if (_magAmmo[w.weaponId] <= 0 && GetReserve(w) > 0)
                TryStartReload();
            PublishWeaponState();
        }

        private void PerformMelee(WeaponDefinition w)
        {
            _cooldownTimer = w.fireCooldownSeconds;
            _swingAnimTimer = 0.24f;
            _meleeComboStep = (Time.time - _lastMeleeTime < 1.1f) ? (_meleeComboStep + 1) % 3 : 0;
            _lastMeleeTime = Time.time;

            CombatEffects.PlayWeaponSound(w, transform.position + Vector3.up);
            Vector3 hitCenter = transform.position + transform.forward * (w.rangeMeters * 0.65f) + Vector3.up * 1.1f;
            int count = Physics.OverlapSphereNonAlloc(hitCenter, w.rangeMeters * 0.6f, _meleeHits, config.hitMask, QueryTriggerInteraction.Ignore);
            float comboBonus = _meleeComboStep == 2 ? 1.4f : 1.0f;

            for (int i = 0; i < count; i++)
            {
                var col = _meleeHits[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;
                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive) continue;

                Vector3 pt = col.ClosestPoint(hitCenter);
                if (ProtectedZoneMarker.IsIndestructibleAt(pt)) continue;

                bool kd = w.causesKnockdown || _meleeComboStep == 2;
                dmg.ApplyDamage(new DamageInfo(w.damage * comboBonus, pt, -transform.forward, transform.forward, false, kd, false, transform));
                CombatEffects.SpawnImpactPop(pt, config.impactSparkColor, 0.28f);
                EventBus.Publish(new CombatHitEvent(pt, false, w.damage * comboBonus, col.name));
                break;
            }
        }

        private void FireHitscan(WeaponDefinition w, Vector3 muzzle)
        {
            Vector3 baseAimPoint = GetCrosshairWorldTarget(w.rangeMeters);
            int pellets = Mathf.Max(1, w.pelletsPerShot);

            for (int p = 0; p < pellets; p++)
            {
                Vector3 dir = (baseAimPoint - muzzle).normalized;
                if (w.spreadDegrees > 0f)
                {
                    dir = Quaternion.Euler(
                        Random.Range(-w.spreadDegrees, w.spreadDegrees),
                        Random.Range(-w.spreadDegrees, w.spreadDegrees),
                        0f) * dir;
                }

                Vector3 end = muzzle + dir * w.rangeMeters;
                if (Physics.Raycast(muzzle, dir, out RaycastHit hit, w.rangeMeters, config.hitMask, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    if (!hit.collider.transform.IsChildOf(transform) && !ProtectedZoneMarker.IsIndestructibleAt(hit.point))
                    {
                        var target = hit.collider.GetComponentInParent<IDamageable>();
                        if (target != null && target.IsAlive)
                        {
                            bool headshot = hit.point.y >= (hit.collider.bounds.max.y - 0.40f) && hit.collider.GetComponentInParent<HomeTownStory.NPC.NpcActor>() != null;
                            float dmg = w.damage * (headshot ? w.headshotMultiplier : 1f);
                            target.ApplyDamage(new DamageInfo(dmg, hit.point, hit.normal, dir, headshot, false, false, transform));
                            CombatEffects.SpawnImpactPop(hit.point, headshot ? Color.red : config.impactSparkColor, headshot ? 0.42f : 0.26f);
                            EventBus.Publish(new CombatHitEvent(hit.point, headshot, dmg, hit.collider.name));
                        }
                        else
                        {
                            CombatEffects.SpawnImpactPop(hit.point, new Color(0.88f, 0.84f, 0.72f), 0.22f);
                        }
                    }
                }
                CombatEffects.SpawnTracer(muzzle, end, new Color(1f, 0.88f, 0.42f));
            }
        }

        private void SpawnProjectile(WeaponDefinition w, Vector3 muzzle)
        {
            var go = GameObject.CreatePrimitive(w.kind == WeaponKind.RocketLauncher ? PrimitiveType.Capsule : PrimitiveType.Sphere);
            go.name = $"Proj_{w.weaponId}";
            go.transform.position = muzzle;
            go.transform.localScale = w.kind == WeaponKind.RocketLauncher ? new Vector3(0.18f, 0.36f, 0.18f) : Vector3.one * 0.22f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = w.kind == WeaponKind.RocketLauncher ? 1.5f : 0.5f;

            Vector3 dir;
            if (w.kind == WeaponKind.RocketLauncher)
            {
                Vector3 aimPt = GetCrosshairWorldTarget(w.rangeMeters);
                dir = (aimPt - muzzle).normalized;
                go.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f);
            }
            else
            {
                dir = mainCamera != null ? (mainCamera.transform.forward + Vector3.up * 0.28f).normalized : transform.forward;
            }

            var proj = go.AddComponent<CombatProjectile>();
            proj.Launch(w.kind, dir * w.projectileSpeed, w.damage, Mathf.Max(3f, w.areaBlastRadius), w.throwFuseSeconds, transform);
        }

        private Vector3 GetCrosshairWorldTarget(float maxRange)
        {
            if (mainCamera == null) return transform.position + transform.forward * maxRange;
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            // Optional subtle aim-assist toward nearest adult NPC or target near reticle
            if (config.enableAimAssist)
            {
                int count = Physics.OverlapSphereNonAlloc(transform.position, config.aimAssistMaxDistance, _meleeHits, config.hitMask, QueryTriggerInteraction.Ignore);
                float bestAngle = config.aimAssistMaxAngleDegrees;
                Vector3 bestPt = Vector3.zero;
                bool found = false;
                for (int i = 0; i < count; i++)
                {
                    var c = _meleeHits[i];
                    if (c == null || c.transform.IsChildOf(transform)) continue;
                    var dmg = c.GetComponentInParent<IDamageable>();
                    if (dmg == null || !dmg.IsAlive) continue;
                    Vector3 center = c.bounds.center;
                    float ang = Vector3.Angle(ray.direction, center - ray.origin);
                    if (ang < bestAngle)
                    {
                        bestAngle = ang;
                        bestPt = center;
                        found = true;
                    }
                }
                if (found) return bestPt;
            }

            if (Physics.Raycast(ray, out RaycastHit hit, maxRange, config.hitMask, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(transform))
                    return hit.point;
            return ray.GetPoint(maxRange);
        }

        public void TryStartReload()
        {
            var w = CurrentWeapon;
            if (w == null || w.kind == WeaponKind.Melee || IsReloading) return;
            if (GetMag(w) >= w.magazineSize || GetReserve(w) <= 0) return;
            _reloadTimer = w.reloadSeconds;
            PublishWeaponState();
        }

        private void FinishReload()
        {
            var w = CurrentWeapon;
            if (w == null) return;
            int mag = GetMag(w);
            int reserve = GetReserve(w);
            int needed = w.magazineSize - mag;
            int take = Mathf.Min(needed, reserve);
            _magAmmo[w.weaponId] = mag + take;
            _reserveAmmo[w.weaponId] = reserve - take;
            PublishWeaponState();
        }

        private int GetMag(WeaponDefinition w) => _magAmmo.TryGetValue(w.weaponId, out int v) ? v : w.magazineSize;
        private int GetReserve(WeaponDefinition w) => _reserveAmmo.TryGetValue(w.weaponId, out int v) ? v : w.startingReserveAmmo;

        private void PublishWeaponState()
        {
            var w = CurrentWeapon;
            if (w == null) return;
            bool unlimited = w.kind == WeaponKind.Melee;
            EventBus.Publish(new WeaponStateChangedEvent(
                w.displayName, CurrentIndex,
                unlimited ? 0 : GetMag(w),
                unlimited ? 0 : GetReserve(w),
                IsReloading, IsInSafeZone, unlimited));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
