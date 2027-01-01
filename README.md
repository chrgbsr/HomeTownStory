# HomeTown Story — Phase 1 (Unity 6 URP, Android Only)

Original 3D blocky voxel/low-poly open-world action-adventure for **Android (Landscape mode)**.

## Phase 1 Included
- **Town Pack System** (`TownPackData`, `TownPackRegistry`, `TownPackLoader`, `TownWorldBuilder`, `TownPackCreatorWindow`) — zero hard-coded town names/positions in core scripts.
- **First Town:** Kushalgarh, Banswara, Rajasthan (`23.1990144° N, 74.4520656° E`) starter block with labeled landmarks (Shreenath Computers safehouse, Bus Stand, Main Bazaar, Old Fort, Town School, Hospital, Police Station, Town Garage, Clothing Store, Gear & Arms, Kushalgarh Pond).
- **Character Customization** before game start (rotating 3D voxel preview, presets, name, hair styles, accessories including turban/cap/shades/backpack, skin/hair/shirt/pants/shoes swatches).
- **Player Controller & Dual Camera** (walk/run/jump with coyote time & jump buffer, health/armour/stamina, procedural gait motion, 3rd-person & 1st-person toggle).
- **Android Touch Controls** (virtual joystick, right-side look drag pad, jump/run/cam/enter-exit buttons, optional tilt steering toggle, draggable adjustable layout saved offline).
- **Vehicles** (blocky Car with spinning wheels + chunky Bike with banking lean).
- **Graphics & Offline Save** (Low / Medium / High presets targeting 30 FPS on 4 GB RAM phones, atomic JSON autosave).
- **Zero-Local-Editor Cloud Build Hook** (`Assets/Editor/CloudBuildSetup.cs` — `HomeTownStory.EditorTools.CloudBuildSetup.PreExport` automatically configures URP, generates the Kushalgarh Town Pack, creates `Assets/Scenes/MainScene.unity`, and applies Android Landscape/IL2CPP/ARM64 settings).

## Unity Cloud Build Settings
- **Unity Version:** `6000.3.31f1` (Unity 6.3 LTS)
- **Platform:** Android (APK for Phase 1 testing; AAB + signing keystore for Google Play later)
- **Pre-Export Method:** `HomeTownStory.EditorTools.CloudBuildSetup.PreExport`
- **Bundle ID:** `com.hometownstory.game`

## Map Data Credit
Map data © OpenStreetMap contributors (`Data/kushalgarh_osm_raw.json`, `Data/kushalgarh_osm_landmarks.json`).
