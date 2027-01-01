"""
Fetches real 4km x 4km GIS data centered at Kushalgarh, Banswara, Rajasthan:
  Center: 23.1915 N, 74.4535 E (exact 4000m x 4000m metric bounding box)
Outputs:
  1. Assets/Resources/TownData/kushalgarh_4km_dem.json      (15x15 SRTM 90m DEM grid)
  2. Data/kushalgarh_4km_exact_osm.json                     (raw exact OSM roads, water, buildings)
  3. Assets/Resources/TownData/kushalgarh_4km_unity.json    (Unity metric coords relative to center)
"""
import json, math, os, time, urllib.parse, urllib.request

CENTER_LAT = 23.1915
CENTER_LON = 74.4535
HALF_SIZE_M = 2000.0  # 4 km x 4 km
M_PER_DEG_LAT = 111320.0
M_PER_DEG_LON = 111320.0 * math.cos(math.radians(CENTER_LAT))

D_LAT = HALF_SIZE_M / M_PER_DEG_LAT
D_LON = HALF_SIZE_M / M_PER_DEG_LON
SOUTH, NORTH = CENTER_LAT - D_LAT, CENTER_LAT + D_LAT
WEST, EAST = CENTER_LON - D_LON, CENTER_LON + D_LON

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEM_OUT = os.path.join(ROOT, "Assets", "Resources", "TownData", "kushalgarh_4km_dem.json")
RAW_OSM_OUT = os.path.join(ROOT, "Data", "kushalgarh_4km_exact_osm.json")
UNITY_OSM_OUT = os.path.join(ROOT, "Assets", "Resources", "TownData", "kushalgarh_4km_unity.json")


def to_local_xz(lat, lon):
    x = (lon - CENTER_LON) * M_PER_DEG_LON
    z = (lat - CENTER_LAT) * M_PER_DEG_LAT
    return round(x, 2), round(z, 2)


def fetch_json(url, data=None, timeout=45):
    req = urllib.request.Request(url, data=data, headers={"User-Agent": "HomeTownStory-GIS/1.2"})
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def fetch_dem(grid=13):
    print(f"Fetching {grid}x{grid} SRTM DEM around ({CENTER_LAT}, {CENTER_LON})...")
    coords = []
    for iz in range(grid):
        lat = SOUTH + (NORTH - SOUTH) * (iz / (grid - 1))
        for ix in range(grid):
            lon = WEST + (EAST - WEST) * (ix / (grid - 1))
            coords.append((lat, lon))

    elevations = []
    batch = 95
    for i in range(0, len(coords), batch):
        chunk = coords[i:i + batch]
        loc_str = "|".join(f"{lat:.6f},{lon:.6f}" for lat, lon in chunk)
        url = f"https://api.opentopodata.org/v1/srtm90m?locations={loc_str}"
        res = fetch_json(url, timeout=45)
        for r in res.get("results", []):
            val = r.get("elevation")
            elevations.append(round(float(val if val is not None else 300.0), 1))
        if i + batch < len(coords):
            time.sleep(1.1)

    base = min(elevations)
    heights = [round(e - base, 1) for e in elevations]
    out = {
        "centerLat": CENTER_LAT,
        "centerLon": CENTER_LON,
        "sizeMeters": HALF_SIZE_M * 2.0,
        "gridSize": grid,
        "baseElevationMeters": base,
        "maxElevationMeters": max(elevations),
        "heights": heights,
    }
    os.makedirs(os.path.dirname(DEM_OUT), exist_ok=True)
    with open(DEM_OUT, "w", encoding="utf-8") as f:
        json.dump(out, f)
    print(f"Saved DEM ({len(heights)} samples, {base}m–{max(elevations)}m) -> {DEM_OUT}")


