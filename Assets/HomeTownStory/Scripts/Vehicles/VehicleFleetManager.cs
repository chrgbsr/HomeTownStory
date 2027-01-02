using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Holds templates for the full Section 5 vehicle roster so garages, docks,
    /// airstrips, and Phase 11 cheats (SUPERCAR, UDANKHATOLA, JETPACK) can spawn vehicles on demand.
    /// </summary>
    public class VehicleFleetManager : MonoBehaviour
    {
        public static VehicleFleetManager Instance { get; private set; }

        [SerializeField] private List<GameObject> spawnableTemplates = new List<GameObject>();

        public void RegisterTemplates(List<GameObject> templates) => spawnableTemplates = templates;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public GameObject SpawnNearPlayer(string nameContains, Transform player, float forwardOffset = 6f)
        {
            if (player == null || spawnableTemplates == null) return null;
            string key = (nameContains ?? string.Empty).ToLowerInvariant();
            GameObject template = null;
            for (int i = 0; i < spawnableTemplates.Count; i++)
            {
                var t = spawnableTemplates[i];
                if (t != null && t.name.ToLowerInvariant().Contains(key))
                {
                    template = t;
                    break;
                }
            }
            if (template == null) return null;

            Vector3 spawnPos = player.position + player.forward * forwardOffset + Vector3.up * 1.4f;
            var clone = Instantiate(template, spawnPos, Quaternion.Euler(0f, player.eulerAngles.y, 0f));
            clone.name = template.name + "_Spawned";
            clone.SetActive(true);
            return clone;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
