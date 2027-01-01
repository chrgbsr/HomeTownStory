using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.Vehicles;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Systems
{
    public enum WeaponKind { Fist = 0, Pistol = 1, SMG = 2, Shotgun = 3, Launcher = 4, Grenade = 5 }

    /// <summary>
    /// Cartoon-style Combat & Weapon System (zero gore!).
    /// Punch NPCs, shoot vehicles/zombies/bosses; respects protected Places of Worship.
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        public static WeaponSystem Instance { get; private set; }
        public WeaponKind CurrentWeapon { get; private set; } = WeaponKind.Fist;
        public List<WeaponKind> OwnedWeapons = new List<WeaponKind> { WeaponKind.Fist };
        public Dictionary<WeaponKind, int> Ammo = new Dictionary<WeaponKind, int>();

        private PlayerController _player;
        private float _cooldown;

        public void Initialize(PlayerController player)
        {
            Instance = this;
            _player = player;
            if (!OwnedWeapons.Contains(WeaponKind.Fist)) OwnedWeapons.Add(WeaponKind.Fist);
        }

        public void UnlockAllWeapons()
        {
            for (int i = 0; i <= 5; i++)
            {
                var w = (WeaponKind)i;
                if (!OwnedWeapons.Contains(w)) OwnedWeapons.Add(w);
                Ammo[w] = 120;
            }
            if (CurrentWeapon == WeaponKind.Fist) CurrentWeapon = WeaponKind.Pistol;
            _player?.CharacterVisual?.EquipWeaponVisual((int)CurrentWeapon);
            AudioManager.Instance?.PlayIntroChime();
        }

        public void BuyWeapon(WeaponKind kind, int cost, int ammoPack)
        {
            if (SaveManager.Data.money < cost) return;
            SaveManager.Data.money -= cost;
            if (!OwnedWeapons.Contains(kind)) OwnedWeapons.Add(kind);
            Ammo[kind] = (Ammo.ContainsKey(kind) ? Ammo[kind] : 0) + ammoPack;
            CurrentWeapon = kind;
            _player?.CharacterVisual?.EquipWeaponVisual((int)CurrentWeapon);
            SaveManager.Save();
            AudioManager.Instance?.PlayClick();
        }

        public void CycleWeapon()
        {
            if (OwnedWeapons.Count == 0) return;
            int idx = OwnedWeapons.IndexOf(CurrentWeapon);
            CurrentWeapon = OwnedWeapons[(idx + 1) % OwnedWeapons.Count];
            _player?.CharacterVisual?.EquipWeaponVisual((int)CurrentWeapon);
            AudioManager.Instance?.PlayClick();
        }

        public string GetWeaponLabel()
        {
            if (CurrentWeapon == WeaponKind.Fist) return "PUNCH";
            int a = Ammo.ContainsKey(CurrentWeapon) ? Ammo[CurrentWeapon] : 0;
            return $"{CurrentWeapon.ToString().ToUpperInvariant()} ({a})";
        }

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }

        public void TriggerAttack()
        {
            if (_player == null || _player.IsInVehicle || _cooldown > 0f) return;

            var cam = Camera.main;
            Vector3 origin = _player.transform.position + Vector3.up * 1.25f;
            Vector3 forward = cam != null ? cam.transform.forward : _player.transform.forward;
            forward.y = Mathf.Clamp(forward.y, -0.3f, 0.3f);
            forward.Normalize();

            if (CurrentWeapon == WeaponKind.Fist)
            {
                _cooldown = 0.34f;
                _player.TriggerPunchAnim();
                AudioManager.Instance?.PlayPunch();

                Collider[] hits = Physics.OverlapSphere(origin + forward * 1.6f, 1.85f);
                foreach (var h in hits)
                {
                    if (h.transform.IsChildOf(_player.transform)) continue;
                    var npc = h.GetComponentInParent<NPCWalker>();
                    if (npc != null)
                    {
                        npc.TakeHit(24f, forward * 7.5f + Vector3.up * 4.5f, true);
                        SpawnComicBurst(npc.transform.position + Vector3.up, Palette.AccentMarigold, 4);
                        continue;
                    }
                    var animal = h.GetComponentInParent<AnimalAgent>();
                    if (animal != null)
                    {
                        animal.Bump(forward * 5.5f + Vector3.up * 3.5f);
                        continue;
                    }
                    var veh = h.GetComponentInParent<TrafficAgent>();
                    if (veh != null)
                        veh.TakeDamage(15f, forward * 2.5f);
                }
                return;
            }

            int ammo = Ammo.ContainsKey(CurrentWeapon) ? Ammo[CurrentWeapon] : 0;
            if (ammo <= 0) { CurrentWeapon = WeaponKind.Fist; return; }
            Ammo[CurrentWeapon] = ammo - 1;

            if (CurrentWeapon == WeaponKind.Grenade || CurrentWeapon == WeaponKind.Launcher)
            {
                _cooldown = CurrentWeapon == WeaponKind.Grenade ? 0.9f : 1.0f;
                if (CurrentWeapon == WeaponKind.Grenade) _player.TriggerThrowAnim();
                else _player.TriggerShootAnim(true);
                SpawnExplosion(origin + forward * 10f, 7.5f, 110f);
                return;
            }

            float range = CurrentWeapon == WeaponKind.Shotgun ? 18f : 42f;
            float dmg = CurrentWeapon == WeaponKind.Shotgun ? 55f : (CurrentWeapon == WeaponKind.SMG ? 22f : 32f);
            _cooldown = CurrentWeapon == WeaponKind.SMG ? 0.14f : 0.35f;
            if (CurrentWeapon == WeaponKind.Shotgun) AudioManager.Instance?.PlayShotgun();
            else if (CurrentWeapon == WeaponKind.SMG) AudioManager.Instance?.PlaySMG();
            else AudioManager.Instance?.PlayPistol();

            _player.TriggerShootAnim(CurrentWeapon == WeaponKind.Shotgun);
            _player.CharacterVisual?.TriggerMuzzleFlash();
            SpawnComicBurst(_player.CharacterVisual?.MuzzlePoint != null ? _player.CharacterVisual.MuzzlePoint.position : origin + forward * 1.2f, Palette.SunWarm, 3);

            if (Physics.Raycast(origin, forward, out RaycastHit hit, range))
            {
                // NEVER damage protected Places of Worship!
                if (hit.collider.transform.root.name.Contains("Temple") || hit.collider.name.StartsWith("Protected"))
                    return;

                var npc = hit.collider.GetComponentInParent<NPCWalker>();
                if (npc != null)
                {
                    npc.TakeHit(dmg, forward * 9f + Vector3.up * 3.5f, true);
                    SpawnComicBurst(hit.point, Palette.AccentMarigold, 4);
                }
                var tr = hit.collider.GetComponentInParent<TrafficAgent>();
                if (tr != null)
                    tr.TakeDamage(dmg, forward * 4f);
                var pv = hit.collider.GetComponentInParent<VehicleBase>();
                if (pv != null)
                    pv.ApplyDamage(dmg * 0.8f);
            }
        }

        private void SpawnExplosion(Vector3 pos, float radius, float dmg)
        {
            AudioManager.Instance?.PlayExplosion();
            SpawnComicBurst(pos, Palette.AccentMarigold, 14);
            Collider[] hits = Physics.OverlapSphere(pos, radius);
            foreach (var h in hits)
            {
                if (h.transform.root.name.Contains("Temple")) continue;
                var npc = h.GetComponentInParent<NPCWalker>();
                if (npc != null) npc.TakeHit(dmg, (npc.transform.position - pos).normalized * 12f + Vector3.up * 7f, true);
                var tr = h.GetComponentInParent<TrafficAgent>();
                if (tr != null) tr.TakeDamage(dmg, (tr.transform.position - pos).normalized * 9f + Vector3.up * 5f);
                var pv = h.GetComponentInParent<VehicleBase>();
                if (pv != null) pv.ApplyDamage(dmg * 0.6f);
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
