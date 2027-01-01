using System.Collections.Generic;
using UnityEngine;

namespace HomeTownStory.Core
{
    /// <summary>
    /// Generates crisp tileable URP surface textures and sleek anti-aliased
    /// rounded mobile game UI sprites at runtime — zero external assets needed!
    /// </summary>
    public static class ProceduralVisuals
    {
        private static readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        public static Texture2D GetGroundTexture()
        {
            if (_texCache.TryGetValue("ground", out var existing)) return existing;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                    float n2 = Mathf.PerlinNoise(x * 0.27f + 13f, y * 0.27f + 7f);
                    float v = n1 * 0.65f + n2 * 0.35f;
                    Color c = Color.Lerp(Palette.GroundDust * 0.86f, Palette.GroundDust * 1.12f, v);
                    if (n2 > 0.78f) c = Color.Lerp(c, Palette.GrassPatch, 0.16f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            _texCache["ground"] = tex;
            return tex;
        }

        public static Texture2D GetAsphaltTexture()
        {
            if (_texCache.TryGetValue("asphalt", out var existing)) return existing;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.45f + 5f, y * 0.45f + 19f);
                    float grain = Mathf.PerlinNoise(x * 1.6f, y * 1.6f);
                    float v = n * 0.55f + grain * 0.45f;
                    Color c = Color.Lerp(Palette.RoadAsphalt * 0.78f, Palette.RoadAsphalt * 1.24f, v);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            _texCache["asphalt"] = tex;
            return tex;
        }

        public static Texture2D GetWallTexture(Color baseColor, int seed)
        {
            string key = $"wall_{ColorUtility.ToHtmlStringRGB(baseColor)}_{seed % 3}";
            if (_texCache.TryGetValue(key, out var existing)) return existing;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float n = Mathf.PerlinNoise((x + seed * 11) * 0.12f, y * 0.12f);
                    float brickLine = (y % 16 == 0) || (((x + (y / 16) * 16) % 32) == 0) ? 0.90f : 1.0f;
                    float band = y < 12 ? 0.80f : (y > s - 8 ? 1.12f : 1.0f);
                    Color c = baseColor * Mathf.Lerp(0.90f, 1.08f, n) * brickLine * band;
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            _texCache[key] = tex;
            return tex;
        }

        public static Texture2D GetGrassTexture()
        {
            if (_texCache.TryGetValue("grass", out var existing)) return existing;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.28f + 3f, y * 0.28f + 9f);
                    Color c = Color.Lerp(Palette.GrassPatch * 0.82f, Palette.GrassPatch * 1.18f, n);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            _texCache["grass"] = tex;
            return tex;
        }

        public static Sprite GetRoundedSprite(float radiusPx = 18f, float borderPx = 2.5f)
        {
            string key = $"rr_{Mathf.RoundToInt(radiusPx)}_{Mathf.RoundToInt(borderPx)}";
            if (_spriteCache.TryGetValue(key, out var existing)) return existing;

            const int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = Mathf.Clamp(radiusPx, 4f, s * 0.48f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - (s - 1) * 0.5f) - (s * 0.5f - r - 1f));
                    float dy = Mathf.Max(0f, Mathf.Abs(y - (s - 1) * 0.5f) - (s * 0.5f - r - 1f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r + 0.5f - dist);
                    // Crisp subtle rim brightening near edge
                    float rim = dist >= r - borderPx && dist <= r + 0.5f ? 1.25f : 1.0f;
                    float grad = Mathf.Lerp(0.84f, 1.08f, (float)y / s);
                    Color c = new Color(Mathf.Clamp01(grad * rim), Mathf.Clamp01(grad * rim), Mathf.Clamp01(grad * rim), alpha);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            float slice = r + 2f;
            var spr = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(slice, slice, slice, slice));
            _spriteCache[key] = spr;
            return spr;
        }

        public static Sprite GetCircleSprite(bool ringOnly = false, float ringThickness = 0.12f)
        {
            string key = ringOnly ? $"ring_{ringThickness:F2}" : "circle_solid";
            if (_spriteCache.TryGetValue(key, out var existing)) return existing;

            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = (s - 1) * 0.5f;
            float outer = s * 0.48f;
            float inner = ringOnly ? outer * (1f - ringThickness) : 0f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(outer + 0.5f - d);
                    if (ringOnly)
                        a *= Mathf.Clamp01(d - inner + 0.5f);
                    float border = !ringOnly && d > outer - 4.5f ? 1.32f : 1.0f;
                    float shade = Mathf.Lerp(0.86f, 1.08f, (float)y / s);
                    tex.SetPixel(x, y, new Color(Mathf.Clamp01(shade * border), Mathf.Clamp01(shade * border), Mathf.Clamp01(shade * border), a));
                }
            }
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache[key] = spr;
            return spr;
        }

        public static Sprite GetArrowSprite()
        {
            if (_spriteCache.TryGetValue("arrow", out var existing)) return existing;
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - 31.5f) / 30f;
                    float ny = (y - 31.5f) / 30f;
                    // Pointing UP arrow chevron
                    bool inside = ny < 0.85f && ny > -0.75f && Mathf.Abs(nx) < (0.85f - ny) * 0.55f;
                    bool cutout = ny < -0.15f && Mathf.Abs(nx) < (-0.15f - ny) * 0.52f;
                    float a = (inside && !cutout) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache["arrow"] = spr;
            return spr;
        }

        public static Sprite LoadLogoSprite()
        {
            if (_spriteCache.TryGetValue("logo", out var existing)) return existing;
            var tex = Resources.Load<Texture2D>("UI/game_logo");
            if (tex == null) return null;
            var spr = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _spriteCache["logo"] = spr;
            return spr;
        }
    }
}
