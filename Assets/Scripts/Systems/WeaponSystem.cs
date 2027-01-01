using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.Vehicles;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Systems
{
    public enum WeaponKind { Fist = 0, Pistol = 1, SMG = 2, Shotgun = 3, Launcher = 4, Grenade = 5, Sniper = 7, StickyBomb = 8 }

    /// <summary>
    /// Sticky Charge Projectile: sticks directly onto vehicles/walls on impact,
    /// blinks rapidly, and detonates with a massive shockwave!
    /// </summary>
    public class StickyBombProjectile : MonoBehaviour
    {
        public float fuseSeconds = 3.2f;
        public float damage = 140f;
        public float blastRadius = 8.5f;
        private bool _stuck;
        private Rigidbody _rb;
        private Renderer _rend;
        private Material _onMat, _offMat;
        private float _blink;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rend = GetComponent<Renderer>();
            _onMat = Palette.CreateMaterial(Palette.CarRed, 0.95f, 0f, true);
            _offMat = Palette.CreateMaterial(Palette.SafehouseGreen, 0.8f, 0f, true);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_stuck) return;
            _stuck = true;
            if (_rb != null)
            {
                _rb.isKinematic = true;
                Destroy(GetComponent<Collider>());
            }
            transform.SetParent(collision.collider.transform, true);
            AudioManager.Instance?.PlayClick();
        }

        private void Update()
        {
            fuseSeconds -= Time.deltaTime;
            _blink -= Time.deltaTime;
            if (_blink <= 0f && _rend != null)
            {
                _blink = fuseSeconds < 0.9f ? 0.08f : 0.25f;
                _rend.sharedMaterial = (_rend.sharedMaterial == _onMat) ? _offMat : _onMat;
            }
            if (fuseSeconds <= 0f)
            {
                WeaponSystem.SpawnExplosionAt(transform.position, blastRadius, damage, true);
                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// Individual Physical Rocket Projectile: flies straight, accelerates with
    /// smoke/fire trail cubes, and detonates on impact with ANY solid surface!
    /// </summary>
    public class RocketProjectile : MonoBehaviour
    {
        public float speed = 36f;
        public float damage = 130f;
        public float blastRadius = 8.5f;
        public Transform ignoreRoot;
        private float _life = 4.5f;
        private float _trailTimer;

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f) { Detonate(); return; }

            float step = speed * Time.deltaTime;
            if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, step + 0.4f))
            {
                if (ignoreRoot == null || !hit.collider.transform.IsChildOf(ignoreRoot))
                {
                    transform.position = hit.point;
                    Detonate();
                    return;
                }
            }

            transform.position += transform.forward * step;
            _trailTimer -= Time.deltaTime;
            if (_trailTimer <= 0f)
            {
                _trailTimer = 0.045f;
                WeaponSystem.SpawnComicBurst(transform.position - transform.forward * 0.6f, Palette.ShadowSlate, 1);
            }
        }

        private void Detonate()
        {
            WeaponSystem.SpawnExplosionAt(transform.position, blastRadius, damage, true);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Individual Physical Bouncing Grenade: real Rigidbody arc throw,
    /// bounces off ground & walls with blinking red fuse, then explodes!
    /// </summary>
    public class GrenadeProjectile : MonoBehaviour
    {
        public float fuseSeconds = 2.2f;
        public float damage = 115f;
        public float blastRadius = 7.5f;
        private Renderer _rend;
        private Material _onMat, _offMat;
        private float _blink;

        private void Awake()
        {
            _rend = GetComponent<Renderer>();
            _onMat = Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true);
            _offMat = Palette.CreateMaterial(Palette.Hex("#4B5B38"), 0.25f);
        }

        private void Update()
        {
            fuseSeconds -= Time.deltaTime;
            _blink -= Time.deltaTime;
            if (_blink <= 0f && _rend != null)
            {
                _blink = fuseSeconds < 0.7f ? 0.08f : 0.22f;
                _rend.sharedMaterial = (_rend.sharedMaterial == _onMat) ? _offMat : _onMat;
            }
            if (fuseSeconds <= 0f)
            {
                WeaponSystem.SpawnExplosionAt(transform.position, blastRadius, damage, true);
                Destroy(gameObject);
            }
        }
    }

    /// <summary>
    /// Complete Weapon & Combat Engine with dedicated, realistic individual logic
    /// for EVERY weapon:
    /// - Fist: 3-hit combo (Jab -> Cross -> Heavy Hook knockback)
    /// - Pistol: semi-auto precision + fast tracer + 12-round mag + reload
    /// - SMG: rapid spray with spread + tracers + 30-round mag + reload
    /// - Shotgun: 6 individual spread pellets + heavy knockback + 6-round mag
    /// - Rocket Launcher: physical flying RocketProjectile with smoke trail
    /// - Grenade: physical bouncing GrenadeProjectile with blinking fuse
    /// Places of Worship (Temple/PlaceOfWorship) are strictly protected!
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        public static WeaponSystem Instance { get; private set; }
        public WeaponKind CurrentWeapon { get; private set; } = WeaponKind.Fist;
        public List<WeaponKind> OwnedWeapons = new List<WeaponKind> { WeaponKind.Fist };
        public Dictionary<WeaponKind, int> ReserveAmmo = new Dictionary<WeaponKind, int>();
        public Dictionary<WeaponKind, int> MagAmmo = new Dictionary<WeaponKind, int>();
        public bool IsReloading { get; private set; }

        private PlayerController _player;
        private float _cooldown;
        private float _reloadTimer;
        private int _comboStep;
        private float _comboResetTimer;

        public void Initialize(PlayerController player)
        {
            Instance = this;
            _player = player;
            if (!OwnedWeapons.Contains(WeaponKind.Fist)) OwnedWeapons.Add(WeaponKind.Fist);
        }

        private int GetMagCapacity(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Pistol: return 12;
                case WeaponKind.SMG: return 30;
                case WeaponKind.Shotgun: return 6;
                case WeaponKind.Launcher: return 1;
                case WeaponKind.Grenade: return 1;
                case WeaponKind.Sniper: return 5;
                case WeaponKind.StickyBomb: return 1;
                default: return 0;
            }
        }

        private float GetReloadDuration(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Pistol: return 1.0f;
                case WeaponKind.SMG: return 1.45f;
                case WeaponKind.Shotgun: return 1.75f;
                case WeaponKind.Launcher: return 2.1f;
                case WeaponKind.Sniper: return 1.9f;
                default: return 0.7f;
            }
        }

        public void UnlockAllWeapons()
        {
            WeaponKind[] all = { WeaponKind.Fist, WeaponKind.Pistol, WeaponKind.SMG, WeaponKind.Shotgun, WeaponKind.Launcher, WeaponKind.Grenade, WeaponKind.Sniper, WeaponKind.StickyBomb };
            foreach (var w in all)
            {
                if (!OwnedWeapons.Contains(w)) OwnedWeapons.Add(w);
                int cap = GetMagCapacity(w);
                MagAmmo[w] = cap;
                ReserveAmmo[w] = (w == WeaponKind.Grenade || w == WeaponKind.StickyBomb) ? 14 : (w == WeaponKind.Launcher ? 12 : (w == WeaponKind.Sniper ? 40 : 180));
            }
            if (CurrentWeapon == WeaponKind.Fist) CurrentWeapon = WeaponKind.Pistol;
            IsReloading = false;
            _player?.CharacterVisual?.EquipWeaponVisual((int)CurrentWeapon);
            AudioManager.Instance?.PlayIntroChime();
        }

        public void BuyWeapon(WeaponKind kind, int cost, int ammoPack)
        {
            if (SaveManager.Data.money < cost) return;
            SaveManager.Data.money -= cost;
            if (!OwnedWeapons.Contains(kind)) OwnedWeapons.Add(kind);
            ReserveAmmo[kind] = (ReserveAmmo.ContainsKey(kind) ? ReserveAmmo[kind] : 0) + ammoPack;
            if (!MagAmmo.ContainsKey(kind) || MagAmmo[kind] <= 0)
            {
                int cap = GetMagCapacity(kind);
                int take = Mathf.Min(cap, ReserveAmmo[kind]);
                MagAmmo[kind] = take;
                ReserveAmmo[kind] -= take;
            }
            CurrentWeapon = kind;
            IsReloading = false;
            _player?.CharacterVisual?.EquipWeaponVisual((int)CurrentWeapon);
            SaveManager.Save();
            AudioManager.Instance?.PlayClick();
        }

        public void AddAmmoToOwned(int amount)
        {
            foreach (var w in OwnedWeapons)
            {
                if (w == WeaponKind.Fist) continue;
                ReserveAmmo[w] = (ReserveAmmo.ContainsKey(w) ? ReserveAmmo[w] : 0) + amount;
            }
        }

        public void CycleWeapon()
        {
            if (OwnedWeapons.Count == 0) return;
            IsReloading = false;
            int idx = OwnedWeapons.IndexOf(CurrentWeapon);
            CurrentWeapon = OwnedWeapons[(idx + 1) % OwnedWeapons.Count];
            _player?.CharacterVisual?.EquipWeaponVisual((int)CurrentWeapon);
            AudioManager.Instance?.PlayClick();
        }

        public void ReloadCurrentWeapon()
        {
            if (CurrentWeapon == WeaponKind.Fist || CurrentWeapon == WeaponKind.Grenade || IsReloading) return;
            int cap = GetMagCapacity(CurrentWeapon);
            int cur = MagAmmo.ContainsKey(CurrentWeapon) ? MagAmmo[CurrentWeapon] : 0;
            int res = ReserveAmmo.ContainsKey(CurrentWeapon) ? ReserveAmmo[CurrentWeapon] : 0;
            if (cur >= cap || res <= 0) return;
            IsReloading = true;
            _reloadTimer = GetReloadDuration(CurrentWeapon);
            AudioManager.Instance?.PlayClick();
        }

        public string GetWeaponLabel()
        {
            if (CurrentWeapon == WeaponKind.Fist) return "PUNCH";
            if (IsReloading) return "RELOAD...";
            int mag = MagAmmo.ContainsKey(CurrentWeapon) ? MagAmmo[CurrentWeapon] : 0;
            int res = ReserveAmmo.ContainsKey(CurrentWeapon) ? ReserveAmmo[CurrentWeapon] : 0;
            if (CurrentWeapon == WeaponKind.Grenade) return $"GRENADE ({mag + res})";
            return $"{CurrentWeapon.ToString().ToUpperInvariant()} {mag}/{res}";
        }

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= Time.deltaTime;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }
            if (IsReloading)
            {
                _reloadTimer -= Time.deltaTime;
                if (_reloadTimer <= 0f)
                {
                    IsReloading = false;
                    int cap = GetMagCapacity(CurrentWeapon);
                    int cur = MagAmmo.ContainsKey(CurrentWeapon) ? MagAmmo[CurrentWeapon] : 0;
                    int res = ReserveAmmo.ContainsKey(CurrentWeapon) ? ReserveAmmo[CurrentWeapon] : 0;
                    int fill = Mathf.Min(cap - cur, res);
                    MagAmmo[CurrentWeapon] = cur + fill;
                    ReserveAmmo[CurrentWeapon] = res - fill;
                    AudioManager.Instance?.PlayClick();
                }
            }
        }

        public void TriggerAttack()
        {
            if (_player == null || _player.IsInVehicle || _player.IsSwimming || _cooldown > 0f || IsReloading) return;

            var cam = Camera.main;
            Vector3 origin = _player.transform.position + Vector3.up * 1.28f;
            Vector3 muzzle = (_player.CharacterVisual?.MuzzlePoint != null) ? _player.CharacterVisual.MuzzlePoint.position : (origin + _player.transform.forward * 1.15f);

            // True center-screen crosshair aim ray (ignores player self-colliders!)
            Vector3 aimPoint = origin + _player.transform.forward * 55f;
            if (cam != null)
            {
                Ray centerRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                aimPoint = centerRay.origin + centerRay.direction * 75f;
                var hits = Physics.RaycastAll(centerRay, 140f);
                float best = float.MaxValue;
                foreach (var h in hits)
                {
                    if (h.collider.transform.IsChildOf(_player.transform)) continue;
                    if (h.distance < best && h.distance > 1.8f)
                    {
                        best = h.distance;
                        aimPoint = h.point;
                    }
                }
            }

            Vector3 forward = (aimPoint - muzzle);
            if (forward.sqrMagnitude < 0.01f) forward = _player.transform.forward;
            forward.Normalize();

            // Face player cleanly toward crosshair aim point
            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z);
            if (flatFwd.sqrMagnitude > 0.01f) _player.transform.rotation = Quaternion.LookRotation(flatFwd);

            switch (CurrentWeapon)
            {
                case WeaponKind.Fist: UseFistMelee(origin, flatFwd.sqrMagnitude > 0.01f ? flatFwd.normalized : _player.transform.forward); break;
                case WeaponKind.Pistol: UsePistol(muzzle, muzzle, forward); break;
                case WeaponKind.SMG: UseSMG(muzzle, muzzle, forward); break;
                case WeaponKind.Shotgun: UseShotgun(muzzle, muzzle, forward); break;
                case WeaponKind.Launcher: UseRocketLauncher(muzzle, forward); break;
                case WeaponKind.Grenade: UseGrenade(muzzle, forward); break;
                case WeaponKind.Sniper: UseSniper(muzzle, muzzle, forward); break;
                case WeaponKind.StickyBomb: UseStickyBomb(muzzle, forward); break;
            }
        }

        private bool ConsumeMagRound(WeaponKind kind)
        {
            int mag = MagAmmo.ContainsKey(kind) ? MagAmmo[kind] : 0;
            if (mag <= 0)
            {
                int res = ReserveAmmo.ContainsKey(kind) ? ReserveAmmo[kind] : 0;
                if (res > 0) ReloadCurrentWeapon();
                else
                {
                    CurrentWeapon = WeaponKind.Fist;
                    _player?.CharacterVisual?.EquipWeaponVisual(0);
                }
                return false;
            }
            MagAmmo[kind] = mag - 1;
            if (MagAmmo[kind] <= 0 && ReserveAmmo.ContainsKey(kind) && ReserveAmmo[kind] > 0 && kind != WeaponKind.Grenade)
                ReloadCurrentWeapon();
            return true;
        }

        private void UseFistMelee(Vector3 origin, Vector3 forward)
        {
            _comboStep = (_comboStep % 3) + 1;
            _comboResetTimer = 1.05f;
            bool finisher = _comboStep == 3;
            _cooldown = finisher ? 0.46f : 0.28f;

            _player.TriggerComboPunchAnim(_comboStep);
            AudioManager.Instance?.PlayPunch();

            float dmg = finisher ? 42f : 22f;
            float force = finisher ? 11.5f : 6.5f;

            Collider[] hits = Physics.OverlapSphere(origin + forward * 1.65f, finisher ? 2.1f : 1.75f);
            foreach (var h in hits)
            {
                if (h.transform.IsChildOf(_player.transform)) continue;
                var npc = h.GetComponentInParent<NPCWalker>();
                if (npc != null)
                {
                    npc.TakeHit(dmg, forward * force + Vector3.up * (finisher ? 5.5f : 3.2f), true);
                    SpawnComicBurst(npc.transform.position + Vector3.up * 1.2f, finisher ? Palette.CarRed : Palette.AccentMarigold, finisher ? 6 : 3);
                    continue;
                }
                var animal = h.GetComponentInParent<AnimalAgent>();
                if (animal != null)
                {
                    animal.Bump(forward * force * 0.7f + Vector3.up * 3.0f);
                    continue;
                }
                var veh = h.GetComponentInParent<TrafficAgent>();
                if (veh != null) veh.TakeDamage(15f, forward * 2.5f);
            }
        }

        private void UsePistol(Vector3 origin, Vector3 muzzle, Vector3 forward)
        {
            if (!ConsumeMagRound(WeaponKind.Pistol)) return;
            _cooldown = 0.28f;
            AudioManager.Instance?.PlayPistol();
            _player.TriggerShootAnim(false);
            _player.CharacterVisual?.TriggerMuzzleFlash();
            FireBulletRay(origin, muzzle, forward, 48f, 32f, 9f, 0.012f);
        }

        private void UseSMG(Vector3 origin, Vector3 muzzle, Vector3 forward)
        {
            if (!ConsumeMagRound(WeaponKind.SMG)) return;
            _cooldown = 0.11f;
            AudioManager.Instance?.PlaySMG();
            _player.TriggerShootAnim(false);
            _player.CharacterVisual?.TriggerMuzzleFlash();
            FireBulletRay(origin, muzzle, forward, 38f, 20f, 6.5f, 0.055f);
        }

        private void UseShotgun(Vector3 origin, Vector3 muzzle, Vector3 forward)
        {
            if (!ConsumeMagRound(WeaponKind.Shotgun)) return;
            _cooldown = 0.62f;
            AudioManager.Instance?.PlayShotgun();
            _player.TriggerShootAnim(true);
            _player.CharacterVisual?.TriggerMuzzleFlash();
            // 6 individual spread pellets!
            for (int p = 0; p < 6; p++)
                FireBulletRay(origin, muzzle, forward, 20f, 16f, 6.5f, 0.12f);
        }

        private void UseRocketLauncher(Vector3 muzzle, Vector3 forward)
        {
            if (!ConsumeMagRound(WeaponKind.Launcher)) return;
            _cooldown = 0.95f;
            AudioManager.Instance?.PlayShotgun();
            _player.TriggerShootAnim(true);
            _player.CharacterVisual?.TriggerMuzzleFlash();

            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "RocketProjectile";
            go.transform.position = muzzle + forward * 1.2f;
            go.transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(0.36f, 0.85f, 0.36f);
            go.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.CarRed, 0.9f, 0f, true);
            Destroy(go.GetComponent<Collider>());

            var holder = new GameObject("RocketRunner");
            holder.transform.position = muzzle + forward * 1.2f;
            holder.transform.rotation = Quaternion.LookRotation(forward);
            go.transform.SetParent(holder.transform, true);
            var rp = holder.AddComponent<RocketProjectile>();
            rp.ignoreRoot = _player.transform;
        }

        private void UseGrenade(Vector3 muzzle, Vector3 forward)
        {
            int cur = MagAmmo.ContainsKey(WeaponKind.Grenade) ? MagAmmo[WeaponKind.Grenade] : 0;
            int res = ReserveAmmo.ContainsKey(WeaponKind.Grenade) ? ReserveAmmo[WeaponKind.Grenade] : 0;
            if (cur + res <= 0) { CurrentWeapon = WeaponKind.Fist; _player?.CharacterVisual?.EquipWeaponVisual(0); return; }
            if (cur > 0) MagAmmo[WeaponKind.Grenade] = cur - 1;
            else ReserveAmmo[WeaponKind.Grenade] = res - 1;

            _cooldown = 0.72f;
            _player.TriggerThrowAnim();
            AudioManager.Instance?.PlayJump();

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ThrownGrenade";
            go.transform.position = muzzle + forward * 0.9f + Vector3.up * 0.25f;
            go.transform.localScale = Vector3.one * 0.38f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.7f;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = forward * 15f + Vector3.up * 6.5f;
#else
            rb.velocity = forward * 15f + Vector3.up * 6.5f;
#endif
            // Ignore player self-collision
            var gCol = go.GetComponent<Collider>();
            foreach (var pc in _player.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(gCol, pc, true);

            go.AddComponent<GrenadeProjectile>();
        }

        private void UseSniper(Vector3 origin, Vector3 muzzle, Vector3 forward)
        {
            if (!ConsumeMagRound(WeaponKind.Sniper)) return;
            _cooldown = 1.05f;
            AudioManager.Instance?.PlayShotgun();
            _player.TriggerShootAnim(true);
            _player.CharacterVisual?.TriggerMuzzleFlash();
            FireBulletRay(origin, muzzle, forward, 140f, 115f, 14f, 0.002f);
        }

        private void UseStickyBomb(Vector3 muzzle, Vector3 forward)
        {
            int cur = MagAmmo.ContainsKey(WeaponKind.StickyBomb) ? MagAmmo[WeaponKind.StickyBomb] : 0;
            int res = ReserveAmmo.ContainsKey(WeaponKind.StickyBomb) ? ReserveAmmo[WeaponKind.StickyBomb] : 0;
            if (cur + res <= 0) { CurrentWeapon = WeaponKind.Fist; _player?.CharacterVisual?.EquipWeaponVisual(0); return; }
            if (cur > 0) MagAmmo[WeaponKind.StickyBomb] = cur - 1;
            else ReserveAmmo[WeaponKind.StickyBomb] = res - 1;

            _cooldown = 0.65f;
            _player.TriggerThrowAnim();
            AudioManager.Instance?.PlayJump();

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "StickyBomb";
            go.transform.position = muzzle + forward * 0.5f + Vector3.up * 0.2f;
            go.transform.localScale = new Vector3(0.32f, 0.16f, 0.24f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.6f;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = forward * 16f + Vector3.up * 5.2f;
#else
            rb.velocity = forward * 16f + Vector3.up * 5.2f;
#endif
            var col = go.GetComponent<Collider>();
            foreach (var pc in _player.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(col, pc, true);
            go.AddComponent<StickyBombProjectile>();
        }

        private void FireBulletRay(Vector3 origin, Vector3 muzzle, Vector3 forward, float range, float dmg, float push, float spread)
        {
            Vector3 dir = (forward + new Vector3(Random.Range(-spread, spread), Random.Range(-spread * 0.5f, spread * 0.5f), Random.Range(-spread, spread))).normalized;
            Vector3 endPt = origin + dir * range;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, range))
            {
                endPt = hit.point;
                if (!hit.collider.transform.IsChildOf(_player.transform))
                {
                    if (IsProtectedPlace(hit.collider)) { SpawnTracer(muzzle, endPt, Palette.SunWarm); return; }

                    var npc = hit.collider.GetComponentInParent<NPCWalker>();
                    if (npc != null)
                    {
                        npc.TakeHit(dmg, dir * push + Vector3.up * 3.0f, true);
                        SpawnComicBurst(hit.point, Palette.AccentMarigold, 3);
                    }
                    else
                    {
                        var animal = hit.collider.GetComponentInParent<AnimalAgent>();
                        if (animal != null) animal.Bump(dir * push + Vector3.up * 2.5f);
                        var tr = hit.collider.GetComponentInParent<TrafficAgent>();
                        if (tr != null) { tr.TakeDamage(dmg, dir * 4f); WantedSystem.Instance?.AddHeat(0.35f); }
                        var pv = hit.collider.GetComponentInParent<VehicleBase>();
                        if (pv != null) { pv.ApplyDamage(dmg * 0.7f); WantedSystem.Instance?.AddHeat(0.25f); }
                        SpawnComicBurst(hit.point, Palette.WallCream, 1);
                    }
                }
            }
            SpawnTracer(muzzle, endPt, Palette.SunWarm);
        }

        private static bool IsProtectedPlace(Collider col)
        {
            if (col == null) return false;
            return col.transform.root.name.Contains("Temple") || col.name.StartsWith("Protected");
        }

        public static void SpawnTracer(Vector3 start, Vector3 end, Color col)
        {
            Vector3 diff = end - start;
            float len = diff.magnitude;
            if (len < 0.2f) return;
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.transform.position = (start + end) * 0.5f;
            beam.transform.rotation = Quaternion.LookRotation(diff / len);
            beam.transform.localScale = new Vector3(0.09f, 0.09f, Mathf.Min(len, 38f));
            beam.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(col, 0.95f, 0f, true);
            Destroy(beam.GetComponent<Collider>());
            Destroy(beam, 0.18f);
        }

        public static void SpawnExplosionAt(Vector3 pos, float radius, float dmg, bool raiseWanted)
        {
            AudioManager.Instance?.PlayExplosion();
            SpawnComicBurst(pos, Palette.AccentMarigold, 14);
            SpawnComicBurst(pos + Vector3.up * 0.8f, Palette.CarRed, 8);
            Collider[] hits = Physics.OverlapSphere(pos, radius);
            foreach (var h in hits)
            {
                if (IsProtectedPlace(h)) continue;
                float dist = Vector3.Distance(pos, h.transform.position);
                float falloff = Mathf.Clamp01(1f - dist / radius);
                Vector3 dir = (h.transform.position - pos).normalized + Vector3.up * 0.65f;

                var npc = h.GetComponentInParent<NPCWalker>();
                if (npc != null) npc.TakeHit(dmg * falloff, dir * 13f * falloff + Vector3.up * 4f, raiseWanted);
                var tr = h.GetComponentInParent<TrafficAgent>();
                if (tr != null) tr.TakeDamage(dmg * falloff, dir * 9f);
                var pv = h.GetComponentInParent<VehicleBase>();
                if (pv != null) pv.ApplyDamage(dmg * 0.7f * falloff);
            }
        }

        public static void SpawnComicBurst(Vector3 pos, Color col, int count)
        {
            var mat = Palette.CreateMaterial(col, 0.5f, 0f, true);
            for (int i = 0; i < count; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.transform.position = pos;
                c.transform.localScale = Vector3.one * Random.Range(0.18f, 0.36f);
                c.GetComponent<Renderer>().sharedMaterial = mat;
                var rb = c.AddComponent<Rigidbody>();
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = new Vector3(Random.Range(-7f, 7f), Random.Range(3f, 8f), Random.Range(-7f, 7f));
#else
                rb.velocity = new Vector3(Random.Range(-7f, 7f), Random.Range(3f, 8f), Random.Range(-7f, 7f));
#endif
                Destroy(c.GetComponent<Collider>());
                Destroy(c, 0.65f);
            }
        }
    }
}