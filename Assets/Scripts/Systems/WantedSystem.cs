using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.Vehicles;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Systems
{
    /// <summary>
    /// Escalating 5-Star Police Wanted System:
    /// - 1 ★: Foot cops ONLY with wooden sticks/lathis (NO police vehicle!)
    /// - 2 ★: Foot gun cops + Police Patrol SUV
    /// - 3 ★: + Heavy Armored SWAT Van
    /// - 4 ★: + Police Helicopter overhead
    /// - 5 ★: + Armored Police Tank with explosive cannon
    /// - Run & Hide escapes automatically when out of police sight!
    /// - Collecting golden Star Power-Ups reduces Wanted Level by 1 star immediately!
    /// - Getting caught up close for 2.6s -> BUSTED! (fine + Police Station respawn)
    /// </summary>
    public class WantedSystem : MonoBehaviour
    {
        public static WantedSystem Instance { get; private set; }
        public int Stars => Mathf.Clamp(Mathf.FloorToInt(_heat), 0, 5);
        public bool IsEvading { get; private set; }
        public float BustProgress01 => Mathf.Clamp01(_bustTimer / 2.6f);
        public string StatusBanner { get; private set; } = "";

        private float _heat;
        private float _hideTimer;
        private float _bustTimer;
        private PlayerController _player;
        private Transform _policeRoot;
        private readonly List<NPCWalker> _activeCops = new List<NPCWalker>();
        private readonly List<PoliceVehicleController> _activeVehicles = new List<PoliceVehicleController>();

        public void Initialize(PlayerController player)
        {
            Instance = this;
            _player = player;
            if (_policeRoot != null) Destroy(_policeRoot.gameObject);
            _policeRoot = new GameObject("PoliceForces").transform;
            _policeRoot.SetParent(transform, false);
        }

        public void AddHeat(float amount)
        {
            int prev = Stars;
            _heat = Mathf.Clamp(_heat + amount, 0f, 5.2f);
            _hideTimer = 0f;
            IsEvading = false;
            SyncPoliceForces();
            if (Stars > prev) AudioManager.Instance?.PlayClick();
        }

        public void ReduceWantedStar()
        {
            if (_heat <= 0f) return;
            _heat = Mathf.Max(0f, Stars - 1f);
            _bustTimer = 0f;
            _hideTimer = 0f;
            if (_heat < 0.1f) ClearWanted();
            else SyncPoliceForces();
        }

        public void ClearWanted()
        {
            _heat = 0f;
            _hideTimer = 0f;
            _bustTimer = 0f;
            IsEvading = false;
            StatusBanner = "";
            foreach (var c in _activeCops) if (c != null) Destroy(c.gameObject);
            _activeCops.Clear();
            foreach (var v in _activeVehicles) if (v != null) Destroy(v.gameObject);
            _activeVehicles.Clear();
            AudioManager.Instance?.UpdateSiren(false);
        }

        private void Update()
        {
            int stars = Stars;
            AudioManager.Instance?.UpdateSiren(stars >= 1);
            if (stars <= 0 || _player == null) { StatusBanner = ""; _bustTimer = 0f; IsEvading = false; return; }

            _activeCops.RemoveAll(c => c == null);
            _activeVehicles.RemoveAll(v => v == null);

            Vector3 pPos = _player.transform.position;
            bool spotted = false;
            bool closeArrest = false;

            float spotRange = stars == 1 ? 30f : 44f;
            foreach (var c in _activeCops)
            {
                float d = Vector3.Distance(c.transform.position, pPos);
                if (d < spotRange) spotted = true;
                if (d < 3.1f) closeArrest = true;
            }
            foreach (var v in _activeVehicles)
            {
                if (v.unitKind == PoliceUnitKind.PoliceHeli) { spotted = true; continue; }
                float d = Vector3.Distance(v.transform.position, pPos);
                if (d < spotRange) spotted = true;
            }

            // Arrest / Bust mechanic when police catch player on foot or stopped!
            float pSpeed = _player.IsInVehicle ? _player.CurrentVehicle.CurrentSpeedKmh : 0f;
            if (closeArrest && pSpeed < 12f)
            {
                _bustTimer += Time.deltaTime;
                StatusBanner = "POLICE CATCHING YOU!";
                if (_bustTimer >= 2.6f)
                {
                    _bustTimer = 0f;
                    StatusBanner = "BUSTED! -₹" + (stars * 100);
                    _player.TriggerBusted();
                    return;
                }
            }
            else
            {
                _bustTimer = Mathf.Max(0f, _bustTimer - Time.deltaTime * 1.5f);
            }

            // Run & Hide escape decay
            if (!spotted)
            {
                IsEvading = true;
                _hideTimer += Time.deltaTime;
                if (closeArrest == false) StatusBanner = $"ESCAPING... ({Mathf.CeilToInt(Mathf.Max(0, 10f - _hideTimer))}s)";
                if (_hideTimer >= 10f)
                {
                    _hideTimer = 0f;
                    ReduceWantedStar();
                }
            }
            else
            {
                IsEvading = false;
                _hideTimer = 0f;
                if (!closeArrest) StatusBanner = stars == 1 ? "WANTED ★ (STICK COPS)"
                    : stars == 2 ? "WANTED ★★ (GUNS + SUV)"
                    : stars == 3 ? "WANTED ★★★ (SWAT VAN)"
                    : stars == 4 ? "WANTED ★★★★ (HELICOPTER!)"
                    : "WANTED ★★★★★ (TANK!)";
            }
        }

        private void SyncPoliceForces()
        {
            if (_player == null) return;
            _activeCops.RemoveAll(c => c == null);
            _activeVehicles.RemoveAll(v => v == null);

            int stars = Stars;
            if (stars <= 0) { ClearWanted(); return; }

            // Foot Cops: 1★ = stick/lathi cops, 2★+ = gun cops
            int targetCops = Mathf.Clamp(stars + 1, 2, 5);
            int tier = stars >= 2 ? 2 : 1;
            foreach (var c in _activeCops) c.SetPoliceTier(tier);
            while (_activeCops.Count < targetCops)
            {
                Vector2 off = Random.insideUnitCircle.normalized * Random.Range(16f, 26f);
                Vector3 pos = _player.transform.position + new Vector3(off.x, 0.2f, off.y);
                var cop = NPCSpawner.SpawnOne(_policeRoot, pos, new List<Vector3> { _player.transform.position }, _player, true, false, false, _activeCops.Count, tier);
                cop.SayHindi("रुक जाओ! हाथ ऊपर करो!", 2.4f);
                _activeCops.Add(cop);
            }

            // Vehicles strictly match star tier:
            // 1★: ZERO vehicles!
            // 2★: 1 Patrol SUV
            // 3★: 1 Patrol SUV + 1 Heavy SWAT Van
            // 4★: + 1 Police Helicopter
            // 5★: + 1 Police Tank
            EnsureVehicleTier(PoliceUnitKind.PatrolSUV, stars >= 2 ? 1 : 0, 30f);
            EnsureVehicleTier(PoliceUnitKind.HeavySWATVan, stars >= 3 ? 1 : 0, 38f);
            EnsureVehicleTier(PoliceUnitKind.PoliceHeli, stars >= 4 ? 1 : 0, 26f);
            EnsureVehicleTier(PoliceUnitKind.PoliceTank, stars >= 5 ? 1 : 0, 44f);
        }

        private void EnsureVehicleTier(PoliceUnitKind kind, int desired, float radius)
        {
            var matches = _activeVehicles.FindAll(v => v != null && v.unitKind == kind);
            while (matches.Count > desired)
            {
                var rem = matches[matches.Count - 1];
                matches.RemoveAt(matches.Count - 1);
                _activeVehicles.Remove(rem);
                if (rem != null) Destroy(rem.gameObject);
            }
            while (matches.Count < desired)
            {
                Vector2 off = Random.insideUnitCircle.normalized * radius;
                Vector3 pos = _player.transform.position + new Vector3(off.x, 0f, off.y);
                var go = PoliceVehicleController.SpawnPoliceUnit(kind, pos, 0f, _policeRoot, _player, true);
                var pv = go.GetComponent<PoliceVehicleController>();
                if (pv != null)
                {
                    _activeVehicles.Add(pv);
                    matches.Add(pv);
                }
            }
        }
    }
}