# HomeTown Story V2 — Phase 6 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 6 ONLY — 5-star Wanted Level (`1★` constable → `5★` patrol helicopter), witness-only crime reporting, `20–90 s` escape countdown, pooled khaki-uniform police responders, player wallet (`₹`), Arrest → fictional FIR → Bail / Lawyer (`₹250 / ₹800 / ₹2,000`) / Community Service / Jail Skip Court Case flow.

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Core/EventBus.cs` — Added `CrimeReportedEvent`, `WantedLevelChangedEvent`, `MoneyChangedEvent`, and `PlayerArrestedEvent`.
- `Assets/HomeTownStory/Scripts/Core/PlayerWallet.cs` — Persistent player wallet (`₹5,000` default start).
- `Assets/HomeTownStory/Scripts/Police/WantedConfig.cs` — `ScriptableObject` for escape timers (`20–90 s`), search radii, responder caps, fines, bail, and lawyer fees.
- `Assets/HomeTownStory/Scripts/Police/WantedManager.cs` — Escalates `1★–5★` strictly from reported crimes, manages line-of-sight escape countdown, spawns pooled police units & `5★` helicopter spotlight patrol, and triggers arrest at `Kushalgarh Thana`.
- `Assets/HomeTownStory/Scripts/Police/PoliceUnit.cs` — Khaki/navy police AI with flashing red/blue beacon, lathi (`1★`), gunfire (`2–5★`), arrest check, and `IDamageable` (attacking police jumps to `4★`).
- `Assets/HomeTownStory/Scripts/Police/CourtCaseSystem.cs` — Fictional FIR generator & interactive Court Hearing UI (Pay Bail, Cheap/Normal/Expert Lawyer, Community Service, 6-hour Jail Skip).
- `Assets/HomeTownStory/Scripts/NPC/NpcActor.cs` — Reports crimes on assault/gunfire near police.
- `Assets/HomeTownStory/Scripts/UI/MobileHUDController.cs` — Added `₹` Wallet + `★` Wanted Stars + status text + Pause test buttons (`+1 STAR`, `CLEAR ★`, `ARREST`).
- `Assets/HomeTownStory/Scripts/Editor/Phase6SetupWizard.cs` — One-click builder wiring Police, Wanted Level, Wallet, and Court Panel into `Phase3_KushalgarhGreybox.unity`.

## Setup Steps (in Unity 6 LTS)
1. Ensure Phases 3–5 have been run on `Phase3_KushalgarhGreybox.unity`.
2. Click **`HomeTown Story → Phase 6 → Add Police, Wanted Level & Court Cases`**.
3. Open **File → Build Profiles → Android**, verify `Phase3_KushalgarhGreybox.unity` is selected, and click **Build And Run**.

## Phase 6 Phone Test Checklist (Send Back Results Before Phase 7!)
- [ ] Wallet displays **`₹ 5,000`** and stars start empty (`☆ ☆ ☆ ☆ ☆`).
- [ ] Attack an NPC or shoot near a Police NPC → Wanted stars climb cleanly; attacking a police unit jumps straight to `4★`.
- [ ] Use **Pause → `+1 STAR`** repeatedly up to **`5★`**:
  - `1★`: Constable chases on foot with lathi.
  - `2–4★`: Armed officers flash red/blue beacons and fire tracer rounds.
  - `5★`: Overhead patrol helicopter with spotlight orbits above you!
- [ ] Drive far outside the search radius → HUD switches to amber **`HIDING • XXs`** and stars clear automatically after the countdown.
- [ ] Let police catch you (or tap **Pause → `ARREST`**):
  - Player wakes outside **Kushalgarh Thana** with mission progress untouched.
  - **Court Case Panel** shows fictional FIR number, section code, bail, fine, and wallet balance.
  - Test **Pay Bail**, **Lawyer (`₹250 / ₹800 / ₹2,000`)**, **Community Service**, and **Jail Skip (6H)**.
- [ ] Confirm Phase 1–5 systems still work (vehicles, minimap, rain grip, NPCs, traffic, 12 weapons, sacred-zone lockout).

**Reply with your Phase 6 test report (plus any Unity Console errors) before we start Phase 7 (Missions 1–4, Cutscenes & Save System)!**
