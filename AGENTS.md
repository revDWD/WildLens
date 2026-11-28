# AGENTS.md: WildLens

**The index of WildLens's project context, for anyone continuing it, person or AI agent.** It is a compendium, not a
manual: each topic gets a few lines of orientation and a link to the document that holds the detail. If a fact is
worth more than a line, it belongs in a linked document, not here.

## 1. What it is

*Willow Creek Nature Reserve*: a quiet first-person wildlife photography game (**v1.14.0**, "Small Wonders"). You walk
or ride a small trail bike around a generated reserve, notice animals, approach without spooking them, and photograph
them with a telephoto or a macro lens. The day turns, the weather follows a forecast, and 38 species keep hours, answer
the weather and have voices. **The place is the product; photography is the reason to be there.**
It is a Unity UPM package (`com.revdwd.wildlens`, Unity 2021.3+, Unity 6 and URP tested). An editor builder generates
the whole reserve into a scene; nothing is hand-edited. → [Design.md](Documentation~/Design.md), [README.md](README.md)

## 2. How work gets done

- **You probably can't run Unity.** After every change run `Tools~/CompileCheck/compile-check.sh` (five configurations,
  needs the .NET SDK 6+). It proves the code compiles, nothing more.
- **The director** is a non-programmer playtester. They update by Package Manager git URL, rebuild, and send
  screenshots, feedback and pasted **Asset Audit** reports. **Their screenshots are the truth.**
- Give plain steps ("Update the package, check the Console for red errors, then Rebuild"). Commit and push finished
  work to `main`. **Always say what to look at and screenshot next, and what is not yet verified.**
- **The method (since 1.7):** the lead agent directs (plans, judges, integrates). Implementation goes to subagents that
  own **disjoint files**, each compile-checked in a copy. An **independent, read-only reviewer who did not write the
  code** reads every workstream before release, and its findings are fixed first. Do not skip the reviewer.

→ [CONTRIBUTING.md](CONTRIBUTING.md)

## 3. Non-negotiables

Each is one line here. The reasons are in [Design.md](Documentation~/Design.md), [Lessons.md](Documentation~/Lessons.md)
and [Roadmap.md](Documentation~/Roadmap.md) ("Not to build").

- **No progression:** no XP, currency, unlocks, missions, quests, achievements, checklists, collectibles, inventory,
  crafting, combat, hunting, survival or failure states. No faster bike. No bigger map without a reason to go there.
- **Events are conditions, never scripts.** The hour, the weather now, the weather lately, the forecast. Never the
  player, a counter, a marker or a reward.
- **Nothing persistent on screen.** The screen is empty by default; no always-on HUD, markers or compass.
- **Rebuild, don't hand-edit.** Everything in the scene is generated. Builder output changed → bump
  `WildLensVersion.Environment`.
- **Licence rule:** commit only files that are free **and** redistributable (CC0, or credited CC-BY), listed in
  `Art~/CREDITS.md`. Never commit store packs, free ones included.
- **A package cannot depend on a store pack's code,** and a pack is only "there" when the Asset Audit shows it.
- **Serialized enums are append-only.** Species assets and journal saves are versioned and migrated.
- **Never consume the builder's shared random sequence.** Use a private, seeded `System.Random`; carve terrain late.
- **Unity 6 rejects instance-ID APIs** (`GetInstanceID`, `InstanceIDToObject`, `objectReferenceInstanceIDValue`) and
  the compile check cannot see it. Grep for them before release.
- **A mixed look is welcome.** The director: "keep them, i do not mind a mixed look, of stylized and realistic,
  whichever model is better for the situation". Reject scenery by place, never by style.

## 4. Current state, in one paragraph

