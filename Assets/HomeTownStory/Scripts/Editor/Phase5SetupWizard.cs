#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HomeTownStory.Combat;
using HomeTownStory.Player;
using HomeTownStory.UI;

namespace HomeTownStory.Editor
{
    public static class Phase5SetupWizard
    {
        private const string RootDir = "Assets/HomeTownStory";
        private const string ConfigDir = RootDir + "/Config";
        private const string WeaponsDir = ConfigDir + "/Weapons";
        private const string Phase3ScenePath = RootDir + "/Scenes/Phase3_KushalgarhGreybox.unity";

        [MenuItem("HomeTown Story/Phase 5/Add Combat & 12-Weapon Roster")]
        public static void BuildPhase5Combat()
        {
            if (!File.Exists(Phase3ScenePath))
            {
                if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                    "Phase 3 Required",
                    "Run Phase 3 (and Phase 4) first so Phase3_KushalgarhGreybox.unity exists.",
                    "OK");
                return;
            }

            Directory.CreateDirectory(WeaponsDir);
            EditorSceneManager.OpenScene(Phase3ScenePath, OpenSceneMode.Single);

            // 1. Build all 12 Section 6 WeaponDefinition ScriptableObjects
            var roster = new List<WeaponDefinition>
            {
                MakeWeapon("fists",    "Fists",           WeaponKind.Melee,          false, true,  false, 10f,   1.8f, 1, 0f,  0f,  0.34f, 0,  0,   0.4f, 1f,  0f,  0f,   0f,   42f, 140f, 0.12f, 10f, new Color(0.91f, 0.72f, 0.56f), Vector3.one * 0.1f),
                MakeWeapon("lathi",    "Lathi",           WeaponKind.Melee,          false, true,  true,  25f,   2.2f, 1, 0f,  0f,  0.46f, 0,  0,   0.4f, 1f,  0f,  0f,   0f,   42f, 120f, 0.16f, 14f, new Color(0.56f, 0.36f, 0.18f), new Vector3(0.06f, 0.06f, 0.95f)),
                MakeWeapon("knife",    "Knife",           WeaponKind.Melee,          false, true,  false, 35f,   2.1f, 1, 0f,  0f,  0.26f, 0,  0,   0.4f, 1f,  0f,  0f,   0f,   42f, 310f, 0.10f, 10f, new Color(0.76f, 0.80f, 0.86f), new Vector3(0.04f, 0.08f, 0.42f)),
                MakeWeapon("sling",    "Slingshot",       WeaponKind.HitscanGun,     false, true,  false, 12f,   20f,  1, 1.2f,0f,  0.42f, 20, 60,  0.9f, 30f, 0f,  0.4f, 0.2f, 44f, 420f, 0.09f, 12f, new Color(0.48f, 0.32f, 0.18f), new Vector3(0.10f, 0.18f, 0.24f)),
                MakeWeapon("pistol",   "Pistol",          WeaponKind.HitscanGun,     false, false, false, 25f,   40f,  1, 0.9f,0f,  0.24f, 12, 72,  1.2f, 50f, 0f,  1.4f, 0.5f, 42f, 220f, 0.13f, 45f, new Color(0.20f, 0.22f, 0.26f), new Vector3(0.08f, 0.14f, 0.32f)),
                MakeWeapon("smg",      "SMG",             WeaponKind.HitscanGun,     true,  false, false, 18f,   35f,  1, 2.8f,0f,  0.09f, 30, 150, 1.4f, 50f, 0f,  0.8f, 0.7f, 44f, 280f, 0.09f, 48f, new Color(0.18f, 0.20f, 0.24f), new Vector3(0.09f, 0.18f, 0.46f)),
                MakeWeapon("shotgun",  "Shotgun",         WeaponKind.Shotgun,        false, false, true,  15f,   12f,  6, 5.2f,0f,  0.72f, 6,  36,  1.8f, 40f, 0f,  4.2f, 1.2f, 46f, 110f, 0.26f, 58f, new Color(0.32f, 0.24f, 0.18f), new Vector3(0.10f, 0.16f, 0.76f)),
                MakeWeapon("rifle",    "Rifle",           WeaponKind.HitscanGun,     true,  false, false, 35f,   80f,  1, 1.1f,0f,  0.14f, 30, 120, 1.6f, 60f, 0f,  1.6f, 0.6f, 38f, 175f, 0.16f, 62f, new Color(0.22f, 0.24f, 0.20f), new Vector3(0.09f, 0.17f, 0.82f)),
                MakeWeapon("sniper",   "Sniper",          WeaponKind.HitscanGun,     false, false, false, 150f,  250f, 1, 0.15f,0f, 1.15f, 5,  25,  2.1f, 90f, 0f,  5.0f, 0.4f, 20f, 95f,  0.30f, 80f, new Color(0.16f, 0.18f, 0.22f), new Vector3(0.09f, 0.16f, 1.05f)),
                MakeWeapon("rocket",   "Rocket Launcher", WeaponKind.RocketLauncher, false, false, true,  500f,  120f, 1, 0f,  7.5f,1.40f, 1,  6,   2.4f, 34f, 4.0f,4.5f, 0.8f, 44f, 75f,  0.42f, 90f, new Color(0.28f, 0.36f, 0.22f), new Vector3(0.18f, 0.20f, 1.05f)),
                MakeWeapon("grenade",  "Grenade",         WeaponKind.Grenade,        false, false, true,  200f,  25f,  1, 0f,  6.5f,0.85f, 5,  10,  1.0f, 18f, 2.2f,0.6f, 0.2f, 48f, 160f, 0.12f, 20f, new Color(0.24f, 0.38f, 0.22f), Vector3.one * 0.16f),
                MakeWeapon("petrol",   "Petrol Bomb",     WeaponKind.PetrolBomb,     false, false, false, 120f,  25f,  1, 0f,  5.2f,0.85f, 5,  10,  1.0f, 17f, 2.0f,0.6f, 0.2f, 48f, 190f, 0.12f, 20f, new Color(0.86f, 0.44f, 0.14f), new Vector3(0.12f, 0.22f, 0.12f))
            };

