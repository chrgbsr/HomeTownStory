"""
Blender 4.x / 3.6+ Base Map Builder for Kushalgarh, Banswara, Rajasthan, India
Center: 23.1915 N, 74.4535 E  |  Area: 4 km x 4 km (1:1 metric scale)

Works in TWO modes automatically:
  1. BLOSM mode (when https://github.com/vvoovv/blosm add-on is installed & enabled):
     Configures exact 4 km x 4 km geographic extent centered at (23.1915, 74.4535),
     ready to import real Terrain (SRTM), OpenStreetMap vectors, and Satellite overlay.
  2. Direct GIS mode (zero paid API keys required — uses bundled real data):
     Reads Assets/Resources/TownData/kushalgarh_4km_dem.json and
     Assets/Resources/TownData/kushalgarh_4km_unity.json directly into clean
     game-ready collections: Terrain, Roads, Water, Buildings.

Usage inside Blender:
  Scripting tab -> Open this file -> Run Script
OR headless CLI:
  blender --background --python blender/build_kushalgarh_base_map.py -- --export
"""
import json, math, os, sys
import bpy
import bmesh
from mathutils import Vector

CENTER_LAT = 23.1915
CENTER_LON = 74.4535
SIZE_M = 4000.0
HALF_M = SIZE_M * 0.5
M_PER_DEG_LAT = 111320.0
M_PER_DEG_LON = 111320.0 * math.cos(math.radians(CENTER_LAT))
SOUTH = CENTER_LAT - HALF_M / M_PER_DEG_LAT
NORTH = CENTER_LAT + HALF_M / M_PER_DEG_LAT
WEST = CENTER_LON - HALF_M / M_PER_DEG_LON
EAST = CENTER_LON + HALF_M / M_PER_DEG_LON

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.dirname(SCRIPT_DIR)
DEM_PATH = os.path.join(REPO_ROOT, "Assets", "Resources", "TownData", "kushalgarh_4km_dem.json")
OSM_PATH = os.path.join(REPO_ROOT, "Assets", "Resources", "TownData", "kushalgarh_4km_unity.json")
SAT_PATH = os.path.join(REPO_ROOT, "Data", "kushalgarh_4km_satellite.png")
BLEND_OUT = os.path.join(SCRIPT_DIR, "kushalgarh_4km_base.blend")
FBX_OUT = os.path.join(SCRIPT_DIR, "kushalgarh_4km_base.fbx")
GLB_OUT = os.path.join(SCRIPT_DIR, "kushalgarh_4km_base.glb")