def fetch_osm():
    print(f"Fetching exact OSM vectors bbox=({SOUTH:.5f},{WEST:.5f},{NORTH:.5f},{EAST:.5f})...")
    query = f"""
    [out:json][timeout:60];
    (
      way["highway"]({SOUTH},{WEST},{NORTH},{EAST});
      way["building"]({SOUTH},{WEST},{NORTH},{EAST});
      way["natural"="water"]({SOUTH},{WEST},{NORTH},{EAST});
      way["waterway"]({SOUTH},{WEST},{NORTH},{EAST});
      node["place"]({SOUTH},{WEST},{NORTH},{EAST});
    );
    out body;
    >;
    out skel qt;
    """
    url = "https://overpass-api.de/api/interpreter"
    data = urllib.parse.urlencode({"data": query}).encode("utf-8")
    res = fetch_json(url, data=data, timeout=65)
    os.makedirs(os.path.dirname(RAW_OSM_OUT), exist_ok=True)
    with open(RAW_OSM_OUT, "w", encoding="utf-8") as f:
        json.dump(res, f)

    nodes = {}
    for el in res.get("elements", []):
        if el.get("type") == "node":
            nodes[el["id"]] = (el["lat"], el["lon"])

    roads, buildings, water, places = [], [], [], []
    width_map = {
        "trunk": 13.0, "primary": 11.5, "secondary": 9.5,
        "tertiary": 8.0, "unclassified": 7.0, "residential": 6.5,
        "service": 5.0, "track": 4.5, "path": 3.0
    }

    for el in res.get("elements", []):
        t = el.get("type")
        tags = el.get("tags", {})
        if t == "node" and "place" in tags and "name" in tags:
            x, z = to_local_xz(el["lat"], el["lon"])
            places.append({"name": tags["name"], "kind": tags["place"], "x": x, "z": z})
            continue
        if t != "way":
            continue
        nd_ids = el.get("nodes", [])
        pts = [to_local_xz(*nodes[nid]) for nid in nd_ids if nid in nodes]
        if len(pts) < 2:
            continue

        if "highway" in tags:
            hw = tags["highway"]
            if hw in ("footway", "steps"):
                continue
            w = width_map.get(hw, 6.0)
            roads.append({
                "roadName": tags.get("name", hw.title()),
                "highway": hw,
                "width": w,
                "isMainRoad": hw in ("trunk", "primary", "secondary", "tertiary"),
                "points": [{"x": p[0], "y": p[1]} for p in pts],
            })
        elif "building" in tags and len(pts) >= 3:
            xs = [p[0] for p in pts]
            zs = [p[1] for p in pts]
            cx = round(sum(xs) / len(xs), 2)
            cz = round(sum(zs) / len(zs), 2)
            sx = round(max(4.0, min(65.0, max(xs) - min(xs))), 2)
            sz = round(max(4.0, min(65.0, max(zs) - min(zs))), 2)
            levels = 1
            if "building:levels" in tags:
                try:
                    levels = max(1, min(4, int(float(tags["building:levels"]))))
                except ValueError:
                    levels = 2
            else:
                levels = 1 + (el["id"] % 3)  # realistic 1–3 story Kushalgarh height
            buildings.append({
                "id": el["id"],
                "name": tags.get("name", ""),
                "cx": cx, "cz": cz, "sx": sx, "sz": sz,
                "h": round(levels * 3.4, 1),
                "levels": levels,
                "poly": [{"x": p[0], "z": p[1]} for p in pts],
            })
        elif tags.get("natural") == "water" or "waterway" in tags:
            xs = [p[0] for p in pts]
            zs = [p[1] for p in pts]
            water.append({
                "name": tags.get("name", "Water"),
                "isLine": "waterway" in tags and tags.get("natural") != "water",
                "cx": round((min(xs) + max(xs)) * 0.5, 2),
                "cz": round((min(zs) + max(zs)) * 0.5, 2),
                "sx": round(max(8.0, max(xs) - min(xs)), 2),
                "sz": round(max(8.0, max(zs) - min(zs)), 2),
                "points": [{"x": p[0], "z": p[1]} for p in pts],
            })

    unity_out = {
        "centerLat": CENTER_LAT,
        "centerLon": CENTER_LON,
        "sizeMeters": HALF_SIZE_M * 2.0,
        "roads": roads,
        "buildings": buildings,
        "water": water,
        "places": places,
    }
    with open(UNITY_OSM_OUT, "w", encoding="utf-8") as f:
        json.dump(unity_out, f)
    print(f"Saved exact 4km OSM: {len(roads)} roads, {len(buildings)} buildings, {len(water)} water, {len(places)} places -> {UNITY_OSM_OUT}")


if __name__ == "__main__":
    fetch_dem(13)
    fetch_osm()
