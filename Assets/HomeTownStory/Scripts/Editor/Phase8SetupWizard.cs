#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Animals;
using HomeTownStory.Player;
using HomeTownStory.UI;
using HomeTownStory.Vehicles;
using HomeTownStory.World;

namespace HomeTownStory.Editor
{
    public static class Phase8SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string ConfigDir = RootDir + "/Config";
        private const string MatDir = RootDir + "/Materials";
        private const string Phase3ScenePath = RootDir + "/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 8/Expand to Banswara 4x4km, Jungle & Animals")]
        public static void BuildPhase8()
        {
            if (!File.Exists(Phase3ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Phase 3 Required", "Run Phases 3–7 first.", "OK");
                return;
            }

            Directory.CreateDirectory(ConfigDir);
            Directory.CreateDirectory(MatDir);
            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            // 1. Create AnimalConfig & standalone Region_Banswara Addressable pack
            var animalCfg = LoadOrCreate<AnimalConfig>(ConfigDir + "/AnimalConfig.asset");
            EditorUtility.SetDirty(animalCfg);

            var banswaraOnly = LoadOrCreate<TownRegionData>(ConfigDir + "/Region_Banswara.asset");
            PopulateBanswaraRegion(banswaraOnly, false);
            EditorUtility.SetDirty(banswaraOnly);

            // 2. Expand connected World_KushalgarhBanswara.asset (4000x4000m, 400 streamed 200m chunks!)
            var combined = LoadOrCreate<TownRegionData>(ConfigDir + "/Region_Kushalgarh.asset");
            PopulateBanswaraRegion(combined, true);
            EditorUtility.SetDirty(combined);

            var player = GameObject.Find("Player_Veer");
            Transform pTf = player != null ? player.transform : null;
            PlayerController pc = player != null ? player.GetComponent<PlayerController>() : null;

            // 3. Add AnimalSpawner (City, Jungle, Water, Birds & Adoptable Pets)
            var oldAn = GameObject.Find("_AnimalSystem");
            if (oldAn != null) Object.DestroyImmediate(oldAn);
            var anGo = new GameObject("_AnimalSystem");
            anGo.AddComponent<AnimalSpawner>().Configure(animalCfg, pTf, pc, MakeMat("SharedAnimalMat", Color.white, 0.78f));

            // 4. Add Teak/Bamboo & Aravalli Rock Scatterer
            var oldSc = GameObject.Find("_NatureScatter");
            if (oldSc != null) Object.DestroyImmediate(oldSc);
            var scGo = new GameObject("_NatureScatter");
            scGo.AddComponent<WorldPropScattering>().Configure(
                pTf,
                MakeMat("TeakTrunkMat", new Color(0.42f, 0.28f, 0.16f), 0.90f),
                MakeMat("TeakLeafMat", new Color(0.22f, 0.46f, 0.20f), 0.86f),
                MakeMat("AravalliRockMat", new Color(0.48f, 0.46f, 0.44f), 0.92f));

            // 5. Add fast-travel debug shortcuts inside Pause Panel (no scene bloat)
            AddFastTravelButtons(pTf);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 8 Ready",
                $"World expanded to 4×4 km (400 chunks × 200 m)!\n• Kushalgarh (South) ↔ Highway ↔ Aravalli Jungle ↔ Mahi River & Dam ↔ Banswara City (North)\n• Anand Sagar Lake, Collectorate, Cargo Yard, Cinema, Showroom, Gun Shop & Garage\n• 23 Animal Species (City, Jungle, Water, Birds, Adoptable Dogs/Cats, Forest Dept protection)\n• Teak/Bamboo trees & Aravalli rocks",
                "OK");
        }

        private static void PopulateBanswaraRegion(TownRegionData r, bool includeKushalgarh)
        {
            r.regionId = includeKushalgarh ? "kushalgarh_banswara_4km" : "banswara_v1";
            r.displayName = includeKushalgarh ? "Kushalgarh–Banswara" : "Banswara";
            r.addressableKey = includeKushalgarh ? "region/world_4km" : "region/banswara";
            r.centerLatitude = includeKushalgarh ? 23.3600 : 23.5461;
            r.centerLongitude = 74.4425;
            r.worldSizeMeters = 4000f;
            r.chunkSizeMeters = 200f;
            r.flatTownCoreRadiusMeters = 520f;
            r.outerHillHeightMeters = 42f;
            r.outerHillFrequency = 0.0032f;
            r.attributionCredit = "Open geography inspired by OpenStreetMap (© OpenStreetMap contributors) & SRTM elevation.";

            if (!includeKushalgarh)
            {
                r.roads.Clear(); r.buildings.Clear(); r.landmarks.Clear(); r.waterPatches.Clear();
            }

            // Connect Highway North from Kushalgarh through Aravalli Switchbacks & Jungle to Banswara
            r.roads.Add(Road("hwy_kb", "Kushalgarh–Banswara Highway", RoadTier.Highway, SurfaceType.Asphalt, 14f,
                new Vector2(0, 600), new Vector2(120, 820), new Vector2(-110, 1020), new Vector2(90, 1220), new Vector2(0, 1420), new Vector2(0, 1680)));
            r.roads.Add(Road("bw_ring", "Banswara Market Ring", RoadTier.MainBazaar, SurfaceType.Asphalt, 11f,
                new Vector2(-360, 1420), new Vector2(0, 1420), new Vector2(360, 1420), new Vector2(340, 1740), new Vector2(-340, 1740), new Vector2(-360, 1420)));
            r.roads.Add(Road("dam_track", "Mahi Dam Road", RoadTier.DirtTrack, SurfaceType.Dirt, 8f,
                new Vector2(90, 1220), new Vector2(560, 1180), new Vector2(980, 1120)));

            // Mahi River & Dam + Backwater Island + Anand Sagar Lake
            r.waterPatches.Add(new TownWaterPatch { id = "mahi_dam", label = "Mahi River & Dam", centerXZ = new Vector2(980, 960), sizeXZ = new Vector2(460, 260), surfaceY = -0.2f, depthMeters = 4.5f });
            r.waterPatches.Add(new TownWaterPatch { id = "anand_sagar", label = "Anand Sagar Lake", centerXZ = new Vector2(480, 1560), sizeXZ = new Vector2(220, 170), surfaceY = -0.15f, depthMeters = 3.8f });

            // Banswara City Landmarks (Fictional names per Section 0)
            r.buildings.Add(Bld("bw_collectorate", "Banswara Collectorate", BuildingCategory.Court, new Vector2(-220, 1640), new Vector3(44, 14, 28), 0, new Color(0.92f, 0.86f, 0.76f), new Color(0.68f, 0.28f, 0.24f), true, false));
            r.buildings.Add(Bld("bw_cargo", "Cargo Yard", BuildingCategory.Landmark, new Vector2(-340, 1340), new Vector3(58, 9, 26), 0, new Color(0.68f, 0.72f, 0.76f), new Color(0.28f, 0.34f, 0.42f), false, false));
            r.buildings.Add(Bld("bw_cinema", "Surya Cinema", BuildingCategory.Shop, new Vector2(180, 1480), new Vector3(32, 12, 24), 0, new Color(0.90f, 0.76f, 0.86f), new Color(0.76f, 0.22f, 0.42f), true, false));
            r.buildings.Add(Bld("bw_showroom", "Raj Motors Showroom", BuildingCategory.Shop, new Vector2(-110, 1480), new Vector3(34, 9, 20), 0, new Color(0.90f, 0.92f, 0.96f), new Color(0.16f, 0.50f, 0.84f), false, false));
            r.buildings.Add(Bld("bw_gunshop", "Vagdi Armoury", BuildingCategory.Shop, new Vector2(140, 1660), new Vector3(20, 7, 16), 0, new Color(0.68f, 0.66f, 0.62f), new Color(0.28f, 0.30f, 0.26f), true, false));
            r.buildings.Add(Bld("bw_garage", "Mahadev Garage", BuildingCategory.Shop, new Vector2(-60, 1670), new Vector3(28, 8, 20), 0, new Color(0.84f, 0.74f, 0.58f), new Color(0.92f, 0.52f, 0.16f), true, false));
            r.buildings.Add(Bld("bw_mandir", "Keshav Mandir", BuildingCategory.PlaceOfWorship, new Vector2(280, 1620), new Vector3(20, 14, 18), 0, new Color(0.96f, 0.88f, 0.72f), new Color(0.94f, 0.52f, 0.14f), false, true));

            r.landmarks.Add(Lm("bw_city", "Banswara City", BuildingCategory.Landmark, new Vector2(0, 1520), new Color(0.98f, 0.78f, 0.22f), false));
            r.landmarks.Add(Lm("bw_coll", "Collectorate", BuildingCategory.Court, new Vector2(-220, 1640), new Color(0.88f, 0.44f, 0.34f), false));
            r.landmarks.Add(Lm("bw_gun", "Gun Shop", BuildingCategory.Shop, new Vector2(140, 1660), new Color(0.92f, 0.30f, 0.28f), false));
            r.landmarks.Add(Lm("bw_gar", "Garage", BuildingCategory.Shop, new Vector2(-60, 1670), new Color(0.96f, 0.60f, 0.18f), false));
            r.landmarks.Add(Lm("anand_sagar", "Anand Sagar", BuildingCategory.Landmark, new Vector2(480, 1560), new Color(0.20f, 0.68f, 0.94f), false));
            r.landmarks.Add(Lm("mahi_dam", "Mahi Dam", BuildingCategory.Landmark, new Vector2(980, 960), new Color(0.18f, 0.74f, 0.88f), false));
            r.landmarks.Add(Lm("jungle", "Teak Jungle", BuildingCategory.Landmark, new Vector2(-640, 720), new Color(0.20f, 0.66f, 0.28f), false));
        }

        private static void AddFastTravelButtons(Transform playerTf)
        {
            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null || playerTf == null) return;
            var safe = hud.transform.Find("SafeArea") as RectTransform;
            var pause = safe != null ? safe.Find("PausePanel") as RectTransform : null;
            if (pause == null) return;

            var oldRow = pause.Find("Phase8TravelRow");
            if (oldRow != null) Object.DestroyImmediate(oldRow.gameObject);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var row = new GameObject("Phase8TravelRow", typeof(RectTransform));
            row.transform.SetParent(pause, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(0f, -236f); rrt.sizeDelta = new Vector2(420f, 34f);

            MakeTpBtn("KUSHALGARH", row.transform, new Vector2(-150f, 0f), playerTf, new Vector3(0, 1.5f, -2f), font);
            MakeTpBtn("JUNGLE", row.transform, new Vector2(-50f, 0f), playerTf, new Vector3(-640, 18f, 720), font);
            MakeTpBtn("MAHI DAM", row.transform, new Vector2(50f, 0f), playerTf, new Vector3(720, 4f, 960), font);
            MakeTpBtn("BANSWARA", row.transform, new Vector2(150f, 0f), playerTf, new Vector3(0, 2f, 1460), font);
        }

        private static void MakeTpBtn(string label, Transform parent, Vector2 pos, Transform target, Vector3 dest, Font font)
        {
            var go = new GameObject("TP_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(94f, 30f);
            go.GetComponent<Image>().color = new Color(0.18f, 0.42f, 0.36f);
            go.AddComponent<FastTravelButton>().Configure(target, dest);

            var lgo = new GameObject("Lbl", typeof(RectTransform), typeof(Text));
            lgo.transform.SetParent(go.transform, false);
            var lrt = lgo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            var t = lgo.GetComponent<Text>();
            t.font = font; t.fontSize = 10; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold; t.text = label;
        }

        private static TownRoadSegment Road(string id, string name, RoadTier tier, SurfaceType surf, float width, params Vector2[] pts)
            => new TownRoadSegment { id = id, roadName = name, tier = tier, surfaceType = surf, widthMeters = width, points = pts };

        private static TownBuildingData Bld(string id, string label, BuildingCategory cat, Vector2 xz, Vector3 size, float yaw, Color wall, Color roof, bool enterable, bool prot)
            => new TownBuildingData { id = id, label = label, category = cat, centerXZ = xz, sizeMeters = size, yawDegrees = yaw, wallColor = wall, roofColor = roof, enterable = enterable, isProtectedNoWeapon = prot };

        private static TownLandmarkIcon Lm(string id, string label, BuildingCategory cat, Vector2 xz, Color col, bool prot)
            => new TownLandmarkIcon { id = id, label = label, category = cat, positionXZ = xz, iconColor = col, isProtectedZone = prot };

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material MakeMat(string name, Color col, float rough)
        {
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name, color = col };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f - rough);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
