using UnityEngine;

namespace HomeTownStory.Core
{
    /// <summary>
    /// Single source of truth for all HomeTown Story colors and shared URP materials.
    /// Uses pre-bundled Resources/BaseMaterials templates so Android IL2CPP builds
    /// NEVER strip URP shaders at export time.
    /// </summary>
    public static class Palette
    {
        // Environment
        public static readonly Color GroundDust      = Hex("#C8A878");
        public static readonly Color GrassPatch      = Hex("#73A657");
        public static readonly Color RoadAsphalt     = Hex("#3E434C");
        public static readonly Color RoadStripe      = Hex("#F2C94C");
        public static readonly Color SidewalkStone   = Hex("#B7A994");
        public static readonly Color WallCream       = Hex("#EFE0C6");
        public static readonly Color WallTerracotta  = Hex("#C96846");
        public static readonly Color WallSandstone   = Hex("#D99B66");
        public static readonly Color WallMint        = Hex("#7FB6A4");
        public static readonly Color WallIndigo      = Hex("#3B5998");
        public static readonly Color WallSaffron     = Hex("#E8A23A");
        public static readonly Color RoofSlate       = Hex("#6D6A75");
        public static readonly Color DoorWood        = Hex("#6B4423");
        public static readonly Color WindowGlass     = Hex("#7BC2E8");
        public static readonly Color FoliageNeem     = Hex("#4E8A4F");
        public static readonly Color TrunkBrown      = Hex("#6E4B2E");
        public static readonly Color WaterPond       = Hex("#3A9AB8");

        // Lighting & Atmosphere (warm golden-hour Rajasthan sunset matching game icon)
        public static readonly Color SkyTop          = Hex("#E85D2A");
        public static readonly Color SkyHorizon      = Hex("#FFC266");
        public static readonly Color SunWarm         = Hex("#FFE4A8");
        public static readonly Color ShadowSlate     = Hex("#4C3D5C");

        // UI & Markers
        public static readonly Color AccentMarigold  = Hex("#F5A623");
        public static readonly Color SafehouseGreen  = Hex("#2ECC71");
        public static readonly Color HealthRed       = Hex("#E74C3C");
        public static readonly Color ArmourBlue      = Hex("#3498DB");
        public static readonly Color StaminaYellow   = Hex("#F1C40F");
        public static readonly Color PanelDark       = new Color(0.08f, 0.10f, 0.14f, 0.88f);
        public static readonly Color PanelLight      = new Color(0.16f, 0.20f, 0.27f, 0.92f);
        public static readonly Color TextPrimary     = Hex("#F8F5EF");
        public static readonly Color TextMuted       = Hex("#C4BFB3");
        public static readonly Color ButtonNeutral   = Hex("#2D3542");
        public static readonly Color ButtonPositive  = Hex("#27AE60");
        public static readonly Color ButtonDanger    = Hex("#C0392B");

        // Vehicles
        public static readonly Color CarRed          = Hex("#D94A38");
        public static readonly Color CarYellow       = Hex("#F2C12E");
        public static readonly Color BikeTeal        = Hex("#1F9D8F");
        public static readonly Color TireDark        = Hex("#23262C");
        public static readonly Color ChromeSilver    = Hex("#C8CDD4");
        public static readonly Color HeadlightGlow   = Hex("#FFF4C2");
        public static readonly Color TailLightRed    = Hex("#FF3B30");

        // Character Customization Swatches
        public static readonly Color[] SkinTones =
        {
            Hex("#F2CCB0"), Hex("#E0AC84"), Hex("#C68652"),
            Hex("#A5673F"), Hex("#7D4A2D"), Hex("#59321C")
        };

        public static readonly Color[] HairColors =
        {
            Hex("#1D1A18"), Hex("#3E291A"), Hex("#6E4728"),
            Hex("#A8793A"), Hex("#8A3024"), Hex("#B8B8C2"),
            Hex("#28558A"), Hex("#9B3D8E")
        };

