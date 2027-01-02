# HomeTown Story V2 — Phase 12 Release & Optimization Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **All 12 Master Prompt Phases are now implemented.**

## Final Release Files Added
- `Assets/HomeTownStory/Textures/AppIcon.jpg` — Your uploaded **HomeTown Story** launcher icon copied cleanly into the project.
- `Assets/HomeTownStory/Scripts/UI/DebugOverlayMenu.cs` — Lightweight `DBG` overlay (`FPS`, `ms`, loaded chunks, GC MB, wanted stars, mission index, quick Spawn/Star/Mission buttons).
- `Assets/HomeTownStory/Scripts/Editor/CoreSelfTests.cs` — Zero-dependency Editor test suite validating save JSON round-trip, wanted timers, protected wildlife flags, map UV/height bounds, and GPS fallback routing.
- `Assets/HomeTownStory/Scripts/Editor/Phase12ReleaseWizard.cs` — Configures **Play Store `.aab`**, **IL2CPP**, **ARM64**, **API 26+**, **ASTC textures**, **Medium stripping**, **Landscape lock**, **`AppIcon.jpg`**, AND provides **`HomeTown Story → Build All Phases (1 → 12)`**.
- `CREDITS.md` — Attribution & OpenStreetMap credit note.

## One-Click Build & Release Steps (in Unity 6 LTS)
1. Open **`C:\My Web Sites\HomeTownStoryV2`** in **Unity 6 LTS** (with Android Build Support + IL2CPP module installed).
2. Click **`HomeTown Story → Build All Phases (1 → 12)`** (or run **`Phase 12 → Prepare Play Store AAB Release`** if Phases 1–11 were already run).
3. Click **`HomeTown Story → Phase 12 → Run Core Logic Self-Tests`** → confirm **5/5 Passed**.
4. In **Project Settings → Player → Android → Publishing Settings**, attach your **Upload Keystore** before uploading to Google Play Console.
5. Click **File → Build Profiles → Android → Build** to generate `HomeTownStory.aab` (or uncheck *Build App Bundle* to output a direct test `.apk`).

## Pre-Release On-Device QA Targets (Section 1 & 15)
- [ ] **30 FPS+** on a 4 GB RAM Android phone (`LOW` preset), **60 FPS** target on mid-range (`HIGH` preset).
- [ ] Under `120` draw calls on `LOW`, under `250` on `HIGH` (verify in Unity Profiler / Frame Debugger).
- [ ] `DBG` button toggles clean live FPS, chunk count & memory stats.
- [ ] Pause / Minimize / Incoming Phone Call cleanly pauses audio & resets touch joystick/fire inputs.
- [ ] `Shanti Mandir`, `Aman Masjid`, and `Keshav Mandir` remain indestructible & disable weapons inside bounds.
- [ ] Verify offline play & `SAVE SLOT 1 / LOAD SLOT 1` across an app restart.
- [ ] Check **`CREDITS.md`** / OSM attribution footer appears on the Full Map.