**1.13.0 compiles and runs on Unity 6000.6.10f1 (URP)**; the director, 28 November 2026: "it is looking great though".
Its two bugs (tree-sized groundhogs, magenta blobs in the grass) are addressed by **1.13.1, not yet confirmed**. No newer
evidence has arrived. At the director's request ("A recognizable owl is better than no owl") **1.14.0 is an expansion,
ahead of the tuning step**: five species, all tinted stand-ins (chipmunk, turkey vulture, oriole, indigo bunting, box
turtle), fourteen generated macro subjects (47 in all), flower drifts, the Nurse Log (an eighth hidden place), and the
first pack fittings (the hanging footbridge as a look, the cog on the pause card). **All of 1.14 is unseen.** Still
unseen or unheard: the boar, the pause card, most of 1.9 to 1.14, and every voice. Four species are placeholder bodies;
the turkey is a tinted chicken. The authors have never run Unity.
→ [ProjectState.md](Documentation~/ProjectState.md)

## 5. What to do next

1. Confirm the 1.13.1 fixes from the director's screenshots and the `[WildLens] Material guard (scene)` Console line.
2. See 1.14: the screenshot list in its changelog entry, and the `Small life:`, `Reserve:`, `Footbridge:` and `Pause
   icons:` Console lines (the footbridge and the cog are written, unseen).
3. **1.15 "Seen and Heard"**: tune 1.13.1 and 1.14 (and 1.9 to 1.13) from screenshots and the director's ears; then the
   cicada's buzz and other small-life sound. No new features until it looks and sounds right.
4. Real models for the turkey, the placeholders and the 1.14 stand-ins (a browser job for the director).
5. Then water life, more relief, trees, night, and the journal's "???" rows (the director's decision).

→ [Roadmap.md](Documentation~/Roadmap.md) (2.0 "True to Life"), [ProjectState.md](Documentation~/ProjectState.md) section 5

## 6. The compendium

### Start here
| Read | When… |
|---|---|
| [README.md](README.md) | you want the player's view: what the game is, install steps, controls |
| [CONTRIBUTING.md](CONTRIBUTING.md) | you are about to change anything: the loop, the checklist, releasing |
| [Documentation~/ProjectState.md](Documentation~/ProjectState.md) | you need to know what works, what is broken and what nobody has seen |
| [Documentation~/Roadmap.md](Documentation~/Roadmap.md) | you are choosing what to build, or wondering if something is off-limits |

### Design and direction
| Read | When… |
|---|---|
| [Documentation~/Design.md](Documentation~/Design.md) | you need the vision, the philosophy, the loop, the bike principle, what players respond to, what we avoid, the wildlife, environment and photography directions, or the asset strategy |
| [Documentation~/Roadmap.md](Documentation~/Roadmap.md) ("Not to build") | someone proposes a system, a reward or a marker |
| [Documentation~/History.md](Documentation~/History.md) | a decision looks odd: most have a playtest behind them |

### Current state and plans
| Read | When… |
|---|---|
| [Documentation~/ProjectState.md](Documentation~/ProjectState.md) | you need the newest evidence, the proven list, the unseen list per release, the weakest list |
| [CHANGELOG.md](CHANGELOG.md) | you need what a version changed, and what the director was asked to screenshot |
| [Documentation~/Roadmap.md](Documentation~/Roadmap.md) | you need the order of work for 2.0 and after |
| [Documentation~/VisualRoadmap.md](Documentation~/VisualRoadmap.md) | you need the honest list of visual weaknesses and art sources |

### How systems work
| Read | When… |
|---|---|
| [Documentation~/Architecture.md](Documentation~/Architecture.md) | you are lost in the code: the overview, the builder pipeline, the file map, key flows |
| [Documentation~/Systems.md](Documentation~/Systems.md) | a number looks wrong, or you need how a system behaves: camera, grading, awareness, day, weather, habits, voices, macro, signs, terrain, the pause card |

