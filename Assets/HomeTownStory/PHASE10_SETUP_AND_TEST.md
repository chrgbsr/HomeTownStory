# HomeTown Story V2 — Phase 10 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 10 ONLY — Complete story chain **Missions 5–11** (`Haat Day Chase` → `Verdict`), funny local side jobs & passive shop income (`SideJobManager`), grid-snapped building mode (`PlotBuilderSystem`), and collectible power-up pickups (`PowerUpPickup`).

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Missions/MissionManager.cs` — Added `AppendMissions()` to attach Missions 5–11 cleanly after Missions 1–4.
- `Assets/HomeTownStory/Scripts/Player/PlayerController.cs` — Added `RestoreHealthAndArmour()`.
- `Assets/HomeTownStory/Scripts/Economy/SideJobManager.cs` — Funny contracts (`Runaway Buffalo`, `Wedding Band Rescue`, `OTP Monkey Chase`, `e-Mitra Rush`, `Chai Delivery`, `Auto Ride`, `Ambulance Run`, `Fire Response`), `DoubleMoney (60s)`, and passive **Shreenath Tech Hub** income.
- `Assets/HomeTownStory/Scripts/Building/PlotBuilderSystem.cs` — `2 m` grid placement, `90°` rotate, delete, `40`-piece limit & JSON layout save/load (`hts_plot_layout.json`).
- `Assets/HomeTownStory/Scripts/World/PowerUpPickup.cs` — Rotating pickups for `Health`, `Armour`, `DoubleMoney (60s)`, `ReduceWantedStar`, and `CashBundle` (45 s respawn).
- `Assets/HomeTownStory/Scripts/Editor/Phase10SetupWizard.cs` — Creates Missions 5–11 assets and adds `_SideJobSystem`, `_PlotBuilder`, and 5 world pickups into `Phase3_KushalgarhGreybox.unity`.

## Setup Steps (in Unity 6 LTS)
1. Ensure Phases 3–9 have run on `Phase3_KushalgarhGreybox.unity`.
2. Click **`HomeTown Story → Phase 10 → Add Missions 5-11, Side Jobs, Power-Ups & Building`**.
3. Open **File → Build Profiles → Android**, verify `Phase3_KushalgarhGreybox.unity` is selected, and click **Build And Run**.

## Phase 10 Phone Test Checklist (Send Back Results Before Phase 11!)
- [ ] Missions 1–11 appear sequentially ending with **`Verdict`** at Banswara Collectorate (`+₹25,000`).
- [ ] Collect **`PU_Health`**, **`PU_Armour`**, **`PU_DoubleMoney`**, **`PU_ClearStar`**, and **`PU_Cash`** pickups — verify effect & `45 s` respawn.
- [ ] Verify passive **Shreenath Tech Hub** income ticks cleanly into wallet every `60 s`.
- [ ] Confirm Phase 1–9 features still work cleanly.

**Reply with your Phase 10 test report before we start Phase 11 (Cheats, Art Pass & Audio Pass)!**
