using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.World
{
    /// <summary>
    /// Marks places of worship and other protected landmarks as non-destructible
    /// and disables weapons inside their bounds (Master Prompt Section 0).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ProtectedZoneMarker : MonoBehaviour
    {
        public static readonly List<ProtectedZoneMarker> ActiveZones = new List<ProtectedZoneMarker>(16);

        [SerializeField] private string zoneLabel = "Protected Zone";
        [SerializeField] private bool disableWeapons = true;
        [SerializeField] private bool indestructible = true;

        private Collider _col;

        public string ZoneLabel => zoneLabel;
        public bool DisableWeapons => disableWeapons;
        public bool Indestructible => indestructible;

        public void Configure(string label, bool weaponsOff, bool noDamage)
        {
            zoneLabel = label;
            disableWeapons = weaponsOff;
            indestructible = noDamage;
        }

        private void OnEnable()
        {
            _col = GetComponent<Collider>();
            if (!ActiveZones.Contains(this)) ActiveZones.Add(this);
        }

        private void OnDisable()
        {
            ActiveZones.Remove(this);
        }

        public bool Contains(Vector3 worldPos)
        {
            if (_col == null) return false;
            return _col.bounds.Contains(worldPos);
        }

        public static bool AreWeaponsDisabledAt(Vector3 worldPos)
        {
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                var z = ActiveZones[i];
                if (z != null && z.disableWeapons && z.Contains(worldPos))
                    return true;
            }
            return false;
        }

        public static bool IsIndestructibleAt(Vector3 worldPos)
        {
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                var z = ActiveZones[i];
                if (z != null && z.indestructible && z.Contains(worldPos))
                    return true;
            }
            return false;
        }
    }
}
