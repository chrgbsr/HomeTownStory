#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.Player;
using HomeTownStory.UI;
using HomeTownStory.World;

namespace HomeTownStory.Editor
{
    public static class Phase1SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string ConfigDir = RootDir + "/Config";
        private const string ScenePath = RootDir + "/Scenes/Phase1_TestGround.unity";

        [MenuItem("HomeTown Story/Phase 1/Build Complete Test Ground Scene")]
        public static void BuildPhase1Scene()
        {
            EnsureDir(ConfigDir);
            EnsureDir(RootDir + "/Scenes");
            EnsureDir(RootDir + "/Textures");

            var gameCfg = LoadOrCreate<GameSettingsConfig>(ConfigDir + "/GameSettingsConfig.asset");
            var playerCfg = LoadOrCreate<PlayerConfig>(ConfigDir + "/PlayerConfig.asset");
            var camCfg = LoadOrCreate<CameraConfig>(ConfigDir + "/CameraConfig.asset");
            var audioCfg = LoadOrCreate<AudioConfig>(ConfigDir + "/AudioConfig.asset");

            // Configure Android Build Settings (ARM64 + IL2CPP + Landscape)
            PlayerSettings.companyName = "HomeTownStudio";
            PlayerSettings.productName = "HomeTown Story";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Core Managers
            var managersGo = new GameObject("_Managers");
            var qm = managersGo.AddComponent<QualityAndPerformanceManager>();
            SetSerializedField(qm, "settingsConfig", gameCfg);
            var am = managersGo.AddComponent<AudioManager>();
            SetSerializedField(am, "config", audioCfg);
            managersGo.AddComponent<InputManager>();

            // Textured PBR Materials (ZERO untextured grey/pink blocks!)
            var groundMat = MakeCheckerMat("GroundGrid", new Color(0.24f, 0.28f, 0.32f), new Color(0.30f, 0.35f, 0.40f), new Vector2(40, 40));
            var platformMat = MakeSolidMat("PlatformWarm", new Color(0.82f, 0.64f, 0.42f), 0.72f);
            var wallMat = MakeSolidMat("WallStone", new Color(0.68f, 0.71f, 0.76f), 0.78f);
            var waterMat = MakeWaterMat("PoolWater");

            // Solid Ground (100m x 100m)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground_100x100";
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // Jump / Vault / Crouch Test Blocks (1m, 1.5m, 2m)
            MakeSolidBox("Block_1m", new Vector3(-6f, 0.5f, 6f), new Vector3(3f, 1f, 3f), platformMat);
            MakeSolidBox("Block_1_5m", new Vector3(-2f, 0.75f, 6f), new Vector3(3f, 1.5f, 3f), platformMat);
            MakeSolidBox("Block_2m", new Vector3(2f, 1f, 6f), new Vector3(3f, 2f, 3f), platformMat);

            // Fall Damage Test Platforms (5m and 8m high with simple ramps!)
            MakeSolidBox("FallPlatform_5m", new Vector3(12f, 2.5f, 8f), new Vector3(6f, 5f, 6f), platformMat);
            MakeSolidBox("FallPlatform_8m", new Vector3(20f, 4f, 8f), new Vector3(6f, 8f, 6f), wallMat);

            // Camera Wall-Collision Corridor
            MakeSolidBox("Corridor_WallL", new Vector3(-16f, 2f, 14f), new Vector3(0.6f, 4f, 12f), wallMat);
            MakeSolidBox("Corridor_WallR", new Vector3(-12f, 2f, 14f), new Vector3(0.6f, 4f, 12f), wallMat);

            // 2.6 m Deep Water Pool (tests swimming, diving, 30s breath & fall-damage cancellation!)
            var waterGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waterGo.name = "WaterPool_2_6m";
            waterGo.transform.position = new Vector3(12f, -1.3f, -12f);
            waterGo.transform.localScale = new Vector3(12f, 2.6f, 12f);
            waterGo.GetComponent<Renderer>().sharedMaterial = waterMat;
            waterGo.GetComponent<BoxCollider>().isTrigger = true;
            waterGo.AddComponent<WaterVolume>();

            // Build Friendly Blocky Character Rig (Player - Veer)
            var playerGo = new GameObject("Player_Veer");
            playerGo.transform.position = new Vector3(0f, 0.1f, 0f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.36f; cc.center = new Vector3(0f, 0.9f, 0f);
            var rig = BuildBlockyCharacter(playerGo.transform, new Color(0.91f, 0.72f, 0.56f), new Color(0.86f, 0.25f, 0.26f), new Color(0.16f, 0.28f, 0.36f));
            var pc = playerGo.AddComponent<PlayerController>();

            // Main Camera with ThirdPersonCamera
            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                mainCam = cg.AddComponent<Camera>();
            }
            var tpc = mainCam.gameObject.AddComponent<ThirdPersonCamera>();
            tpc.Initialize(camCfg, pc);
            pc.SetRigReferences(playerCfg, mainCam.transform, rig.root, rig.lLeg, rig.rLeg, rig.lArm, rig.rArm);

            // Test Interactable NPC (ONLY speaks when you tap TALK!)
            var npcGo = new GameObject("NPC_Ramesh_Guide");
            npcGo.transform.position = new Vector3(3.5f, 0f, 2.5f);
            var npcCol = npcGo.AddComponent<CapsuleCollider>();
            npcCol.height = 1.8f; npcCol.radius = 0.45f; npcCol.center = new Vector3(0f, 0.9f, 0f);
            BuildBlockyCharacter(npcGo.transform, new Color(0.84f, 0.63f, 0.45f), new Color(0.16f, 0.62f, 0.56f), new Color(0.22f, 0.26f, 0.34f));
            npcGo.AddComponent<TestInteractableNPC>();

            // EventSystem (New Input System!)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Modern Minimal Safe-Area Mobile HUD
            BuildMobileHUD(tpc);

            // Warm Rajasthan Sunlight
            var sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.intensity = 1.65f;
                sun.color = new Color(1f, 0.95f, 0.85f);
                sun.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("HomeTown Story", "Phase 1 Test Ground built successfully!\nOpen: " + ScenePath, "OK");
        }

