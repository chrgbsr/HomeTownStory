# HomeTown Story V2 — Phase 9 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 9 ONLY — Full Section 5 vehicle roster (`20` new `VehicleConfig` assets), `BoatController` (buoyancy physics), `AircraftController` (`Helicopter`, `SmallPlane` with `<90 km/h` stall, `Jetpack` with `60 s` fuel), `VehicleFleetManager` (runtime spawner for garages & cheats), and world spawns.

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Vehicles/VehicleConfig.cs` — Expanded `VehicleType` enum with all `24` Section 5 types.
- `Assets/HomeTownStory/Scripts/Vehicles/BoatController.cs` — Multi-point water buoyancy controller for Boat & Speedboat.
- `Assets/HomeTownStory/Scripts/Vehicles/AircraftController.cs` — Unified Helicopter (collective/cyclic/rotors), Small Plane (`<90 km/h` stall), and Jetpack (`60 s` fuel hover/auto-refuel).
- `Assets/HomeTownStory/Scripts/Vehicles/VehicleFleetManager.cs` — On-demand vehicle spawner template registry (feeds Phase 11 cheats!).
- `Assets/HomeTownStory/Scripts/Editor/Phase9SetupWizard.cs` — Creates all 20 new configs and places showcase ground vehicles, **Speedboat**, **Helicopter**, **Small Plane**, and **Jetpack**.

## Setup Steps (in Unity 6 LTS)
1. Ensure Phases 3–8 have run on `Phase3_KushalgarhGreybox.unity`.
2. Click **`HomeTown Story → Phase 9 → Add Full Vehicle Fleet, Boat & Aircraft`**.
3. Open **File → Build Profiles → Android**, verify `Phase3_KushalgarhGreybox.unity` is selected, and click **Build And Run**.

## Phase 9 Phone Test Checklist (Send Back Results Before Phase 10!)
- [ ] Drive **Vayu GT (Supercar)**, **Kushal Auto**, **Kisan 45HP (Tractor)**, and **Thana Jeep** — distinct acceleration, mass, top speed & horn pitch!
- [ ] Board **Mahi Jet (Speedboat)** at **Talab Pond**: floats smoothly on buoyancy points and turns cleanly.
- [ ] Fly **UdanKhatola (Helicopter)** near Safehouse: rotors spin, `SPRINT` climbs, `CROUCH` descends, altitude displays in HUD.
- [ ] Fly **Skylark 172 (Small Plane)** at airstrip: requires forward speed (`>90 km/h`) to lift cleanly!
- [ ] Fly **Vayu Pack (Jetpack)** outside **Shreenath Tech Hub**: burns `60 s` fuel in air and gently refuels when landed.
- [ ] Confirm Phase 1–8 systems still work cleanly.

**Reply with your Phase 9 test report before we start Phase 10 (Missions 5–11, Side Jobs, Economy & Building Mode)!**
