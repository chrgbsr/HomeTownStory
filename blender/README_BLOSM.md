# Kushalgarh 4 km × 4 km Real GIS / Blender (`blosm`) Base Map

Centered at **`23.1915° N, 74.4535° E`** (`4000 m × 4000 m`, 1:1 metric scale).

## Exact Bounding Box
- **South:** `23.17353° N`
- **North:** `23.20947° N`
- **West:** `74.43395° E`
- **East:** `74.47305° E`

## Option A — Use with `blosm` (`https://github.com/vvoovv/blosm`)
1. Open **Blender** → *Edit → Preferences → Add-ons → Install...* → select the `blosm` zip from `https://github.com/vvoovv/blosm`.
2. In the **Scripting** tab, open `blender/build_kushalgarh_base_map.py` and click **Run Script**.
   - The script automatically sets the exact `blosm` lat/lon extent **and** imports our real DEM terrain (`Terrain`), real OSM roads (`Roads`), water bodies (`Water`), and exact extruded building footprints (`Buildings`) in clean collections.
3. Optional high-resolution satellite ground texture:
   - Use `blosm` → **Overlay** → select your preferred imagery provider (ArcGIS / Mapbox token / GeoTIFF), **or** save an aligned `4 km × 4 km` PNG to `Data/kushalgarh_4km_satellite.png` and re-run — the script maps it 1:1 to `Terrain` UVs.

## Option B — Export directly to Unity / Unreal Engine 5
Run in a terminal:
```bash
blender --background --python blender/build_kushalgarh_base_map.py -- --export
```
Outputs:
- `blender/kushalgarh_4km_base.blend`
- `blender/kushalgarh_4km_base.fbx` (Unity Y-up)
- `blender/kushalgarh_4km_base.glb`

> **Note for Antigravity live Blender control:** To let Antigravity drive Blender directly, open Blender and enable the official **Blender Lab MCP** add-on (https://www.blender.org/lab/mcp-server/).
