# Contributing to WildLens

Read [`AGENTS.md`](AGENTS.md) first: it is the index of the project's context. Then [Design.md](Documentation~/Design.md)
for what WildLens is for and what it deliberately is not. This file is the practical side: setup, the loop, how the team
works, the checklist for every change and the release checklist.

## Setup
1. Unity 2021.3 LTS or newer (Unity 6 + URP is the primary target), and Git.
2. A Unity project with the package added from disk (**Package Manager ▸ + ▸ Add package from disk…**, pick this
   repo's `package.json`) so your edits are live, or from the git URL to test a pushed version.
3. Open or create a scene, **WildLens ▸ Vertical Slice Builder ▸ Build Slice In Open Scene**, save, press Play.

## The loop
1. Change code or builder logic.
2. **Compile check** (seconds, no Unity needed; needs the .NET SDK 6+, e.g. `apt-get install dotnet-sdk-8.0`):
   `Tools~/CompileCheck/compile-check.sh` builds five configurations (2021.3 legacy input, Input System, Unity 6 + URP,
   and both editor builds). See [its README](Tools~/CompileCheck/README.md). It proves the code compiles against 2021
   libraries; it does not prove it works, and it cannot see APIs that Unity 6 rejects.
3. **Rebuild the slice** in Unity (the scene is generated; never hand-edit it). Builder output changed? Bump
   `WildLensVersion.Environment`, or players' scenes won't be flagged as stale.
4. **Playtest the change in the place it affects, at the time of day it affects.** Hold T to let time pass. F3 shows
   camera diagnostics and the scene's build version; F4 runs the zoom self-test; **WildLens ▸ Capture Comparison
   Shots** saves before/after views from every scenic viewpoint.
5. Screenshots decide. If it doesn't look or feel better on screen, it isn't.

## Working with the director (most agents cannot run Unity)
- **You probably can't run Unity.** After every change run the compile check. Then the director rebuilds and playtests.
  **Their screenshots are the truth**; sound has only ever been judged from spectrograms.
- **The director** is a non-programmer playtester. They install by Package Manager git URL
  (`https://github.com/revDWD/WildLens.git`), use GitHub Desktop, and send screenshots, feedback and pasted **Asset
  Audit** reports (**WildLens ▸ Asset Audit Report**: the only view into their project and its packs, see
  [DirectorsPacks.md](Documentation~/DirectorsPacks.md)).
- Give plain steps ("Update the package, check the Console for red errors, then Rebuild"), commit and push finished
  work to `main`, and **always say what to look at and screenshot next**, and what is not yet verified.
- When an update "does nothing", or an audit shows an older version than the one released, ask for the Console's red
  lines first.

## How the team works (since 1.7)
The lead agent acts as director: it plans, makes the art and design judgments, reviews and integrates. It hands
implementation to compartmentalised subagents that own **disjoint files** (wildlife, small life, UI, reserve, assets,
docs). Every workstream is compile-checked in a **copy** while the others keep editing. An **independent, read-only
reviewer who did not write the code** then reads each workstream for what only real Unity would show, and its findings
are fixed **before** release (this has caught 0.67 m songbirds, clips that did not loop, frogs that could not hop,
colours that never reached the models, a viewfinder row under the brackets...). Terrain is prototyped and **measured
outside Unity** before it ships. Then versions and docs, a final compile check, and a push to `main`. Do not skip the
reviewer: it has paid for itself every time.

## Rules that keep the project healthy
- **Every file outside `~` folders needs a `.meta`** with a unique GUID (Unity can't generate them inside an
  immutable package). Folders ending in `~` (`Art~`, `Documentation~`, `Tools~`) are ignored by Unity.
- **Only free art that may be passed on is committed**: CC0, or a free licence such as CC-BY with the author credited
  (`Art~/CREDITS.md`; director's decision, 1.10). Store assets (free ones included) and "personal use" models stay in
  users' projects. Never commit secrets or generated `Assets/` content. The rule in full:
  [Design.md](Documentation~/Design.md) section 6.
- **Enums that are serialised are append-only** (`AnimalActivity`, `HotspotType`, `PlaceholderBody`, `RhythmPlace`...):
  append, never reorder.
- **Species assets and journal saves are versioned and migrated** (`SpeciesAssetMigrator`, `JournalData`): never
  break a user's tuned assets or journal.
- **Walkable things are sized for the player**: doorways ≥ 1.0 m × 1.95 m, steps ≤ 0.4 m (CharacterController r 0.35,
  skin 0.05, h 1.8).
- **Never write to shared assets in Play mode** (copy sky materials and volume profiles first, as `DayCycle` does).
- **Rebuild, don't hand-edit.** Nothing in the scene is hand-edited; improvements land by rebuilding.

## Checklist for every change
The reasons behind these are in [Lessons.md](Documentation~/Lessons.md).

**Always**
- The compile check passes. New file or folder → commit its `.meta`.
- **Before release, grep new code for Unity APIs that Unity 6 rejects** (anything instance-ID:
  `objectReferenceInstanceIDValue`, `GetInstanceID`, `InstanceIDToObject`). The compile check uses 2021 libraries and
  cannot see them; reach such values by reflection.

**Versions to bump**
- Builder output changed → bump `WildLensVersion.Environment` (old scenes are then flagged stale).
- `Art~` changed → bump `ArtLibrary.ImportVersion` and update `Art~/CREDITS.md`.
- Factory output changed, a species' colours changed, **or anything about how models' materials are made** → bump
  `AnimalPrefabFactory.FactoryVersion` (auto-built models are then refreshed; colours are baked into the model's
  materials).
- Changed a generated small-life model → bump `SmallLifeModels.ModelVersion`.

**Wildlife**
- A new species → `SpeciesDefaults` (data, appended last); `WildlifeSpawner`'s own-stream set **and** the **newest
  late-stream set** (four schemes: 1.8 and earlier use none, 1.10's four use the first, 1.13's boar and muskrat the
  second, 1.14's five the third; a species added after 1.14 ships needs a fourth set, with its own salts in `WildlifeSpawner`
  and `WildlifeSchedule`), so animals that already exist keep their places and timing; `WildlifePackSetup`'s name table; a real size in
  `AnimalPrefabFactory.RealSize`. It needs a place it would really live, never a count.
- Retune a voice → edit its one line in `VoiceBank` (assets leave `voice` off). A new species gets a voice there too, or
  is silent on purpose (say why in the file).
- New species habit → data in `SpeciesDefaults` (`WeatherHabits`, one hint sentence in the field notes), then
  `SpeciesDefaults.ApplyHabits` carries it to existing assets; never a trigger.
- A species that should be **absent at times** (basking) → `awayUnlessFair` / `fairFromHour` in its `WeatherHabits` (the
  spawner gives it an `AnimalRetreat`), never a script. A **bank or ledge dweller** → `maxStepDown`.
- **A flyer must never get `awayUnlessFair`** (it is for ground baskers: a bird would pop in near the ground and vanish
  mid-air). Keep it present and on its perch in bad weather (`fairOnlyPeriods`, `foulPlace` Perch, `rainPlace` Perch).

**Reserve and scenery**
- New terrain shaping → carve it in the **late geography step** and settle what stands there; **prototype and measure
  first** (outside Unity), and use a private random stream.
- New scenery → route through kit roles (`KitPlacement`); keep the random sequence unchanged when the kit is empty.
  Never take a new value from the builder's shared random sequence: use a separate, seeded `System.Random`.
- **Never delete scenery that a later step draws from a list of** (rocks, logs and stumps for small life, for example):
  a shorter list moves everything placed after the gap. Clear only what nothing later counts, or keep away from it.
- A new roofed place → add a `RainShelter` sized from the roof's own numbers, in the builder that makes the roof.
- New sign → `SignKit.Sign`/`SignKit.Panel`, positions in **reader space**; check the `SignCheck` Console line. Sign
  text uses `SignKit.TextMaterial`; never assign `font.material`.
- New prop on legs or posts → name supports `Post`/`Leg` (log seats `Seat Log`) so `GroundingPass` grounds them.
- Anything walked into → doorways ≥ 1.0 m × 1.95 m, steps ≤ 0.4 m.

**UI and settings**
- New UI → style it from `UiStyle`; **nothing persistent on screen**; any uGUI, Input System or URP member you use must
  exist in real Unity, not just in the compile-check stubs (add a stub member when you use a new one).
- A new setting → `GameSettings` (default, clamp, key, setter that applies and saves), then a row in `PauseMenuView`;
  keys keep the `WildLens.` prefix.

**Packs**
- Never depend on a store pack's code, and never assume a pack is imported: ask for the Asset Audit
  ([DirectorsPacks.md](Documentation~/DirectorsPacks.md)).

## Release checklist
1. `Tools~/CompileCheck/compile-check.sh` passes.
2. Rebuild the slice in a clean project (no Terrain) and in one with an existing Terrain; play a full day. (If you
   cannot run Unity, say so in the changelog entry: "not yet verified".)
3. Bump `package.json` and `WildLensVersion.Package`; bump `WildLensVersion.Environment` if builder output changed;
   update `WildLensVersion.Features`, `RecentChanges`, `ReleaseName`, `ReleaseDate` (the Reserve Board shows them).
4. `ArtLibrary.ImportVersion` and `Art~/CREDITS.md` if `Art~` changed.
5. Documents: `CHANGELOG.md` (with "What to do", "What to look at and screenshot" and "Not yet verified");
   [Systems.md](Documentation~/Systems.md); [ProjectState.md](Documentation~/ProjectState.md) (current state);
   [History.md](Documentation~/History.md) (the release and its lessons) and [Lessons.md](Documentation~/Lessons.md)
   (any new mistake); [Roadmap.md](Documentation~/Roadmap.md) (next steps);
   [DirectorsPacks.md](Documentation~/DirectorsPacks.md) if a new audit arrived. In `AGENTS.md` only the version line
   and the one-paragraph state change: keep it an index.
6. Commit, push; users update via Package Manager and **rebuild the slice**.
