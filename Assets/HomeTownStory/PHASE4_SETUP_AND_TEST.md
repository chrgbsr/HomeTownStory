# HomeTown Story V2 — Phase 4 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 4 ONLY — 48-min Day/Night cycle, dynamic weather (`Clear`, `Cloudy`, `MonsoonRain`, `Fog`, `HeatHaze`), `-25%` rain tyre grip, pooled camera-following rain FX, pooled adult NPC citizens (explicit FSM, daily routines, `60°` sight cone, horn/rain reactions, interaction-only Hindi/Vagdi/English lines), and pooled keep-left road traffic (braking, horns, anti-glitch stuck timers).

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Core/EventBus.cs` — Added `TimeOfDayChangedEvent`, `WeatherChangedEvent`, and `NoiseEvent`.
- `Assets/HomeTownStory/Scripts/World/WorldChunkStreamer.cs` — Fixed `CurrentPreset` property reference (caught during Phase 4 integration check).
- `Assets/HomeTownStory/Scripts/World/TimeAndWeatherConfig.cs` — `ScriptableObject` for 48-min day cycle, sun/ambient palettes, fog distances, and monsoon `-25%` tyre grip multiplier.
- `Assets/HomeTownStory/Scripts/World/TimeManager.cs` — Drives sun rotation/color/intensity, ambient lighting, `IsNight` state, and `SetHour` / `AdvanceHours`.
- `Assets/HomeTownStory/Scripts/World/WeatherManager.cs` — Drives `Clear / Cloudy / MonsoonRain / Fog / HeatHaze`, camera-following rain `ParticleSystem`, procedural rain ambience loop, and `GlobalTyreGripMultiplier`.
- `Assets/HomeTownStory/Scripts/NPC/NpcConfig.cs` — `ScriptableObject` for population caps (`Low 16 / Med 26 / High 40`), spawn/despawn rings, sight cone (`60°`), hearing range, `60 s` memory, and anti-glitch timers (`5 s / 15 s`).
- `Assets/HomeTownStory/Scripts/NPC/NpcActor.cs` — Adult-only pooled NPC with Section 7 FSM (`Idle, Walk, Talk, Work, Flee, Cower, Fight, CallPolice, Injured, Recover`), daily routine, horn/crash/rain reactions, procedural limb animation, and interaction-only dialogue through `AudioManager`.
- `Assets/HomeTownStory/Scripts/NPC/PopulationManager.cs` — Data-only simulation for distant citizens + frustum-checked off-camera pooled spawn/recycle.
- `Assets/HomeTownStory/Scripts/Traffic/TrafficConfig.cs` — `ScriptableObject` for traffic caps (`Low 6 / Med 10 / High 16`), keep-left lane offset (`2.4 m`), braking/stop distances, rain speed scaling, and stuck timers.
- `Assets/HomeTownStory/Scripts/Traffic/TrafficVehicle.cs` — Pooled lane-following vehicle keeping LEFT, raycast obstacle braking, auto headlights at night/rain, horn `NoiseEvent`, and `5 s` flip / `15 s` recycle anti-glitch timers.
- `Assets/HomeTownStory/Scripts/Traffic/TrafficManager.cs` — Streams traffic from `TownRegionData.roads` strictly off-camera.
- `Assets/HomeTownStory/Scripts/Vehicles/VehicleController.cs` — Multiplies surface grip by `WeatherManager.GlobalTyreGripMultiplier` and broadcasts `NoiseEvent` when honking.
- `Assets/HomeTownStory/Scripts/UI/MobileHUDController.cs` — Added `09:00 • CLEAR` clock/weather badge + Pause test toggles (`DAY / NIGHT / CLEAR / RAIN`).
- `Assets/HomeTownStory/Scripts/Editor/Phase4SetupWizard.cs` — One-click builder adding Time, Weather, Rain FX, Population, Traffic, and HUD toggles to `Phase3_KushalgarhGreybox.unity`.

## Setup Steps (in Unity 6 LTS)
1. Ensure Phase 3 scene exists: **`HomeTown Story → Phase 3 → Build Kushalgarh Greybox Map`**.
2. Click **`HomeTown Story → Phase 4 → Add NPCs, Traffic, Time & Weather`**.
3. Open **File → Build Profiles → Android**, verify `Phase3_KushalgarhGreybox.unity` is selected, and click **Build And Run**.

## Phase 4 Phone Test Checklist (Send Back Results Before Phase 5!)
- [ ] Top-left Clock/Weather badge shows `09:00 • CLEAR` and ticks forward smoothly.
- [ ] Open **Pause → `NIGHT`**: sun sets, ambient cools to night blue, traffic headlights turn ON automatically.
- [ ] Open **Pause → `RAIN`**: camera-following monsoon rain FX + gentle rain sound start, fog pulls closer, NPCs hurry faster toward shelter, and **Vayu Hatch / Shoor 125** feel noticeably slicker (`-25%` grip).
- [ ] Walk near **NPC citizens** in Main Bazaar and tap **`TALK`**: only one subtitle/dialogue plays at a time (zero overlapping voices!).
- [ ] Drive near NPCs and tap **`HORN`**: nearby NPCs hear the horn and jump/step aside with a reaction line.
- [ ] Watch road traffic along **Banswara Highway** and **Main Bazaar Road**:
  - Vehicles stay on the **LEFT** side of the road.
  - Vehicles brake cleanly when you stand or park in front of them and honk.
  - No vehicles or NPCs pop in/out directly inside the camera view.
- [ ] Switch **Pause → LOW / MED / HIGH** preset: active NPC/traffic caps adapt smoothly without stutters.
- [ ] Confirm Phase 1–3 features still work (fall damage, vehicle damage/blast, minimap, Full Map GPS route, fog of exploration).

**Reply with your Phase 4 test report (plus any Unity Console errors) before we start Phase 5 (Combat & Weapons)!**
