using System;
using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.TownSystem
{
    [Serializable]
    public class TownRegistryEntry
    {
        public string townId;
        public string displayName;
        public string addressableKey;
        public bool bundledInBaseInstall = true;
        [Tooltip("Direct asset reference used in Editor testing or bundled base install.")]
        public TownPackData directReference;
    }

    /// <summary>
    /// Registry of all available Town Packs. Adding a new town only requires
    /// adding an entry here (and an Addressables / Play Asset Delivery group) —
    /// zero changes to core gameplay code!
    /// </summary>
    [CreateAssetMenu(fileName = "TownPackRegistry", menuName = "HomeTown Story/Town Pack Registry")]
    public class TownPackRegistry : ScriptableObject
    {
        public string defaultTownId = "";
        public List<TownRegistryEntry> towns = new List<TownRegistryEntry>();

        public TownRegistryEntry FindEntry(string townId)
        {
            if (string.IsNullOrEmpty(townId) && towns.Count > 0)
                return FindEntry(defaultTownId) ?? towns[0];

            foreach (var entry in towns)
            {
                if (entry != null && string.Equals(entry.townId, townId, StringComparison.OrdinalIgnoreCase))
                    return entry;
            }
            return towns.Count > 0 ? towns[0] : null;
        }
    }
}
