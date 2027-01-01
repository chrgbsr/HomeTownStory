using System;
using System.Collections;
using HomeTownStory.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace HomeTownStory.TownSystem
{
    /// <summary>
    /// Asynchronously loads and unloads Town Packs via Unity Addressables
    /// (supporting Play Asset Delivery for downloadable towns), with a clean
    /// direct-reference fallback for fast offline Editor testing.
    /// </summary>
    public class TownPackLoader : MonoBehaviour
    {
        public TownPackData ActiveTown { get; private set; }
        public bool IsLoading { get; private set; }

        public event Action<TownPackData> OnTownLoaded;

        private AsyncOperationHandle<TownPackData>? _currentHandle;

        public void LoadTown(TownPackRegistry registry, string townId, Action<TownPackData> onComplete = null)
        {
            StartCoroutine(LoadTownRoutine(registry, townId, onComplete));
        }

        private IEnumerator LoadTownRoutine(TownPackRegistry registry, string townId, Action<TownPackData> onComplete)
        {
            IsLoading = true;

            TownPackData loaded = null;
            TownRegistryEntry entry = registry != null ? registry.FindEntry(townId) : null;

            if (entry != null && !string.IsNullOrEmpty(entry.addressableKey))
            {
                var handle = Addressables.LoadAssetAsync<TownPackData>(entry.addressableKey);
                yield return handle;

                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    ReleasePreviousHandle();
                    _currentHandle = handle;
                    loaded = handle.Result;
                }
                else
                {
                    Addressables.Release(handle);
                    Debug.LogWarning($"[TownPackLoader] Addressable '{entry.addressableKey}' unavailable offline; trying direct reference.");
                }
            }

            if (loaded == null && entry != null && entry.directReference != null)
            {
                ReleasePreviousHandle();
                loaded = entry.directReference;
            }

            if (loaded == null)
            {
                Debug.LogWarning("[TownPackLoader] No TownPack asset registered yet. Building an empty fallback starter block.");
                loaded = ScriptableObject.CreateInstance<TownPackData>();
                loaded.townId = string.IsNullOrEmpty(townId) ? "starter_block" : townId;
                loaded.displayName = "Starter Block";
                loaded.osmAttribution = "Run Tools > HomeTown Story > Town Pack Creator to generate town data.";
            }

            ActiveTown = loaded;
            SaveManager.Data.currentTownId = loaded.townId;
            if (!SaveManager.Data.visitedTownIds.Contains(loaded.townId))
                SaveManager.Data.visitedTownIds.Add(loaded.townId);
            SaveManager.Save();

            IsLoading = false;
            OnTownLoaded?.Invoke(loaded);
            onComplete?.Invoke(loaded);
        }

        private void ReleasePreviousHandle()
        {
            if (_currentHandle.HasValue)
            {
                Addressables.Release(_currentHandle.Value);
                _currentHandle = null;
            }
        }

        private void OnDestroy()
        {
            ReleasePreviousHandle();
        }
    }
}