### Content
| Read | When you work on… |
|---|---|
| [Documentation~/WildlifeExpansion.md](Documentation~/WildlifeExpansion.md) | a new species, a weather habit ("Events as data"), a voice |
| [Documentation~/WildlifeCampaign.md](Documentation~/WildlifeCampaign.md) | which species to keep, replace and add; small life; ecology by place |
| [Documentation~/WildlifeAssetStrategy.md](Documentation~/WildlifeAssetStrategy.md) | animal models: the upgrade rule, free sources, Wildlife Pack Setup, licence rules |
| [Documentation~/Systems.md](Documentation~/Systems.md) (1.9.0 "Small life", Macro) | small life and the macro lens |
| [Documentation~/ReserveExpansion.md](Documentation~/ReserveExpansion.md) | places, tracks, the ravine, hidden places, future places |
| [Documentation~/EnvironmentMigration.md](Documentation~/EnvironmentMigration.md) | scenery, trees, grass, the Environment Kit |
| [Documentation~/TrailBike.md](Documentation~/TrailBike.md) | the bike: its model, free models reviewed, dropping one in |
| [Art~/CREDITS.md](Art~/CREDITS.md) | any committed art file: its source and licence |

### Process
| Read | When… |
|---|---|
| [CONTRIBUTING.md](CONTRIBUTING.md) ("Checklist for every change") | you add a species, sign, prop, setting, roof, terrain or UI: what else must change |
| [CONTRIBUTING.md](CONTRIBUTING.md) ("Release checklist") | you release: versions, changelog, which documents to update |
| [Tools~/CompileCheck/README.md](Tools~/CompileCheck/README.md) | the compile check fails, or you use a new uGUI, Input System or URP member (add a stub) |
| [Documentation~/Systems.md](Documentation~/Systems.md) (1.9.0, 1.10.0) | you change the pure rules (`WeatherHabitRules`, `VoiceRules`, `NaturalConditions`). There is no automated test suite: the compile check is the only automated check |

### Evidence and probes
What the director can send, and what each tells you. Ask for these before theorising.
| Probe | What it tells you | Documented in |
|---|---|---|
| **Asset Audit** (WildLens ▸ Asset Audit Report, pasted) | the WildLens version actually installed, every pack and file kind, "animals as built" with materials, bridges, icons | [Systems.md](Documentation~/Systems.md) 1.7.0, 1.10.0, 1.13.0; [DirectorsPacks.md](Documentation~/DirectorsPacks.md) |
| Console, red lines | why an update "did nothing": a compile error blocks everything | [Lessons.md](Documentation~/Lessons.md) section 6 |
| Console `[WildLens] Wildlife models…` | which model each species got, its materials, fur and LOD messages | [Systems.md](Documentation~/Systems.md) 1.10.0, 1.13.0 |
| Console `[WildLens] Material guard…` | which materials could not be drawn and were replaced (scene-wide since 1.13.1) | [Systems.md](Documentation~/Systems.md) 1.11.1, 1.13.1 |
| Console `[WildLens] Environment Kit…`, `Small life:`, `Reserve:` | what the kit picked and rejected; macro subjects placed; the ravine and hidden places built | [Systems.md](Documentation~/Systems.md) 1.9.0, 1.13.0 |
| Console `[WildLens] Footbridge:` | whether the pack hanging bridge was found, its measurements, and how many footbridges wear it (or why not) | [Systems.md](Documentation~/Systems.md) 1.14.0 |
| Console `[WildLens] Pause icons:` | which cog sprite the pause card's Settings row got, or why none | [Systems.md](Documentation~/Systems.md) 1.14.0 |
| Console `[WildLens] Sign check:` (`SignCheck`) | lettering that overflows or misses its board, after every build | [Systems.md](Documentation~/Systems.md) 1.4.0 |
| **F3** overlay, **F4** zoom self-test | cameras, field of view, input backend, scene build version, shelter; measured zoom | [Systems.md](Documentation~/Systems.md) 0.5.0, 1.10.0 |
| Stale-scene notice | the scene was not rebuilt since the update | [Systems.md](Documentation~/Systems.md) 0.6.0 |
| Capture Comparison Shots | before and after views from every scenic viewpoint | [CONTRIBUTING.md](CONTRIBUTING.md) |

