# HomeTown Story V2 — Phase 1 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2` (completely separate from `lumalyrics` and `HomeTownWorld`).
> **Scope:** Phase 1 ONLY — Project setup, EventBus, ScriptableObject configs, Input System, Player FSM, Third/First-Person Camera, strict interaction-only Audio/Voice channel, Safe-Area modern HUD, and textured PBR Test Ground.

## Files Created
- `Packages/manifest.json` — URP, New Input System, uGUI
- `Assets/HomeTownStory/Scripts/Core/EventBus.cs` — Decoupled typed event bus
- `Assets/HomeTownStory/Scripts/Core/GameConfig.cs` — All tunable `ScriptableObject` configs (`GameSettingsConfig`, `PlayerConfig`, `CameraConfig`, `AudioConfig`)
- `Assets/HomeTownStory/Scripts/Core/ObjectPool.cs` — Null-safe generic component pool with `IPoolable` reset
- `Assets/HomeTownStory/Scripts/Core/QualityAndPerformanceManager.cs` — `Low / Medium / High / Auto`, fixed timestep `0.02 s`, pause/focus safety
- `Assets/HomeTownStory/Scripts/Core/AudioManager.cs` — Pooled 3D SFX + **strict single-channel interaction-only voice** (prevents overlapping TTS forever)
- `Assets/HomeTownStory/Scripts/Input/InputManager.cs` — Unified New Input System (touch + keyboard + gamepad) with auto-reset
- `Assets/HomeTownStory/Scripts/Player/PlayerStateMachine.cs` — Explicit FSM (`Idle`, `Walk`, `Run`, `Sprint`, `Crouch`, `Jump`, `Fall`, `Vault`, `Swim`, `Dive`, `GetUp`)
- `Assets/HomeTownStory/Scripts/Player/PlayerController.cs` — Movement, stamina, `3 m` / `8 dmg/m` fall damage (cancelled in `>2 m` water), `30 s` breath, safe-ground reset at `-15 m`, blocky procedural animations, interaction detector
- `Assets/HomeTownStory/Scripts/Player/ThirdPersonCamera.cs` — Wall-collision SphereCast, over-shoulder aim (`42°` FOV), first-person toggle, adjustable sensitivity/FOV
- `Assets/HomeTownStory/Scripts/World/IInteractable.cs` & `TestInteractableNPC.cs` — Interaction-only talking guide NPC
- `Assets/HomeTownStory/Scripts/World/WaterVolume.cs` — Trigger depth detection
- `Assets/HomeTownStory/Scripts/UI/VirtualJoystick.cs`, `TouchLookPad.cs`, `SafeAreaFitter.cs`, `MobileHUDController.cs` — Clean, modern EventBus-driven mobile HUD
- `Assets/HomeTownStory/Scripts/Editor/Phase1SetupWizard.cs` — One-click scene & Android config generator

## Scene Setup Steps (in Unity 6 LTS)
1. Install **Unity Hub** + **Unity 6 LTS (with Android Build Support: OpenJDK, SDK & NDK)**.
2. Click **Add → Add project from disk**, select `C:\My Web Sites\HomeTownStoryV2`, and open it.
3. In the top menu bar, click **`HomeTown Story → Phase 1 → Build Complete Test Ground Scene`**.
4. Wait ~5 seconds — the wizard creates all 4 `ScriptableObject` configs, builds `Phase1_TestGround.unity` with textured PBR blocks, fall-damage platforms, 2.6 m water pool, wall-collision corridor, blocky player Veer, test NPC Ramesh, and safe-area HUD, and configures **Android IL2CPP + ARM64 + Landscape**.
5. Open **File → Build Profiles → Android**, add `Phase1_TestGround.unity`, click **Build And Run** onto your Android phone.

## Phase 1 Phone Test Checklist (Send Back Results Before Phase 2!)
- [ ] Left joystick moves smoothly; right-side drag rotates camera smoothly (no overlap/stuck buttons).
- [ ] `JUMP` works cleanly with coyote time onto the `1 m`, `1.5 m`, and `2 m` blocks (zero ghosting!).
- [ ] Dropping from **`5 m` platform** deals fall damage (~16 dmg); **`8 m` platform** deals higher damage (~40 dmg).
- [ ] Diving into the **`2.6 m` deep water pool** cancels fall damage, starts the `Breath` bar (`30 s`), and swims smoothly.
- [ ] Walking between the **two corridor walls** makes the camera pull forward via SphereCast (never clips through walls!).
- [ ] Tapping **`CAM`** switches cleanly between Third-Person and First-Person; holding **Aim** zooms to `42°` FOV over the shoulder.
- [ ] Walking up to **Ramesh** shows **`TALK`**; tapping **`TALK`** plays/displays **ONE line at a time** — zero passive TTS spam, zero overlapping audio!
- [ ] Switching apps / locking phone and returning keeps controls & audio clean (no stuck joystick!).
- [ ] `PAUSE` menu switches `LOW / MED / HIGH / AUTO` cleanly and stays readable inside Android safe areas.

**Reply with your Phase 1 test results before we start Phase 2 (One car, one bike, enter/exit, damage & sound)!**
