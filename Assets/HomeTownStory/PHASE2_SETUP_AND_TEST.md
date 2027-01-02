# HomeTown Story V2 — Phase 2 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 2 ONLY — One car (`Vayu Hatch`), one bike (`Shoor 125`), enter/exit safety, surface grip strips, damage zones, smoke/fire/6 s explosion, procedural engine/horn/crash/door/explosion audio, and Vehicle Chase Camera.

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Vehicles/VehicleConfig.cs` — ScriptableObject holding every Section 5 physics, suspension, grip, damage, fuel, flip & audio number
- `Assets/HomeTownStory/Scripts/Vehicles/SurfaceTag.cs` — Road/terrain surface marker (`Asphalt 1.0`, `Dirt 0.7`, `Mud 0.5`, `WetAsphalt 0.75`)
- `Assets/HomeTownStory/Scripts/Vehicles/VehicleAudioController.cs` — Procedural fallback engine/horn/impact/door/explosion synth (assign real `.wav` clips anytime)
- `Assets/HomeTownStory/Scripts/Vehicles/VehicleController.cs` — `WheelCollider` physics, lowered CoM, anti-roll bar, bike balance assist + lean, damage zones (`Front/Rear/Left/Right/Roof`), smoke (`<40%`), fire (`<15%`), `6 s` explosion, burst-tyre pull, fuel burn, safe `OverlapCapsule` exit check, `3 s` upside-down flip trigger
- `Assets/HomeTownStory/Scripts/Player/ThirdPersonCamera.cs` — Added `SetVehicleTarget` chase camera with auto-align after `1 s` & speed-based FOV
- `Assets/HomeTownStory/Scripts/UI/MobileHUDController.cs` — Added `VehicleHUD` strip (`KM/H`, `G1-5`, `HP`, `FUEL`, `FIRE countdown`, `FLIP`, `HORN`, `LIGHTS`, `EXIT`)
- `Assets/HomeTownStory/Scripts/Editor/Phase2SetupWizard.cs` — One-click builder adding Car, Bike, 4 surface grip strips, and crash wall

## Setup Steps (in Unity 6 LTS)
1. Ensure Phase 1 scene exists (`HomeTown Story → Phase 1 → Build Complete Test Ground Scene`).
2. Click **`HomeTown Story → Phase 2 → Add Car, Bike & Surface Strips`**.
3. Click **File → Build Profiles → Android → Build And Run** onto your Android phone.

## Phase 2 Phone Test Checklist (Send Back Results Before Phase 3!)
- [ ] Walk up to **Vayu Hatch** (`DRIVE CAR`) or **Shoor 125** (`RIDE BIKE`) and tap `TALK` — enters cleanly with door SFX & engine loop.
- [ ] Chase camera smoothly follows behind moving vehicle and widens FOV at speed.
- [ ] **Shoor 125** balances upright automatically and leans cleanly into turns without falling over on gentle curves.
- [ ] Drive across **Asphalt (`1.0`)**, **Dirt (`0.7`)**, **Mud (`0.5`)**, and **Wet (`0.75`)** strips — feel grip difference clearly.
- [ ] `HORN`, `LIGHTS`, and `EXIT` buttons all respond cleanly (`EXIT` never clips player inside a wall!).
- [ ] Ram the red **Crash Test Wall** repeatedly:
  - Damage triggers only above `20 km/h` impact.
  - Under **`40%` HP**: hood **smoke** + power loss.
  - Under **`15%` HP**: hood **fire** + **`6 s` countdown** → **explosion** ejects & damages player cleanly.
- [ ] Flip a vehicle upside down for `3 s` — `FLIP` button appears and rights it safely.
- [ ] Confirm Phase 1 features still work (fall damage, pool swimming, Ramesh interaction-only `TALK`, Pause quality presets).

**Reply with your Phase 2 test results before we start Phase 3 (Kushalgarh greybox map, streaming & minimap)!**
