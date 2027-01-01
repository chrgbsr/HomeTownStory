using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Systems
{
    /// <summary>
    /// 5-Star Police Wanted System. Heat escalates when punching/shooting/crashing;
    /// police officers spawn nearby and chase until player escapes or clears stars.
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
        }

        private void Update()
        {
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
            int target = Stars;
            while (_activePolice.Count < target && _activePolice.Count < 5)
            {
                Vector2 off = Random.insideUnitCircle.normalized * Random.Range(18f, 28f);
                Vector3 pos = _player.transform.position + new Vector3(off.x, 0.2f, off.y);
                var cop = NPCSpawner.SpawnOne(_policeRoot, pos, new List<Vector3> { _player.transform.position }, _player, true, false, false, _activePolice.Count);
                cop.SayHindi("Ruk ja! Haath upar!", 2.4f);
                _activePolice.Add(cop);
            }
        }
    }
}
