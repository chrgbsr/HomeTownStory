# HomeTown Story V2 — Phase 11 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 11 ONLY — All 14 Section 13 cheat codes (`FULLHEALTH`, `PAISA`, `ALLGUNS`, `NOPOLICE`, `MOREPOLICE`, `SUPERCAR`, `UDANKHATOLA`, `JETPACK`, `BARISH`, `RAAT`, `DIN`, `MOONJUMP`, `BHOOTNIGHT`, `INFINITEFUEL`, `SLOWMO`), 5 original radio stations (`Folk`, `Shanti`, `Desi Pop`, `Retro Synth`, `News Comedy`), modern in-game Phone UI (`PHONE` button), Funny Job & Grid Plot Builder controls, and warm Rajasthan soft-shadow Art Pass.

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Core/CheatManager.cs` — Executes all Section 13 cheat codes & flags `CheatsUsed`.
- `Assets/HomeTownStory/Scripts/Audio/RadioSystem.cs` — 5 original stations with synthesized loops & custom `AudioClip` slots.
- `Assets/HomeTownStory/Scripts/UI/PhoneUiController.cs` — In-game Phone overlay connecting Cheat Dialpad, Radio, Funny Jobs & Grid Plot Builder.
- `Assets/HomeTownStory/Scripts/Editor/Phase11SetupWizard.cs` — Wires CheatManager, RadioSystem, Phone UI, and soft-shadow lighting polish into `Phase3_KushalgarhGreybox.unity`.

## Setup Steps (in Unity 6 LTS)
1. Ensure Phases 3–10 have run on `Phase3_KushalgarhGreybox.unity`.
2. Click **`HomeTown Story → Phase 11 → Add Cheats, Phone UI, Radio & Art Pass`**.
3. Open **File → Build Profiles → Android**, verify `Phase3_KushalgarhGreybox.unity` is selected, and click **Build And Run**.

## Phase 11 Phone Test Checklist (Send Back Results Before Phase 12!)
- [ ] Tap **`PHONE`** (top-right, left of `CAM`) → dial **`PAISA`**, **`FULLHEALTH`**, **`SUPERCAR`**, **`UDANKHATOLA`**, **`JETPACK`**, **`BARISH`**, **`MOONJUMP`**, **`BHOOTNIGHT`**, and **`SLOWMO`**.
- [ ] Cycle **`RADIO: OFF`** through all 5 original stations.
- [ ] Tap **`FUNNY JOB`** to trigger a random local contract (`Runaway Buffalo`, `OTP Monkey`, `Wedding Band`, etc.).
- [ ] Test **`PIECE / ROT 90° / PLACE / DELETE`** grid building mode right in front of Veer.
- [ ] Confirm Phase 1–10 systems still work cleanly.

**Reply with your Phase 11 test report before we start Phase 12 (Optimisation, Bug Fixing, Play Store AAB Release Build & Final QA)!**
