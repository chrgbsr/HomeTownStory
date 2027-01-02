#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using HomeTownStory.Animals;
using HomeTownStory.Core;
using HomeTownStory.Police;
using HomeTownStory.World;

namespace HomeTownStory.Editor
{
    /// <summary>
    /// Section 15 zero-dependency Editor self-tests verifying economy, wanted-level bounds,
    /// save JSON round-trip, wildlife protection flags, and GPS route solver basics.
    /// </summary>
    public static class CoreSelfTests
    {
        [MenuItem("HomeTown Story/Phase 12/Run Core Logic Self-Tests")]
        public static void RunAllTests()
        {
            var results = new List<string>();
            int pass = 0, fail = 0;

            Check("SaveData JSON Round-Trip", () =>
            {
                var orig = new GameSaveData { saveVersion = 1, money = 12345, respect = 40, activeMissionIndex = 3, regionId = "kushalgarh_v1" };
                string json = JsonUtility.ToJson(orig);
                var copy = JsonUtility.FromJson<GameSaveData>(json);
                return copy != null && copy.saveVersion == 1 && copy.money == 12345 && copy.respect == 40 && copy.activeMissionIndex == 3;
            }, results, ref pass, ref fail);

            Check("WantedConfig Escape Timers (20-90s)", () =>
            {
                var cfg = ScriptableObject.CreateInstance<WantedConfig>();
                bool ok = cfg.GetEscapeSeconds(1) >= 20f && cfg.GetEscapeSeconds(5) <= 90f && cfg.GetMaxUnits(5) >= cfg.GetMaxUnits(1);
                Object.DestroyImmediate(cfg);
                return ok;
            }, results, ref pass, ref fail);

            Check("Protected Wildlife Flags (Section 8)", () =>
            {
                return AnimalConfig.IsProtectedWildlife(AnimalSpecies.Leopard)
                    && AnimalConfig.IsProtectedWildlife(AnimalSpecies.Peacock)
                    && !AnimalConfig.IsProtectedWildlife(AnimalSpecies.Goat)
                    && AnimalConfig.IsAdoptablePet(AnimalSpecies.StreetDog);
            }, results, ref pass, ref fail);

            Check("TownRegionData Height & UV Bounds", () =>
            {
                var r = ScriptableObject.CreateInstance<TownRegionData>();
                r.worldSizeMeters = 4000f;
                Vector2 uv = r.WorldToMapUV(0f, 0f);
                Vector2 back = r.MapUVToWorldXZ(uv);
                bool ok = Mathf.Abs(uv.x - 0.5f) < 0.01f && back.magnitude < 1f && !float.IsNaN(r.SampleHeight(100f, -100f));
                Object.DestroyImmediate(r);
                return ok;
            }, results, ref pass, ref fail);

            Check("GpsRouteSolver Direct Fallback", () =>
            {
                var r = ScriptableObject.CreateInstance<TownRegionData>();
                var solver = new GpsRouteSolver();
                solver.BuildGraph(r);
                var path = new List<Vector2>();
                float d = solver.SolveRoute(Vector3.zero, new Vector3(100f, 0f, 0f), path);
                Object.DestroyImmediate(r);
                return path.Count >= 2 && Mathf.Abs(d - 100f) < 1f;
            }, results, ref pass, ref fail);

            string summary = $"Passed: {pass}  |  Failed: {fail}\n\n" + string.Join("\n", results);
            Debug.Log("[HomeTownStory SelfTests]\n" + summary);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("HomeTown Story — Self-Tests", summary, "OK");
        }

        private static void Check(string name, System.Func<bool> fn, List<string> log, ref int pass, ref int fail)
        {
            bool ok = false;
            try { ok = fn(); } catch (System.Exception ex) { log.Add($"FAIL: {name} ({ex.Message})"); fail++; return; }
            if (ok) { log.Add($"PASS: {name}"); pass++; }
            else { log.Add($"FAIL: {name}"); fail++; }
        }
    }
}
#endif