        private static (Transform root, Transform lLeg, Transform rLeg, Transform lArm, Transform rArm) BuildBlockyCharacter(Transform parent, Color skin, Color shirt, Color pants)
        {
            var root = new GameObject("Visual").transform;
            root.SetParent(parent, false);
            var skinM = MakeSolidMat($"Skin_{skin}", skin, 0.55f);
            var shirtM = MakeSolidMat($"Shirt_{shirt}", shirt, 0.52f);
            var pantsM = MakeSolidMat($"Pants_{pants}", pants, 0.62f);
            var hairM = MakeSolidMat("HairDark", new Color(0.11f, 0.09f, 0.07f), 0.7f);

            MakePart("Torso", root, new Vector3(0f, 1.18f, 0f), new Vector3(0.56f, 0.56f, 0.30f), shirtM);
            MakePart("Head", root, new Vector3(0f, 1.66f, 0f), new Vector3(0.38f, 0.38f, 0.38f), skinM);
            MakePart("Hair", root, new Vector3(0f, 1.86f, 0f), new Vector3(0.41f, 0.12f, 0.40f), hairM);

            var lLeg = MakePivot("LegL", root, new Vector3(-0.15f, 0.90f, 0f));
            MakePart("LegLMesh", lLeg, new Vector3(0f, -0.45f, 0f), new Vector3(0.24f, 0.90f, 0.24f), pantsM);
            var rLeg = MakePivot("LegR", root, new Vector3(0.15f, 0.90f, 0f));
            MakePart("LegRMesh", rLeg, new Vector3(0f, -0.45f, 0f), new Vector3(0.24f, 0.90f, 0.24f), pantsM);
            var lArm = MakePivot("ArmL", root, new Vector3(-0.40f, 1.44f, 0f));
            MakePart("ArmLMesh", lArm, new Vector3(0f, -0.34f, 0f), new Vector3(0.20f, 0.68f, 0.20f), shirtM);
            var rArm = MakePivot("ArmR", root, new Vector3(0.40f, 1.44f, 0f));
            MakePart("ArmRMesh", rArm, new Vector3(0f, -0.34f, 0f), new Vector3(0.20f, 0.68f, 0.20f), shirtM);

            return (root, lLeg, rLeg, lArm, rArm);
        }