        public static readonly Color[] ClothingColors =
        {
            Hex("#E87A3E"), Hex("#2E4A6F"), Hex("#D94A38"),
            Hex("#2E8B57"), Hex("#F2C12E"), Hex("#7E4EA8"),
            Hex("#1F9D8F"), Hex("#EFE0C6"), Hex("#343A45"),
            Hex("#E05A9B")
        };

        public static readonly Color[] ShoeColors =
        {
            Hex("#2B2625"), Hex("#6B4423"), Hex("#EFE0C6"),
            Hex("#C94032"), Hex("#2A5E8C")
        };

        private static Material _baseLitTemplate;
        private static Material _baseUnlitTemplate;
        private static Material _baseSkyTemplate;
        private static Font _cachedFont;

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return new Color(1f, 0f, 1f, 1f);
        }

        public static Font GetUIFont()
        {
            if (_cachedFont != null) return _cachedFont;
            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null)
                _cachedFont = Font.CreateDynamicFontFromOSFont("sans-serif", 20);
            return _cachedFont;
        }

        private static Material LoadTemplate(string resourcePath, ref Material cache, params string[] shaderFallbacks)
        {
            if (cache != null) return cache;

            var res = Resources.Load<Material>(resourcePath);
            if (res != null && res.shader != null && res.shader.isSupported)
            {
                cache = res;
                return cache;
            }

            foreach (var name in shaderFallbacks)
            {
                var sh = Shader.Find(name);
                if (sh != null && sh.isSupported)
                {
                    cache = new Material(sh);
                    return cache;
                }
            }
            return null;
        }

        public static Material CreateMaterial(Color color, float smoothness = 0.15f, float metallic = 0f, bool emissive = false)
        {
            Material template = LoadTemplate(
                "BaseMaterials/SimpleLit",
                ref _baseLitTemplate,
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Lit",
                "Standard",
                "Universal Render Pipeline/Unlit",
                "Unlit/Color");

            if (template == null)
            {
                template = LoadTemplate(
                    "BaseMaterials/Unlit",
                    ref _baseUnlitTemplate,
                    "Universal Render Pipeline/Unlit",
                    "Sprites/Default",
                    "UI/Default");
            }

            Material mat;
            if (template != null && template.shader != null)
            {
                mat = new Material(template);
            }
            else
            {
                // Absolute last resort: clone material off a temporary primitive (never throws ArgumentNullException)
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mat = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
                Object.Destroy(tmp);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.4f);
            }
            mat.enableInstancing = true;
            return mat;
        }

        public static Material CreateTexturedMaterial(Color tint, Texture2D tex, Vector2 tiling, float smoothness = 0.14f)
        {
            Material mat = CreateMaterial(tint, smoothness);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
                if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", tex); mat.SetTextureScale("_MainTex", tiling); }
                mat.color = Color.white;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            }
            return mat;
        }

        public static Material CreateSkyMaterial()
        {
            Material template = LoadTemplate(
                "BaseMaterials/ProceduralSky",
                ref _baseSkyTemplate,
                "Skybox/Procedural");

            if (template != null && template.shader != null)
            {
                var mat = new Material(template);
                if (mat.HasProperty("_SkyTint")) mat.SetColor("_SkyTint", SkyTop);
                if (mat.HasProperty("_GroundColor")) mat.SetColor("_GroundColor", SkyHorizon);
                if (mat.HasProperty("_AtmosphereThickness")) mat.SetFloat("_AtmosphereThickness", 1.1f);
                if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1.05f);
                return mat;
            }
            return CreateMaterial(SkyTop);
        }

        public static Color GetBuildingWallColor(int paletteIndex)
        {
            Color[] walls = { WallCream, WallTerracotta, WallSandstone, WallMint, WallSaffron, WallIndigo };
            int idx = Mathf.Abs(paletteIndex) % walls.Length;
            return walls[idx];
        }
    }
}
