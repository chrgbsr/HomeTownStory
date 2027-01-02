# HomeTown Story V2 — Phase 5 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 5 ONLY — Complete 12-weapon Section 6 combat system (`Fists`, `Lathi`, `Knife`, `Slingshot`, `Pistol`, `SMG`, `Shotgun`, `Rifle`, `Sniper`, `Rocket Launcher`, `Grenade`, `Petrol Bomb`), exact crosshair raycast + aim assist, forward `WeaponMount`, throwable arc preview, headshot `×2.5`, non-gore cartoon impact/blast FX, procedural weapon SFX, damageable NPCs & vehicles, and sacred-zone weapon disable.

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Core/EventBus.cs` — Added `WeaponStateChangedEvent` and `CombatHitEvent`.
- `Assets/HomeTownStory/Scripts/Input/InputManager.cs` — Added `FireHeld`, `FirePressedThisFrame`, `ReloadPressedThisFrame`, and `NextWeaponPressedThisFrame` (with touch & keyboard/gamepad support).
- `Assets/HomeTownStory/Scripts/Combat/IDamageable.cs` — Shared `DamageInfo` & `IDamageable` contract.
- `Assets/HomeTownStory/Scripts/Combat/WeaponDefinition.cs` — `ScriptableObject` holding every Section 6 weapon stat.
- `Assets/HomeTownStory/Scripts/Combat/CombatConfig.cs` — `ScriptableObject` holding the weapon roster, aim-assist cone, hit mask, and FX colors.
- `Assets/HomeTownStory/Scripts/Combat/CombatEffects.cs` — Tracers, stylised non-gore impact pops, expanding blast spheres, and cached procedural weapon SFX.
- `Assets/HomeTownStory/Scripts/Combat/CombatProjectile.cs` — Rockets (instant blast), Grenades (bouncing fuse), and Petrol Bombs (fire pool ticks), respecting `ProtectedZoneMarker`.
- `Assets/HomeTownStory/Scripts/Combat/PlayerCombat.cs` — Exact viewport-center `(0.5, 0.5)` aiming, aim assist, 3-hit melee combo, magazines/reserve/reload, recoil kick, arc preview, and automatic safe-zone lockout.
- `Assets/HomeTownStory/Scripts/Player/ThirdPersonCamera.cs` — Added `AddRecoil(pitch, yaw)`.
- `Assets/HomeTownStory/Scripts/NPC/NpcActor.cs` — Implements `IDamageable` (headshot `×2.5`, knockdown, flee, injured/recover).
- `Assets/HomeTownStory/Scripts/Vehicles/VehicleController.cs` — Implements `IDamageable` (gunfire & rockets now smoke, burn & explode vehicles!).
- `Assets/HomeTownStory/Scripts/UI/MobileHUDController.cs` — Added `WeaponBadge`, `Crosshair`, `SafeZoneBanner`, and `FIRE / AIM / RELOAD / NEXT` actions.
- `Assets/HomeTownStory/Scripts/Editor/Phase5SetupWizard.cs` — One-click builder creating all 12 `Weapon_*.asset` files and wiring combat & HUD inside `Phase3_KushalgarhGreybox.unity`.

## Setup Steps (in Unity 6 LTS)
1. Ensure Phases 3 & 4 have been run on `Phase3_KushalgarhGreybox.unity`.
2. Click **`HomeTown Story → Phase 5 → Add Combat & 12-Weapon Roster`**.
3. Open **File → Build Profiles → Android**, verify `Phase3_KushalgarhGreybox.unity` is selected, and click **Build And Run**.

## Phase 5 Phone Test Checklist (Send Back Results Before Phase 6!)
- [ ] Hold **`AIM`** and tap **`FIRE`** with **Pistol / SMG / Rifle**: bullets fly straight toward the **center crosshair** (never skyward!) with muzzle flash, tracers, and camera recoil.
- [ ] Tap the **Weapon Badge** (above `FIRE`) to cycle all 12 weapons (`Fists` → `Petrol Bomb`).
- [ ] Test **Fists / Lathi / Knife**: 3-hit combo swings cleanly and knocks back nearby adult NPCs.
- [ ] Test **Shotgun**: 6-pellet spread blasts close range; shooting **Vayu Hatch** triggers **smoke → fire → 6 s explosion**.
- [ ] Test **Rocket Launcher**: rocket flies straight to crosshair and detonates with non-gore blast ring + boom SFX.
- [ ] Hold **`AIM`** with **Grenade** or **Petrol Bomb**: golden **arc preview curve** appears and projectile follows it cleanly.
- [ ] Walk into **`Shanti Mandir`** or **`Aman Masjid`**: banner displays **`SACRED ZONE • WEAPONS OFF`**, weapon hides, crosshair disappears, and `FIRE` is blocked.
- [ ] Confirm Phase 1–4 systems still work (vehicles, minimap, GPS route, rain grip, NPCs, traffic, single-channel `TALK`).

**Reply with your Phase 5 test report (plus any Unity Console errors) before we start Phase 6 (Police, Wanted Level & Court Cases)!**