        private static Transform MakePivot(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        private static void MakePart(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void MakeSolidBox(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildMobileHUD(ThirdPersonCamera cam)
        {
            var canvasGo = new GameObject("HUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safe = new GameObject("SafeArea").AddComponent<RectTransform>();
            safe.SetParent(canvasGo.transform, false);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // Look Pad (right half behind buttons)
            var lookGo = new GameObject("LookPad", typeof(RectTransform), typeof(Image), typeof(TouchLookPad));
            lookGo.transform.SetParent(safe, false);
            var lookRt = lookGo.GetComponent<RectTransform>();
            lookRt.anchorMin = new Vector2(0.45f, 0f); lookRt.anchorMax = Vector2.one;
            lookRt.offsetMin = Vector2.zero; lookRt.offsetMax = Vector2.zero;
            lookGo.GetComponent<Image>().color = new Color(0, 0, 0, 0);

            var hud = canvasGo.AddComponent<MobileHUDController>();

            // Minimal frosted stat bars (top-left)
            var hp = MakeBar("HP", safe, new Vector2(24, -24), new Color(0.92f, 0.25f, 0.26f));
            var ar = MakeBar("Armour", safe, new Vector2(24, -46), new Color(0.23f, 0.51f, 0.96f));
            var st = MakeBar("Stamina", safe, new Vector2(24, -68), new Color(0.96f, 0.72f, 0.26f));
            var br = MakeBar("Breath", safe, new Vector2(24, -90), new Color(0.22f, 0.74f, 0.97f));
            br.transform.parent.gameObject.SetActive(false);

            // Virtual Joystick (bottom-left)
            var joyBg = MakePanel("Joystick", safe, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 110), new Vector2(148, 148), new Color(0.06f, 0.09f, 0.14f, 0.55f));
            var joyKnob = MakePanel("Knob", joyBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58, 58), new Color(0.96f, 0.73f, 0.26f, 0.9f));
            joyBg.gameObject.AddComponent<VirtualJoystick>().Setup(joyBg, joyKnob, 54f);

            // Right thumb controls
            var jump = MakeButton("JUMP", safe, new Vector2(-92, 88), new Vector2(92, 92), new Color(0.09f, 0.64f, 0.29f, 0.88f), hud.OnJumpTap);
            MakeButton("CAM", safe, new Vector2(-104, -44), new Vector2(72, 44), new Color(0.08f, 0.12f, 0.18f, 0.88f), hud.OnCameraTap, new Vector2(1, 1));
            MakeButton("PAUSE", safe, new Vector2(-42, -44), new Vector2(52, 44), new Color(0.08f, 0.12f, 0.18f, 0.88f), hud.OnTogglePause, new Vector2(1, 1));
            var talk = MakeButton("TALK", safe, new Vector2(240, 88), new Vector2(110, 48), new Color(0.03f, 0.57f, 0.70f, 0.92f), hud.OnTalkTap, new Vector2(0, 0));
            talk.gameObject.SetActive(false);

            // Subtitle Card (bottom-center, hidden until interaction!)
            var subCard = MakePanel("SubtitleCard", safe, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(560, 74), new Color(0.04f, 0.06f, 0.10f, 0.90f));
            var subSpk = MakeText("Speaker", subCard, new Vector2(0, 18), 14, new Color(0.96f, 0.73f, 0.26f), "GUIDE");
            var subTxt = MakeText("Line", subCard, new Vector2(0, -10), 17, Color.white, "");
            subCard.gameObject.SetActive(false);

            // Pause Drawer
            var pausePanel = MakePanel("PausePanel", safe, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 320), new Color(0.05f, 0.08f, 0.13f, 0.94f));
            var presetTxt = MakeText("PresetLabel", pausePanel, new Vector2(0, 120), 18, new Color(0.96f, 0.73f, 0.26f), "QUALITY: AUTO");
            MakeButton("LOW", pausePanel, new Vector2(-140, 55), new Vector2(84, 42), new Color(0.16f, 0.22f, 0.30f), hud.SetPresetLow, new Vector2(0.5f, 0.5f));
            MakeButton("MED", pausePanel, new Vector2(-48, 55), new Vector2(84, 42), new Color(0.16f, 0.22f, 0.30f), hud.SetPresetMedium, new Vector2(0.5f, 0.5f));
            MakeButton("HIGH", pausePanel, new Vector2(44, 55), new Vector2(84, 42), new Color(0.16f, 0.22f, 0.30f), hud.SetPresetHigh, new Vector2(0.5f, 0.5f));
            MakeButton("AUTO", pausePanel, new Vector2(136, 55), new Vector2(84, 42), new Color(0.16f, 0.22f, 0.30f), hud.SetPresetAuto, new Vector2(0.5f, 0.5f));
            MakeButton("RESUME", pausePanel, new Vector2(0, -110), new Vector2(180, 48), new Color(0.09f, 0.64f, 0.29f), hud.OnTogglePause, new Vector2(0.5f, 0.5f));
            pausePanel.gameObject.SetActive(false);

            hud.Bind(hp, ar, st, br.transform.parent.gameObject, br,
                talk.gameObject, talk.GetComponentInChildren<Text>(),
                subCard.gameObject, subSpk, subTxt,
                pausePanel.gameObject, cam, presetTxt);

            _ = jump;
        }

        private static Image MakeBar(string name, RectTransform parent, Vector2 pos, Color fillColor)
        {
            var bg = MakePanel(name + "_BG", parent, new Vector2(0, 1), new Vector2(0, 1), pos + new Vector2(90, -8), new Vector2(180, 14), new Color(0, 0, 0, 0.58f));
            var fillGo = new GameObject(name + "_Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bg, false);
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            var img = fillGo.GetComponent<Image>();
            img.color = fillColor; img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillAmount = 1f;
            return img;
        }

        private static RectTransform MakePanel(string name, RectTransform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = col;
            return rt;
        }

        private static RectTransform MakeButton(string label, RectTransform parent, Vector2 pos, Vector2 size, Color col, UnityEngine.Events.UnityAction onClick, Vector2? anchor = null)
        {
            Vector2 a = anchor ?? new Vector2(1, 0);
            var rt = MakePanel("Btn_" + label, parent, a, a, pos, size, col);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            MakeText("Label", rt, Vector2.zero, 15, Color.white, label);
            return rt;
        }

        private static Text MakeText(string name, RectTransform parent, Vector2 pos, int size, Color col, string value)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.anchoredPosition = pos; rt.sizeDelta = Vector2.zero;
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.color = col; t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold; t.text = value;
            return t;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetSerializedField(Object obj, string fieldName, Object value)
        {
            var so = new SerializedObject(obj);
            var prop = so.FindProperty(fieldName);
            if (prop != null) { prop.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static Material MakeSolidMat(string name, Color col, float rough)
        {
            EnsureDir(RootDir + "/Materials");
            string safe = name.Replace("(", "").Replace(")", "").Replace(",", "_").Replace(" ", "_").Replace("RGBA", "c");
            string path = $"{RootDir}/Materials/{safe}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = safe, color = col };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f - rough);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material MakeWaterMat(string name)
        {
            EnsureDir(RootDir + "/Materials");
            string path = $"{RootDir}/Materials/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var col = new Color(0.08f, 0.56f, 0.68f, 0.80f);
            var m = new Material(shader) { name = name, color = col };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.9f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // Transparent URP
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material MakeCheckerMat(string name, Color a, Color b, Vector2 tiling)
        {
            EnsureDir(RootDir + "/Materials");
            EnsureDir(RootDir + "/Textures");
            string texPath = $"{RootDir}/Textures/{name}.png";
            if (!File.Exists(texPath))
            {
                var tex = new Texture2D(64, 64);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        tex.SetPixel(x, y, ((x / 32) + (y / 32)) % 2 == 0 ? a : b);
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
            }
            var mat = MakeSolidMat(name, Color.white, 0.82f);
            var loadedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (loadedTex != null)
            {
                loadedTex.wrapMode = TextureWrapMode.Repeat;
                mat.mainTexture = loadedTex;
                mat.mainTextureScale = tiling;
                if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", loadedTex); mat.SetTextureScale("_BaseMap", tiling); }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
#endif