            var combatCfg = LoadOrCreate<CombatConfig>(ConfigDir + "/CombatConfig.asset");
            combatCfg.weapons = roster;
            EditorUtility.SetDirty(combatCfg);

            // 2. Ensure CombatEffects singleton exists
            var existingFx = GameObject.Find("_CombatFX");
            if (existingFx != null) Object.DestroyImmediate(existingFx);
            new GameObject("_CombatFX").AddComponent<CombatEffects>();

            // 3. Wire PlayerCombat + forward-facing WeaponMount + Throw Arc LineRenderer
            var player = GameObject.Find("Player_Veer");
            if (player != null)
            {
                var combat = player.GetComponent<PlayerCombat>();
                if (combat == null) combat = player.AddComponent<PlayerCombat>();

                var armR = player.transform.Find("Visual/ArmR");
                Transform mount = armR != null ? armR.Find("WeaponMount") : player.transform.Find("WeaponMount");
                if (mount == null)
                {
                    var mGo = new GameObject("WeaponMount");
                    mGo.transform.SetParent(armR != null ? armR : player.transform, false);
                    mGo.transform.localPosition = armR != null ? new Vector3(0f, -0.58f, 0.10f) : new Vector3(0.38f, 1.32f, 0.35f);
                    mGo.transform.localRotation = Quaternion.identity;
                    mount = mGo.transform;
                }

                var oldArc = player.transform.Find("ThrowArcFX");
                if (oldArc != null) Object.DestroyImmediate(oldArc.gameObject);
                var arcGo = new GameObject("ThrowArcFX");
                arcGo.transform.SetParent(player.transform, false);
                var arc = arcGo.AddComponent<LineRenderer>();
                arc.enabled = false;
                arc.startWidth = 0.06f; arc.endWidth = 0.04f;
                arc.material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard")) { color = new Color(0.98f, 0.78f, 0.24f) };
                arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var cam = Camera.main;
                var tpc = cam != null ? cam.GetComponent<ThirdPersonCamera>() : null;
                combat.Configure(combatCfg, cam, tpc, mount, armR, arc);
            }