### Lessons
| Read | When… |
|---|---|
| [Documentation~/Lessons.md](Documentation~/Lessons.md) | **before any change**: every mistake that cost a milestone, by theme |
| [Documentation~/History.md](Documentation~/History.md) | you want the story behind a lesson, release by release |

### The director's packs
| Read | When… |
|---|---|
| [Documentation~/DirectorsPacks.md](Documentation~/DirectorsPacks.md) | you want to use a model, bridge or icon from a pack: what is imported, what WildLens does with it, what was rejected and why |

### Code entry points
The full file map is in [Architecture.md](Documentation~/Architecture.md).
| File | What starts there |
|---|---|
| [Editor/WildLensSliceBuilder.cs](Editor/WildLensSliceBuilder.cs) | the builder pipeline, in order |
| [Editor/ReserveBuilder.cs](Editor/ReserveBuilder.cs) | destinations, the creek, tracks, structures |
| [Editor/GeographyBuilder.cs](Editor/GeographyBuilder.cs) | the late geography step (carve late and settle) |
| [Editor/NurseLogBuilder.cs](Editor/NurseLogBuilder.cs) | the Nurse Log hidden place (1.14), planned and built after every older place |
| [Editor/MacroBuilderSmallWonders.cs](Editor/MacroBuilderSmallWonders.cs) | the 1.14 macro subjects, flower drifts and the Nurse Log's small life |
| [Editor/PackFittings.cs](Editor/PackFittings.cs) | the director's hanging footbridge and cog icon, measured and fitted at build time |
| [Editor/SignKit.cs](Editor/SignKit.cs) | every sign, in reader space |
| [Editor/AnimalPrefabFactory.cs](Editor/AnimalPrefabFactory.cs) | how animal models are built, sized and given materials (`FactoryVersion`, `RealSize`) |
| [Editor/WildlifePackSetup.cs](Editor/WildlifePackSetup.cs) | which pack model becomes which species (the name table) |
| [Editor/EnvironmentKitScanner.cs](Editor/EnvironmentKitScanner.cs) | which pack scenery fills which ecological role |
| [Editor/AssetAudit.cs](Editor/AssetAudit.cs) | the Asset Audit report |
| [Scripts/Core/WildLensGame.cs](Scripts/Core/WildLensGame.cs) | the runtime bootstrap |
| [Scripts/Core/WildLensVersion.cs](Scripts/Core/WildLensVersion.cs) | package and scene versions, the Reserve Board's release facts |
| [Scripts/Data/SpeciesDefaults.cs](Scripts/Data/SpeciesDefaults.cs) | all 38 species as data, with their weather habits |
| [Scripts/Wildlife/WildlifeSpawner.cs](Scripts/Wildlife/WildlifeSpawner.cs) | residents and the random streams that keep old animals in place |
| [Scripts/Wildlife/WeatherHabitRules.cs](Scripts/Wildlife/WeatherHabitRules.cs) | the pure rules for natural events |
| [Scripts/Audio/VoiceBank.cs](Scripts/Audio/VoiceBank.cs) | one voice recipe per species |
| [Scripts/UI/UiStyle.cs](Scripts/UI/UiStyle.cs) | the one style for everything on screen |

## 7. Reading order for a new agent

1. This file (5 minutes), then [CONTRIBUTING.md](CONTRIBUTING.md). Run the compile check once.
2. [ProjectState.md](Documentation~/ProjectState.md) and the latest [CHANGELOG.md](CHANGELOG.md) entry.
3. [Design.md](Documentation~/Design.md) and [Roadmap.md](Documentation~/Roadmap.md): what it is for, what is next, what is off-limits.
4. [Lessons.md](Documentation~/Lessons.md), then [Architecture.md](Documentation~/Architecture.md).
5. The content document for your topic (section 6), and [History.md](Documentation~/History.md) for the part you are
   changing, **before** you change it. Then ask the director for current screenshots.

**Keeping this file a compendium:** at a release change only the version, section 4 and section 5. New detail goes in
the linked document; add a row here only when a new document or probe appears.
