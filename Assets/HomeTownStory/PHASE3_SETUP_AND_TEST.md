# HomeTown Story V2 — Phase 3 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 3 ONLY — Data-driven `TownRegionData` (`Region_Kushalgarh.asset`), 200 m chunk streaming with 3 LOD levels, fog of exploration, rotating minimap (zero extra scene Camera), interactive full map with zoom/pan/tap-to-waypoint & road-snapped GPS route, protected places of worship markers, and an optional OpenStreetMap `.osm` / SRTM PNG importer.

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Core/EventBus.cs` — Added `RegionChangedEvent`, `WaypointChangedEvent`, `ChunkStreamStatsEvent`, and `FullMapToggledEvent`.
- `Assets/HomeTownStory/Scripts/World/WorldStreamingConfig.cs` — `ScriptableObject` for chunk size (`200 m`), load radius per quality preset, LOD distances, occlusion flags, minimap/full-map zoom, and fog-of-war settings.
- `Assets/HomeTownStory/Scripts/World/TownRegionData.cs` — Completely data-driven town pack (`roads`, `buildings`, `landmarks`, `waterPatches`, optional SRTM height grid, and OSM attribution). Zero town names or coordinates hard-coded in core scripts.
- `Assets/HomeTownStory/Scripts/World/ProtectedZoneMarker.cs` — Trigger marker on places of worship (`Shanti Mandir`, `Aman Masjid`) that flags non-destructible & no-weapons zones for Phase 5/6.
- `Assets/HomeTownStory/Scripts/World/GpsRouteSolver.cs` — Lightweight A* road-graph route solver with reusable scratch buffers.
- `Assets/HomeTownStory/Scripts/World/WorldChunk.cs` — Builds one `200 × 200 m` tile: height-sampled terrain mesh, surface-tagged roads, **3-level `LODGroup` buildings** (`MaterialPropertyBlock` tinting for low draw calls), water volumes, and protected zones.
- `Assets/HomeTownStory/Scripts/World/WorldFogOfWar.cs` — Explored-cell fog texture (`RGBA32`), updated only on cell change, with `ExportMaskCopy` / `ImportMask` for Phase 7 saves.
- `Assets/HomeTownStory/Scripts/World/WorldChunkStreamer.cs` — Budgeted `1 chunk/frame` streamer with hysteresis unload, quality-preset radius scaling, vehicle-safe map boundary clamp, and live GPS route refresh.
- `Assets/HomeTownStory/Scripts/UI/MapTextureBaker.cs` — One-shot procedural texture baker (roads, water, buildings, elevation shading) so the minimap needs **no second rendering Camera**.
- `Assets/HomeTownStory/Scripts/UI/MapRouteGraphic.cs` — Zero-allocation UI `MaskableGraphic` polyline for the golden GPS route line.
- `Assets/HomeTownStory/Scripts/UI/MinimapController.cs` — Rotating top-right minimap with overscan (no blank corners at 45°), orbiting `N` badge, landmark dots, pulsing waypoint rim clamp, GPS line, and tap-to-open Full Map.
- `Assets/HomeTownStory/Scripts/UI/FullMapController.cs` — Full-screen zoom/pan map with fog of exploration, landmark labels, tap-to-set GPS waypoint, `ROTATE / NORTH UP` toggle, `CLEAR WP`, and OSM credit footer.
- `Assets/HomeTownStory/Scripts/Editor/KushalgarhOsmImporter.cs` — Optional Editor tool to import user-supplied OpenStreetMap `.osm` XML and grayscale SRTM PNG heightmap into any `TownRegionData` asset (never uses Google Maps or Google Earth).
- `Assets/HomeTownStory/Scripts/Editor/Phase3SetupWizard.cs` — One-click builder creating `Region_Kushalgarh.asset` (`2000 × 2000 m`, `100` chunks) and `Assets/HomeTownStory/Scenes/Phase3_KushalgarhGreybox.unity` (leaves `Phase1_TestGround.unity` untouched).

## Setup Steps (in Unity 6 LTS)
1. Ensure Phase 1 & Phase 2 have been run so `Phase1_TestGround.unity` has the player, car, bike, NPC, and HUD.
2. Click **`HomeTown Story → Phase 3 → Build Kushalgarh Greybox Map`**.
3. Open **File → Build Profiles → Android**, add `Assets/HomeTownStory/Scenes/Phase3_KushalgarhGreybox.unity` to **Scene List** (or set it as the active scene), and click **Build And Run**.
4. *(Optional real-data swap later)* Select `Assets/HomeTownStory/Config/Region_Kushalgarh.asset`, then click **`HomeTown Story → Phase 3 → Import Real OSM (.osm) into Selected Region`** (and/or **`Import SRTM Heightmap PNG into Selected Region`**). OSM credit updates automatically.

> **Note on Addressables:** `TownRegionData.addressableKey` is already wired (`region/kushalgarh`). Adding the `com.unity.addressables` package and marking extra town packs as separate Addressable groups happens cleanly in Phase 8/12 without editing any core script.

## Phase 3 Phone Test Checklist (Send Back Results Before Phase 4!)
- [ ] Spawns cleanly on Main Bazaar next to **Shreenath Tech Hub** (safehouse), **Ramesh**, **Vayu Hatch**, and **Shoor 125** — no falling through terrain, no Z-fighting.
- [ ] Rotating minimap (top-right, below `CAM / PAUSE`) stays edge-to-edge full with zero blank corners when turning the camera 360°; orbiting `N` badge matches direction.
- [ ] Tap the minimap → **Full Map** opens cleanly with **Kushalgarh** roads, buildings, landmark labels, fog of exploration, and OSM attribution footer.
- [ ] Test **`ZOOM +`**, **`ZOOM -`**, drag-pan, and **`ROTATE / NORTH UP`** toggle.
- [ ] Tap **`Talab Pond`** or **`Police Thana`** on the Full Map → golden **GPS route** snaps along roads and appears on both Full Map and Minimap with live distance (`m`).
- [ ] Drive **Vayu Hatch** or **Shoor 125** north on **Banswara Highway** and south-east down **Talab Dirt Track**:
  - New `200 m` chunks stream smoothly without big hitches.
  - Road surface grip differs between **Asphalt** highway and **Dirt** track.
  - **Fog of exploration** clears around you as you explore (check `% Explored` on Full Map).
  - Buildings swap cleanly across **3 LOD levels** as you drive away.
- [ ] Drive into **Kushalgarh Talab** pond (`3.2 m` deep) → swimming & breath bar trigger cleanly.
- [ ] Switch **Pause → LOW / MED / HIGH** quality preset → confirm active chunk radius adjusts without errors or black screens.
- [ ] Drive straight to the map edge → vehicle/player clamps back safely inside the boundary with no crash.
- [ ] Confirm Phase 1–2 features still work (fall damage, vehicle horn/lights/smoke/fire/6 s blast, interaction-only `TALK` with Ramesh).

**Reply with your Phase 3 test report (plus any Unity Console errors) before we start Phase 4 (NPCs, traffic, day/night cycle & weather)!**