            // 4. Wire modern minimal Combat HUD (Crosshair, Safe-Zone banner, Weapon Badge, FIRE, AIM, RELOAD, NEXT)
            WireCombatHud();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Phase3ScenePath);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "HomeTown Story — Phase 5 Ready",
                $"Added Combat & all 12 Section 6 weapons to {Phase3ScenePath}:\n• Fists, Lathi, Knife, Slingshot, Pistol, SMG, Shotgun, Rifle, Sniper, Rocket Launcher, Grenade, Petrol Bomb\n• Crosshair aim raycast + subtle aim assist\n• Throw arc preview for Grenade & Petrol Bomb\n• Protected-zone weapon disable inside temples/mosques",
                "OK");
        }

        private static WeaponDefinition MakeWeapon(
            string id, string display, WeaponKind kind, bool auto, bool silent, bool knockdown,
            float dmg, float range, int pellets, float spread, float blastRadius,
            float cooldown, int mag, int reserve, float reload, float projSpd, float fuse,
            float recPitch, float recYaw, float aimFov, float freq, float dur, float noiseR,
            Color col, Vector3 scale)
        {
            var w = LoadOrCreate<WeaponDefinition>($"{WeaponsDir}/Weapon_{id}.asset");
            w.weaponId = id; w.displayName = display; w.kind = kind;
            w.automatic = auto; w.isSilent = silent; w.causesKnockdown = knockdown;
            w.damage = dmg; w.rangeMeters = range; w.pelletsPerShot = pellets;
            w.spreadDegrees = spread; w.areaBlastRadius = blastRadius;
            w.fireCooldownSeconds = cooldown; w.magazineSize = mag;
            w.startingReserveAmmo = reserve; w.reloadSeconds = reload;
            w.projectileSpeed = projSpd; w.throwFuseSeconds = fuse;
            w.recoilPitchDegrees = recPitch; w.recoilYawDegrees = recYaw;
            w.aimFovOverride = aimFov; w.soundFrequencyHz = freq;
            w.soundDuration = dur; w.noiseRadiusMeters = noiseR;
            w.meshColor = col; w.meshScale = scale;
            EditorUtility.SetDirty(w);
            return w;
        }

        private static void WireCombatHud()
        {
            var hud = Object.FindFirstObjectByType<MobileHUDController>();
            if (hud == null) return;
            var safe = hud.transform.Find("SafeArea") as RectTransform;
            if (safe == null) return;

            var old = safe.Find("CombatHUD");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var group = new GameObject("CombatHUD", typeof(RectTransform)).GetComponent<RectTransform>();
            group.SetParent(safe, false);
            group.anchorMin = Vector2.zero; group.anchorMax = Vector2.one;
            group.offsetMin = Vector2.zero; group.offsetMax = Vector2.zero;

            // Center Crosshair Reticle
            var chGo = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            chGo.transform.SetParent(group, false);
            var chRt = chGo.GetComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0.5f, 0.5f); chRt.anchorMax = new Vector2(0.5f, 0.5f);
            chRt.anchoredPosition = Vector2.zero; chRt.sizeDelta = new Vector2(8f, 8f);
            var chImg = chGo.GetComponent<Image>();
            chImg.color = new Color(1f, 1f, 1f, 0.85f);
            chImg.raycastTarget = false;

            // Safe-Zone Banner (places of worship)
            var szGo = new GameObject("SafeZoneBanner", typeof(RectTransform), typeof(Image));
            szGo.transform.SetParent(group, false);
            var szRt = szGo.GetComponent<RectTransform>();
            szRt.anchorMin = new Vector2(0.5f, 1f); szRt.anchorMax = new Vector2(0.5f, 1f);
            szRt.anchoredPosition = new Vector2(0f, -92f); szRt.sizeDelta = new Vector2(280f, 30f);
            szGo.GetComponent<Image>().color = new Color(0.86f, 0.48f, 0.12f, 0.90f);
            MakeText("Txt", szGo.transform, Vector2.zero, 12, Color.white, "SACRED ZONE • WEAPONS OFF", font);
            szGo.SetActive(false);

            // Weapon Badge + Next button (above right thumb)
            var wBadge = new GameObject("WeaponBadge", typeof(RectTransform), typeof(Image), typeof(Button));
            wBadge.transform.SetParent(group, false);
            var wbRt = wBadge.GetComponent<RectTransform>();
            wbRt.anchorMin = new Vector2(1f, 0f); wbRt.anchorMax = new Vector2(1f, 0f);
            wbRt.anchoredPosition = new Vector2(-128f, 244f); wbRt.sizeDelta = new Vector2(198f, 36f);
            wBadge.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.13f, 0.86f);
            wBadge.GetComponent<Button>().onClick.AddListener(hud.OnNextWeaponTap);
            var wTxt = MakeText("Label", wBadge.transform, Vector2.zero, 12, new Color(0.96f, 0.73f, 0.26f), "FISTS", font);

            // Hold-to-Fire button
            var fire = MakeBtn("FIRE", group, new Vector2(1f, 0f), new Vector2(-206f, 148f), new Vector2(88f, 88f), new Color(0.88f, 0.24f, 0.22f, 0.90f), font);
            AddHoldTrigger(fire, hud.OnFireDown, hud.OnFireUp);

            // Hold-to-Aim button
            var aim = MakeBtn("AIM", group, new Vector2(1f, 0f), new Vector2(-296f, 118f), new Vector2(72f, 52f), new Color(0.18f, 0.44f, 0.82f, 0.88f), font);
            AddHoldTrigger(aim, hud.OnAimDown, hud.OnAimUp);

            // Reload button
            var rel = MakeBtn("RELOAD", group, new Vector2(1f, 0f), new Vector2(-128f, 198f), new Vector2(92f, 36f), new Color(0.24f, 0.28f, 0.36f, 0.88f), font);
            rel.GetComponent<Button>().onClick.AddListener(hud.OnReloadTap);

            hud.BindCombatHud(wTxt, chImg, szGo);
        }

        private static GameObject MakeBtn(string label, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color col, Font font)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = col;
            MakeText("Lbl", go.transform, Vector2.zero, 13, Color.white, label, font);
            return go;
        }

        private static Text MakeText(string name, Transform parent, Vector2 pos, int size, Color col, string val, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.anchoredPosition = pos;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = col;
            t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;
            t.text = val; t.raycastTarget = false;
            return t;
        }

        private static void AddHoldTrigger(GameObject go, UnityEngine.Events.UnityAction onDown, UnityEngine.Events.UnityAction onUp)
        {
            var et = go.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onDown?.Invoke());
            et.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onUp?.Invoke());
            et.triggers.Add(up);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
#endif
