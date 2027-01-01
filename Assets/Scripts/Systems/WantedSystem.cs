using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.Vehicles;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Systems
{
    /// <summary>
    /// 5-Star Police Wanted System. Heat escalates when punching/shooting/crashing;
    /// police officers AND patrol SUVs with flashing sirens chase until player escapes or clears stars.
    /// </summary>
    public class WantedSystem : MonoBehaviour
    {
        public static WantedSystem Instance { get; private set; }
        public int Stars => Mathf.Clamp(Mathf.FloorToInt(_heat), 0, 5);

        private float _heat;
        private float _cooldownTimer;
        private PlayerController _player;
        private Transform _policeRoot;
        private readonly List<NPCWalker> _activePolice = new List<NPCWalker>();
        private readonly List<GameObject> _activePatrolSUVs = new List<GameObject>();

        public void Initialize(PlayerController player)
        {
            Instance = this;
            _player = player;
            if (_policeRoot != null) Destroy(_policeRoot.gameObject);
            _policeRoot = new GameObject("PolicePatrols").transform;
            _policeRoot.SetParent(transform, false);
        }

        public void AddHeat(float amount)
        {
            _heat = Mathf.Clamp(_heat + amount, 0f, 5.5f);
            _cooldownTimer = 18f;
            EnsurePoliceCount();
        }

        public void ClearWanted()
        {
            _heat = 0f;
            _cooldownTimer = 0f;
            foreach (var p in _activePolice)
                if (p != null) Destroy(p.gameObject);
            _activePolice.Clear();
            foreach (var s in _activePatrolSUVs)
                if (s != null) Destroy(s);
            _activePatrolSUVs.Clear();
            AudioManager.Instance?.UpdateSiren(false);
        }

        private void Update()
        {
            bool hasWanted = Stars > 0;
            AudioManager.Instance?.UpdateSiren(hasWanted);

            if (_heat <= 0f) return;
            _cooldownTimer -= Time.deltaTime;
            if (_cooldownTimer <= 0f)
            {
                _heat = Mathf.Max(0f, _heat - 0.14f * Time.deltaTime);
                if (_heat < 0.2f) ClearWanted();
            }
        }

        private void EnsurePoliceCount()
        {
            if (_player == null) return;
            _activePolice.RemoveAll(p => p == null);
            _activePatrolSUVs.RemoveAll(s => s == null);
            int target = Stars;
            while (_activePolice.Count < target && _activePolice.Count < 5)
            {
                Vector2 off = Random.insideUnitCircle.normalized * Random.Range(18f, 28f);
                Vector3 pos = _player.transform.position + new Vector3(off.x, 0.2f, off.y);
                var cop = NPCSpawner.SpawnOne(_policeRoot, pos, new List<Vector3> { _player.transform.position }, _player, true, false, false, _activePolice.Count);
                cop.SayHindi("रुक जाओ! हाथ ऊपर करो!", 2.4f);
                _activePolice.Add(cop);
            }

            // Spawn active Police Patrol SUVs starting at 2+ stars!
            int targetSUVs = Stars >= 4 ? 2 : (Stars >= 2 ? 1 : 0);
            while (_activePatrolSUVs.Count < targetSUVs)
            {
                Vector2 off = Random.insideUnitCircle.normalized * Random.Range(28f, 44f);
                Vector3 pos = _player.transform.position + new Vector3(off.x, 0f, off.y);
                var suv = PoliceVehicleController.SpawnPoliceSUV(pos, 0f, _policeRoot, _player, true);
                _activePatrolSUVs.Add(suv);
            }
        }
    }
}