def ensure_collection(name):
    if name in bpy.data.collections:
        col = bpy.data.collections[name]
    else:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def link_to_collection(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def make_material(name, rgba, rough=0.85, image_path=None):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = rough
        if image_path and os.path.exists(image_path):
            tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(image_path, check_existing=True)
            uv = mat.node_tree.nodes.new("ShaderNodeTexCoord")
            mat.node_tree.links.new(uv.outputs["UV"], tex.inputs["Vector"])
            mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


def sample_dem(dem, wx, wy):
    """Bilinear sample on 1:1 metric DEM (Blender X=East, Y=North)."""
    n = dem["gridSize"]
    u = max(0.0, min(1.0, (wx + HALF_M) / SIZE_M))
    v = max(0.0, min(1.0, (wy + HALF_M) / SIZE_M))
    gx = u * (n - 1)
    gy = v * (n - 1)
    x0, y0 = int(gx), int(gy)
    x1, y1 = min(x0 + 1, n - 1), min(y0 + 1, n - 1)
    fx, fy = gx - x0, gy - y0
    h = dem["heights"]
    h00 = h[y0 * n + x0]
    h10 = h[y0 * n + x1]
    h01 = h[y1 * n + x0]
    h11 = h[y1 * n + x1]
    return (h00 * (1 - fx) + h10 * fx) * (1 - fy) + (h01 * (1 - fx) + h11 * fx) * fy


def build_terrain(dem, col):
    res = 64  # Clean 4096-quad grid (4km / 64 = 62.5m spacing, mobile-friendly!)
    mesh = bpy.data.meshes.new("Kushalgarh_Terrain_Mesh")
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    center_h = sample_dem(dem, 0.0, 0.0)
    verts = []
    for iy in range(res + 1):
        v = iy / res
        wy = -HALF_M + v * SIZE_M
        row = []
        for ix in range(res + 1):
            u = ix / res
            wx = -HALF_M + u * SIZE_M
            wz = sample_dem(dem, wx, wy) - center_h
            row.append(bm.verts.new((wx, wy, wz)))
        verts.append(row)

    for iy in range(res):
        for ix in range(res):
            f = bm.faces.new((
                verts[iy][ix],
                verts[iy][ix + 1],
                verts[iy + 1][ix + 1],
                verts[iy + 1][ix],
            ))
            f.smooth = True
            uvs = [
                (ix / res, iy / res),
                ((ix + 1) / res, iy / res),
                ((ix + 1) / res, (iy + 1) / res),
                (ix / res, (iy + 1) / res),
            ]
            for loop, uv in zip(f.loops, uvs):
                loop[uv_layer].uv = uv

    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("Kushalgarh_Terrain", mesh)
    link_to_collection(obj, col)
    sat_mat = make_material("Mat_Terrain_Satellite", (0.56, 0.52, 0.40, 1.0), 0.92, SAT_PATH)
    obj.data.materials.append(sat_mat)
    return obj, center_h


def build_roads(osm, dem, center_h, col):
    mat = make_material("Mat_Roads_Asphalt", (0.16, 0.17, 0.19, 1.0), 0.88)
    bm = bmesh.new()
    for r in osm.get("roads", []):
        pts = r.get("points", [])
        if len(pts) < 2:
            continue
        hw = float(r.get("width", 6.0)) * 0.5
        for i in range(len(pts) - 1):
            p0 = Vector((pts[i]["x"], pts[i]["y"], 0.0))
            p1 = Vector((pts[i + 1]["x"], pts[i + 1]["y"], 0.0))
            d = p1 - p0
            if d.length < 0.5:
                continue
            d.normalize()
            perp = Vector((-d.y, d.x, 0.0)) * hw
            z0 = sample_dem(dem, p0.x, p0.y) - center_h + 0.18
            z1 = sample_dem(dem, p1.x, p1.y) - center_h + 0.18
            v0 = bm.verts.new((p0.x + perp.x, p0.y + perp.y, z0))
            v1 = bm.verts.new((p0.x - perp.x, p0.y - perp.y, z0))
            v2 = bm.verts.new((p1.x - perp.x, p1.y - perp.y, z1))
            v3 = bm.verts.new((p1.x + perp.x, p1.y + perp.y, z1))
            try:
                bm.faces.new((v0, v1, v2, v3))
            except ValueError:
                pass
    mesh = bpy.data.meshes.new("Kushalgarh_Roads_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Kushalgarh_Roads", mesh)
    link_to_collection(obj, col)
    obj.data.materials.append(mat)
    return obj


def build_water(osm, dem, center_h, col):
    mat = make_material("Mat_Water_Bodies", (0.14, 0.45, 0.62, 1.0), 0.15)
    bm = bmesh.new()
    for w in osm.get("water", []):
        pts = w.get("points", [])
        if w.get("isLine") and len(pts) >= 2:
            hw = 5.0
            for i in range(len(pts) - 1):
                p0 = Vector((pts[i]["x"], pts[i]["y"], 0.0))
                p1 = Vector((pts[i + 1]["x"], pts[i + 1]["y"], 0.0))
                d = p1 - p0
                if d.length < 0.5:
                    continue
                d.normalize()
                perp = Vector((-d.y, d.x, 0.0)) * hw
                z0 = sample_dem(dem, p0.x, p0.y) - center_h + 0.08
                z1 = sample_dem(dem, p1.x, p1.y) - center_h + 0.08
                try:
                    bm.faces.new((
                        bm.verts.new((p0.x + perp.x, p0.y + perp.y, z0)),
                        bm.verts.new((p0.x - perp.x, p0.y - perp.y, z0)),
                        bm.verts.new((p1.x - perp.x, p1.y - perp.y, z1)),
                        bm.verts.new((p1.x + perp.x, p1.y + perp.y, z1)),
                    ))
                except ValueError:
                    pass
        elif len(pts) >= 3:
            z_avg = sum(sample_dem(dem, p["x"], p["z"]) - center_h for p in pts) / len(pts) + 0.12
            vs = [bm.verts.new((p["x"], p["z"], z_avg)) for p in pts[:-1]] if len(pts) > 3 else [bm.verts.new((p["x"], p["z"], z_avg)) for p in pts]
            try:
                bm.faces.new(vs)
            except ValueError:
                pass
    mesh = bpy.data.meshes.new("Kushalgarh_Water_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Kushalgarh_Water", mesh)
    link_to_collection(obj, col)
    obj.data.materials.append(mat)
    return obj


def build_buildings(osm, dem, center_h, col):
    mat = make_material("Mat_Buildings_Rajasthani", (0.85, 0.72, 0.58, 1.0), 0.78)
    bm = bmesh.new()
    for b in osm.get("buildings", []):
        poly = b.get("poly", [])
        if len(poly) < 3:
            continue
        # Remove closing duplicate vertex
        if (poly[0]["x"], poly[0]["z"]) == (poly[-1]["x"], poly[-1]["z"]):
            poly = poly[:-1]
        if len(poly) < 3:
            continue
        base_z = sample_dem(dem, b["cx"], b["cz"]) - center_h - 0.5
        top_z = base_z + float(b.get("h", 6.8)) + 0.5
        bot_vs = [bm.verts.new((p["x"], p["z"], base_z)) for p in poly]
        top_vs = [bm.verts.new((p["x"], p["z"], top_z)) for p in poly]
        n = len(poly)
        for i in range(n):
            j = (i + 1) % n
            try:
                bm.faces.new((bot_vs[i], bot_vs[j], top_vs[j], top_vs[i]))
            except ValueError:
                pass
        try:
            bm.faces.new(top_vs)  # Flat roof
        except ValueError:
            pass

    mesh = bpy.data.meshes.new("Kushalgarh_Buildings_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Kushalgarh_Buildings", mesh)
    link_to_collection(obj, col)
    obj.data.materials.append(mat)
    return obj


def configure_blosm_if_installed():
    """Configures https://github.com/vvoovv/blosm automatically if enabled in Blender."""
    if not hasattr(bpy.context.scene, "blosm"):
        print("[Kushalgarh] blosm add-on not enabled — using direct bundled DEM + OSM JSON.")
        return False
    bl = bpy.context.scene.blosm
    bl.minLat = SOUTH
    bl.maxLat = NORTH
    bl.minLon = WEST
    bl.maxLon = EAST
    bl.mode = "3Drealistic"
    print(f"[Kushalgarh] Configured blosm extent: ({SOUTH:.5f}, {WEST:.5f}) -> ({NORTH:.5f}, {EAST:.5f})")
    return True


def main():
    # Clear default cube/light/camera without factory reset (preserves MCP add-ons!)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

    configure_blosm_if_installed()

    if not os.path.exists(DEM_PATH) or not os.path.exists(OSM_PATH):
        raise FileNotFoundError("Run Data/fetch_kushalgarh_4km_gis.py first!")

    with open(DEM_PATH, "r", encoding="utf-8") as f:
        dem = json.load(f)
    with open(OSM_PATH, "r", encoding="utf-8") as f:
        osm = json.load(f)

    c_ter = ensure_collection("Terrain")
    c_rds = ensure_collection("Roads")
    c_wtr = ensure_collection("Water")
    c_bld = ensure_collection("Buildings")

    _, center_h = build_terrain(dem, c_ter)
    build_roads(osm, dem, center_h, c_rds)
    build_water(osm, dem, center_h, c_wtr)
    build_buildings(osm, dem, center_h, c_bld)

    # Apply transforms (Scale 1.0, Rotation 0) cleanly for Unity / Unreal Engine 5
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)
    print(f"[Kushalgarh] Saved {BLEND_OUT}")

    if "--export" in sys.argv:
        bpy.ops.export_scene.fbx(filepath=FBX_OUT, use_selection=False, axis_forward="-Z", axis_up="Y")
        bpy.ops.export_scene.gltf(filepath=GLB_OUT, export_format="GLB")
        print(f"[Kushalgarh] Exported FBX & GLB -> {FBX_OUT} / {GLB_OUT}")


if __name__ == "__main__":
    main()
