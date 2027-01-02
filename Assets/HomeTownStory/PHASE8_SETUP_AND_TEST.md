# HomeTown Story V2 — Phase 8 Setup & Phone Test Checklist

> **Project folder:** `C:\My Web Sites\HomeTownStoryV2`
> **Scope:** Phase 8 ONLY — Full `4 × 4 km` (`400` streamed `200 m` chunks) connected world (**Kushalgarh ↔ Highway ↔ Aravalli Hills & Teak/Bamboo Jungle ↔ Mahi River & Dam ↔ Anand Sagar Lake ↔ Banswara City**), standalone `Region_Banswara.asset`, `23` animal species (City, Jungle, Water, Birds, Adoptable Dogs/Cats, Forest-Dept protection), and Teak/Bamboo + Aravalli rock scatterer.

## Files Added / Updated
- `Assets/HomeTownStory/Scripts/Core/EventBus.cs` — Added `PetStatusChangedEvent`.
- `Assets/HomeTownStory/Scripts/Animals/AnimalConfig.cs` — `ScriptableObject` for quality-scaled caps, predator night boost, and protected wildlife list.
- `Assets/HomeTownStory/Scripts/Animals/AnimalActor.cs` — Full Section 8 FSM (`Graze/Wander/Sleep/Alert/Flee/Stalk/Attack/Follow/Stay`), dog/cat adoption, procedural animal calls, zero reward for hitting animals, and Forest-Dept case on protected wildlife.
- `Assets/HomeTownStory/Scripts/Animals/AnimalSpawner.cs` — Biome-aware pooled spawner (city vs jungle vs water vs birds).
- `Assets/HomeTownStory/Scripts/World/WorldPropScattering.cs` — Teak trees & Aravalli rocks placed strictly outside town cores, roads, buildings, and water.
- `Assets/HomeTownStory/Scripts/Editor/Phase8SetupWizard.cs` — Expands `Region_Kushalgarh.asset` to the `4 × 4 km` connected world, creates `Region_Banswara.asset`, adds `_AnimalSystem`, `_NatureScatter`, and Pause fast-travel buttons.

## Setup Steps (in Unity 6 LTS)
1. Ensure Phases 3–7 have been run on `Phase3_KushalgarhGreybox.unity`.
2. Click **`HomeTown Story → Phase 8 → Expand to Banswara 4x4km, Jungle & Animals`**.
3. Open **File → Build Profiles → Android**, verify `Phase3_KushalgarhGreybox.unity` is selected, and click **Build And Run**.

## Phase 8 Phone Test Checklist (Send Back Results Before Phase 9!)
- [ ] Open Full Map → verify **4×4 km** world shows **Kushalgarh** (south), **Highway**, **Teak Jungle**, **Mahi Dam**, **Anand Sagar Lake**, and **Banswara City** (north).
- [ ] Use **Pause → `BANSWARA` / `JUNGLE` / `MAHI DAM` / `KUSHALGARH`** (or drive north up the highway) → chunks stream smoothly with zero falling through terrain.
- [ ] In **Kushalgarh / Banswara**: spot city animals (`Cow`, `StreetDog`, `Goat`, `Camel`, `Horse`, `Pigeon`, `Monkey`). Tap **`TALK`** on a **Dog/Cat** to adopt → verify it follows and toggles `FOLLOW / STAY`.
- [ ] In **Teak Jungle**: spot wildlife (`Leopard`, `Nilgai`, `SlothBear`, `Peacock`, `Parrot`, `Langur`). Test attacking a protected species → **Forest Dept case** raises Wanted stars with zero reward!
- [ ] Switch to **Night** in jungle → predators stalk faster and further.
- [ ] Confirm Phase 1–7 features still work cleanly.

**Reply with your Phase 8 test report before we start Phase 9 (Remaining Vehicles, Boats & Aircraft)!**
