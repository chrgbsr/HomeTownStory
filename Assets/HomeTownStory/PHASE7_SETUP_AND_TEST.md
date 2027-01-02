# HomeTown Story V2 — Phase 7 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 7 ONLY — Missions 1–4 (`Shop Opening`, `Server Down`, `The Fake File`, `First FIR`), letterbox dolly cutscenes with `SKIP`, glowing world objective beacons, auto-GPS waypoint linking, skip-after-3-fails rule, and versioned 3-slot atomic JSON save system (`.tmp` → rename + `.bak` backup).

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Core/EventBus.cs` — Added `MissionUpdatedEvent`, `MissionCompletedEvent`, and `SaveCompletedEvent`.
- `Assets/HomeTownStory/Scripts/Core/SaveSystem.cs` — 3-slot versioned JSON save with atomic `.tmp` write, `.bak` backup, autosave on mission finish, fog-of-war persistence, wallet, clock, weather, quality preset & mission progress.
- `Assets/HomeTownStory/Scripts/Missions/CutscenePlayer.cs` — Letterbox camera dolly rails, single-channel subtitles, `SKIP`, and guaranteed safe restore.
- `Assets/HomeTownStory/Scripts/Missions/MissionDefinition.cs` — `ScriptableObject` mission schema (giver, objectives, weather/wanted triggers, fail limit before skip, rewards, intro/outro shots).
- `Assets/HomeTownStory/Scripts/Missions/MissionManager.cs` — Runs missions sequentially, places golden beacon pillar, syncs GPS waypoint, tracks time limits & fails, awards cash/respect, and triggers autosave.
- `Assets/HomeTownStory/Scripts/UI/MobileHUDController.cs` — Added top-center `MissionBanner`, `SaveToast`, `LetterboxOverlay`, and Pause `SAVE SLOT 1 / LOAD SLOT 1` actions.
- `Assets/HomeTownStory/Scripts/Editor/Phase7SetupWizard.cs` — Creates Missions 1–4 assets and wires cutscenes, SaveSystem, and HUD inside `Phase3_KushalgarhGreybox.unity`.

## Setup Steps (in Unity 6 LTS)
1. Ensure Phases 3–6 have run on `Phase3_KushalgarhGreybox.unity`.
2. Click **`HomeTown Story → Phase 7 → Add Missions 1-4, Cutscenes & Save System`**.
3. Open **File → Build Profiles → Android**, verify `Phase3_KushalgarhGreybox.unity` is selected, and click **Build And Run**.

## Phase 7 Phone Test Checklist (Send Back Results Before Phase 8!)
- [ ] On launch, **Mission 1 (`Shop Opening`)** plays a smooth letterbox dolly cutscene with Veer's subtitle; tap **`SKIP CUTSCENE`** to verify camera & controls restore cleanly.
- [ ] Golden **Mission Beacon** pillar and **GPS Route** on minimap lead directly to **Shreenath Tech Hub** → **Main Bazaar** (`+₹1,200` + autosave toast).
- [ ] **Mission 2 (`Server Down`)**: triggers **Monsoon Rain** automatically and starts a `180 s` timer to fetch the router from **Jeevan Hospital** (`+₹2,500`).
- [ ] **Mission 3 (`The Fake File`)**: drives to **Nyay Parishar (Court)** and back to **Bus Stand** (`+₹3,800`).
- [ ] **Mission 4 (`First FIR`)**: triggers `1★` near **Kushalgarh Thana** so you experience the arrest/bail/court flow without losing mission progress (`+₹5,000`).
- [ ] Open **Pause → `SAVE SLOT 1`**, move somewhere else, then tap **`LOAD SLOT 1`**: player position, wallet, mission index, time, weather & explored fog all restore cleanly.
- [ ] Confirm Phase 1–6 features still work normally.

**Reply with your Phase 7 test report (plus any Unity Console errors) before we start Phase 8 (Banswara, Highway, Hills, Jungle & Animals)!**
