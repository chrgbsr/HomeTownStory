using System;
using UnityEngine;

namespace HomeTownStory.World
{
    /// <summary>
    /// Tracks fog-of-exploration cells across the active TownRegionData.
    /// Zero per-frame allocation: only updates the byte mask and texture when entering new cells.
    /// </summary>
    public class WorldFogOfWar : MonoBehaviour
    {
        public Texture2D FogTexture { get; private set; }
        public int Resolution { get; private set; }
        public bool IsDirty { get; set; }
        public float ExploredFraction => _totalCells > 0 ? _exploredCount / (float)_totalCells : 0f;

        private byte[] _mask;
        private Color32[] _pixels;
        private int _totalCells;
        private int _exploredCount;
        private Vector2Int _lastRevealCell = new Vector2Int(-999, -999);

        public void Initialize(int resolution)
        {
            Resolution = Mathf.Clamp(resolution, 16, 256);
            _totalCells = Resolution * Resolution;
            _mask = new byte[_totalCells];
            _pixels = new Color32[_totalCells];
            _exploredCount = 0;
            _lastRevealCell = new Vector2Int(-999, -999);

            Color32 unexplored = new Color32(10, 14, 22, 220);
            for (int i = 0; i < _totalCells; i++) _pixels[i] = unexplored;

            if (FogTexture != null) Destroy(FogTexture);
            FogTexture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false)
            {
                name = "RegionFogOfWar",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            FogTexture.SetPixels32(_pixels);
            FogTexture.Apply(false, false);
            IsDirty = true;
        }

        public void RevealAround(TownRegionData region, Vector3 worldPos, float radiusMeters)
        {
            if (region == null || _mask == null) return;
            Vector2 uv = region.WorldToMapUV(worldPos.x, worldPos.z);
            int cx = Mathf.Clamp(Mathf.FloorToInt(uv.x * Resolution), 0, Resolution - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt(uv.y * Resolution), 0, Resolution - 1);

            if (cx == _lastRevealCell.x && cz == _lastRevealCell.y) return;
            _lastRevealCell = new Vector2Int(cx, cz);

            float cellRadius = (radiusMeters / Mathf.Max(1f, region.worldSizeMeters)) * Resolution;
            int r = Mathf.CeilToInt(cellRadius);
            float rSq = cellRadius * cellRadius;
            bool changed = false;

            Color32 clearCol = new Color32(0, 0, 0, 0);
            Color32 softEdge = new Color32(10, 14, 22, 110);

            for (int dz = -r; dz <= r; dz++)
            {
                int nz = cz + dz;
                if (nz < 0 || nz >= Resolution) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    int nx = cx + dx;
                    if (nx < 0 || nx >= Resolution) continue;
                    float dSq = dx * dx + dz * dz;
                    if (dSq > rSq) continue;

                    int idx = nz * Resolution + nx;
                    if (_mask[idx] < 2 && dSq <= rSq * 0.65f)
                    {
                        if (_mask[idx] == 0) _exploredCount++;
                        _mask[idx] = 2;
                        _pixels[idx] = clearCol;
                        changed = true;
                    }
                    else if (_mask[idx] == 0)
                    {
                        _mask[idx] = 1;
                        _pixels[idx] = softEdge;
                        _exploredCount++;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                FogTexture.SetPixels32(_pixels);
                FogTexture.Apply(false, false);
                IsDirty = true;
            }
        }

        public bool IsExplored(TownRegionData region, Vector2 worldXZ)
        {
            if (region == null || _mask == null) return true;
            Vector2 uv = region.WorldToMapUV(worldXZ.x, worldXZ.y);
            int cx = Mathf.Clamp(Mathf.FloorToInt(uv.x * Resolution), 0, Resolution - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt(uv.y * Resolution), 0, Resolution - 1);
            return _mask[cz * Resolution + cx] > 0;
        }

        public byte[] ExportMaskCopy()
        {
            if (_mask == null) return Array.Empty<byte>();
            var copy = new byte[_mask.Length];
            Buffer.BlockCopy(_mask, 0, copy, 0, _mask.Length);
            return copy;
        }

        public void ImportMask(byte[] savedMask)
        {
            if (_mask == null || savedMask == null || savedMask.Length != _mask.Length) return;
            Buffer.BlockCopy(savedMask, 0, _mask, 0, _mask.Length);
            _exploredCount = 0;
            Color32 unexplored = new Color32(10, 14, 22, 220);
            Color32 softEdge = new Color32(10, 14, 22, 110);
            Color32 clearCol = new Color32(0, 0, 0, 0);
            for (int i = 0; i < _totalCells; i++)
            {
                if (_mask[i] >= 2) { _pixels[i] = clearCol; _exploredCount++; }
                else if (_mask[i] == 1) { _pixels[i] = softEdge; _exploredCount++; }
                else _pixels[i] = unexplored;
            }
            FogTexture.SetPixels32(_pixels);
            FogTexture.Apply(false, false);
            IsDirty = true;
        }

        private void OnDestroy()
        {
            if (FogTexture != null) Destroy(FogTexture);
        }
    }
}
