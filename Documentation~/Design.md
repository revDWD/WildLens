# Design: vision, philosophy and direction

What WildLens is trying to be, the rules that have paid off, and the direction for wildlife, scenery and photography.
This is the home of the design text that used to sit in [AGENTS.md](../AGENTS.md) (moved here in 1.13.1, nothing
dropped). Read it before proposing a feature. What to build next is in [Roadmap.md](Roadmap.md); why each rule
exists is in [History.md](History.md) and [Lessons.md](Lessons.md).

## 1. Vision

A **naturalist's reserve**: somewhere people would happily spend an afternoon walking trails, riding to an
overlook, watching wildlife and taking photographs. **The place is the product; photography is the reason to be
there.** You walk or ride a small trail bike around a generated reserve (meadow loop, ridge overlook, Cattail Pond,
old-growth grove, meadow blind, Willow Creek with its ford and falls, Reserve Road, footpaths, hidden places), notice
animals, approach without spooking them, and photograph them with a telephoto or, since 1.5, a macro lens. The
direction has grown in steps, each from a playtest:

- **0.7, a reserve, not a loop:** places worth travelling to, each with a reason to go.
- **0.8, a simulation of a place, not a feature-heavy game:** ecological structure (dense, open, sparse), water that
  connects places, habitats with identities, quiet stewardship, wildlife where it would really be.
- **0.9, a place with rhythms:** dawn mist, golden hour, dusk; "I want the pond at dawn" should emerge from the world.
- **1.4 to 1.5, elevation, weather and small life:** ridges and valleys, a forecast to plan around, a macro lens for
  wildflowers, insects, frogs and fungi (as models arrive).
- **1.9 to 1.13, a place that answers the weather and has voices:** deer shelter from rain and come out in the first
  sun, songbirds bathe after it, the hawk soars only in fair weather, turtles and snakes bask only in the sun; bird
  song, frogs and crickets are made in code and heard from the animal itself; the blind, the Reserve Board and the
  Rock Shelter are dry. These are natural events: conditions, never scripts.

The question is never "what system is missing?" but **"what would make this place feel more real?"** Every playtest
since 0.6 has rewarded realism of place (light, habitat, water, height, signs) and been indifferent to mechanics.

Inspirations: *Pokémon Snap* (the photograph is the reward), *Firewatch* (a place that feels real, a calm pace), and
real nature observation (patience, and the moment an animal accepts you).
The full story of each step: [History.md](History.md).

## 2. Design philosophy

**Priorities, in order:** feel of the encounter → camera feel → visual credibility → content breadth.

**The loop:** ride → spot something → stop → park (R) → raise the camera → walk the last stretch → back to the bike.
Anything that adds friction to it is a bug.

**Working rules that have paid off** (each was learnt the hard way; see [History.md](History.md)):
- **Approachable realism.** Behaviour is grounded in real animals but tuned so patience always works: standing still
  always lets an animal settle.
- **Encounters from placement, rhythms from the clock and the weather.** Hotspots, residences and schedule anchors put
  animals where they'd be; time of day and weather move them, and since 1.9 the weather also brings natural events (a
  bath after rain, a hawk that waits out the grey). Nothing spawns on cue. Patterns are consistent and learnable.
- **Events are conditions, never scripts.** Something may happen because of the **hour**, the **weather now**, the
  **weather lately** or the **forecast**. It never happens because of the **player**, a counter, a marker or a reward, and
  the same hour and forecast always give the same result. A hint belongs in a species' field notes, not on the screen.
- **Destinations, not distance; ecology over geography; elevation first.** Never grow the world without a reason to
  visit; vary it by habitat; ask what the ground does before building anything.
- **"Why would a photographer come here?"** Every landmark answers it with a subject, light or a view.
- **Trail hierarchy.** The Reserve Road is for getting between places (riding); footpaths are for being somewhere
  (walking). Roads stop at pull-offs.
- **Stewardship, lightly.** Signs, bridges, benches and a register say "someone looks after this place", never a
  theme park.
- **A sign is read in two seconds from the trail:** big title, one short line, a pictogram, a number. Paragraphs go.
- **Consolidate at entrances** (1.6). One deliberate structure says more than four loose signs.
- **Hidden, not collected.** Optional places are found and named once, never counted or rewarded.
- **Prove it, don't assume it.** When the player says something doesn't work, build a probe (F3 overlay, F4 zoom
  self-test, stale-scene notice, `SignCheck`) before changing anything else.
- **Rebuild, don't hand-edit.** Licence safety is absolute (section 6).

**The trail bike:** a small trail bike (Trail 125-like), quiet-ish, friendly, practical. Modest speed (about 45 km/h on
the Reserve Road, about 22 on footpaths, about 20 across country), gentle acceleration, loud to wildlife on purpose so
the last stretch is always on foot. No stunts, damage, fuel or upgrades. Detail: [TrailBike.md](TrailBike.md).

## 3. What makes WildLens successful

From every playtest so far, the things players respond to:
1. **The approach.** Animals notice you (Calm → Aware → Alert → Fleeing); you freeze, they settle, you creep closer.
2. **A camera that feels like a camera.** Raise, zoom in steps, autofocus hunting and locking, the shutter
   blackout, the print developing.
3. **Fair, legible grading.** Frame fill, focus, behaviour and composition, with viewfinder brackets that show the
   grade *before* you press the shutter. Poor / Good / Excellent, not numbers.
4. **A place worth looking at through a 16× lens**: scanned ground, rock and wood, HDRI skies, real relief.
5. **A place worth travelling through**: named destinations with signature details (the ridge telescope, the
   canoe, the Grandmother Oak, the falls), connected by the creek and the road.
6. **Time and weather that change the place**: the same spot is different at dawn, at dusk and after rain.

## 4. Things we deliberately avoid

Left out on purpose. Don't add them unless the director asks:
- **Progression, XP, currency, unlocks, missions, quests, achievements, checklists, inventory, crafting.** WildLens
  is about attention, not accumulation. The journal (species seen, best photo each, the field notebook) is the only
  record.
- **Combat, hunting, survival, failure states.** A fleeing animal is the only "fail", and it comes back.
- **Collectibles**, **scripted or triggered wildlife events** (anything aimed at the player, counted or rewarded), quest
  markers, compass HUDs, and **an always-on HUD** (the screen is empty by default since 1.9: a faint centre dot, quiet
  prompts that retire, the viewfinder when the camera is up). Natural, condition-driven events (section 2) are wanted.
- **A faster or more capable bike.** Fix routes, not the vehicle.
- **New systems during presentation milestones.** When the loop works and the look doesn't, fix the look.
- **A bigger map without a reason** to go to the new part.

The complete list, with what to build instead: [Roadmap.md](Roadmap.md) ("Not to build").

## 5. The three directions

### Wildlife

Thirty-eight species are in, each with a place first (a niche) and a body defined as data. **Since 1.9 each can also have
weather habits** (`WeatherHabits`: where it goes in rain, after rain, in fair weather only; a livelier window after rain; a
hint sentence in its field notes). Habits are data, the rules are `WeatherHabitRules`, and the day is the same every time.
**The upgrade rule (1.9):** a model WildLens chose itself is replaced when a strictly better one is imported (a real Fox
over the tinted dog); a model chosen by hand in a setup window is never touched. **From 1.6, animals do not
need to be photorealistic or share one style.** Recognisable silhouette → animation → variety → consistency within a
species → realism, in that order. A stylised owl is a fine barred owl; one tinted songbird model can be five species.
Mixed packs are fine, and since 1.13 so is a mixed look in the scenery (below).

**Since 1.10 they also have voices** (`VoiceBank`: 27 of the 38 species, the 1.14 chipmunk, oriole and bunting being the
newest; the fox, cottontail, raccoon, opossum, black bear, turtle, skunk, snake, muskrat, turkey vulture and box turtle are
silent on purpose). A new species should
get a voice, or a stated reason for silence.

**Since 1.11 four more** (mallard, painted turtle, striped skunk, common garter snake) live on banks, a log, a den and a
rock, and the turtle and snake **bask only in fair weather** (`awayUnlessFair`; when not out they are simply not there).
**Since 1.13 two more:** the **wild boar** (a sounder of 2 to 3 in the deep woods, away from the bear; in cover in rain,
rooting afterwards; from the director's Wild Boar pack, a placeholder without it; a grunt voice) and the **common
muskrat** (the banks of Cattail Pond and the Hidden Pond; silent; from the free Quirky Series pack). **Since 1.14 five more,
at the director's request for biodiversity:** the eastern chipmunk, turkey vulture, Baltimore oriole, indigo bunting and
eastern box turtle, each a tinted stand-in on a model already in the project (the asset order in section 6).

**Next:** confirm the 1.13.1 fixes, then playtest 1.14 and 1.13 (the five new species, the boar at dawn and dusk under the old oaks, the muskrat on the
bank, the voices by ear, the pack birds and insects through the lens) and fix what the pictures and the director's ears
show. Then **real models for the turkey** and the placeholders (heron, raccoon, owl, sandpiper, groundhog), plus a truer
opossum: the model search is finished (see [ProjectState.md](ProjectState.md)), the director downloads them in a browser
and the upgrade rule swaps a better model in. Candidates still waiting for a model: goose, woodpecker, dove, bat, beaver
(and real models for the 1.14 stand-ins). New species need a place they would really live, never a count, a voice or a stated silence, an entry
in `WildlifePackSetup`'s name table, a real size and the spawner's own-stream set plus the **newest** late-stream set.

Detail: [WildlifeCampaign.md](WildlifeCampaign.md) (the plan), [WildlifeAssetStrategy.md](WildlifeAssetStrategy.md)
(models), [WildlifeExpansion.md](WildlifeExpansion.md) (the framework, adding a species, events as data, voices).

### Environment

**Grounded, and free to mix.** Scanned surfaces, real relief (landforms regenerate WildLens's own terrain each
build), density that varies with habitat, water that connects places, light that changes through the day and the
weather. Never flatten land to make placement easy.

**A mixed look is welcome** (1.13: the old rule "the environment stays photographic, never mix stylised scenery" is
withdrawn). The director, November 2026, about stylised tree packs the Environment Kit had pulled in: "keep them, i do
not mind a mixed look, of stylized and realistic, whichever model is better for the situation". Use whichever model is
better for the situation, stylised or realistic, low-poly or scanned. What still matters is that things belong in an
eastern woodland reserve (no palms, cacti, snow or fantasy trees; the Environment Kit rejects by place, never by style),
sit on the ground properly and read well through the lens. Ground every prop.

The biggest open gain is **trees** (via the Environment Kit's SpeedTree route, unproven in Unity), then grass, props,
night sky and wet weather. **Since 1.9 geography is a lever too:** Hemlock Ravine was carved in a **late** step that
moves nothing built before it (measured on eight seeds first). The world is 900 m with about 26 to 30 m of relief and a
mean slope of about 4°, so more relief is the next lever, never more distance.

Detail: [EnvironmentMigration.md](EnvironmentMigration.md), [ReserveExpansion.md](ReserveExpansion.md),
[VisualRoadmap.md](VisualRoadmap.md).

### Photography

Two lenses, one ritual. **Telephoto** (1 to 16×, FOV 50° → 3.34°) for wildlife at a distance, graded on frame fill,
focus, behaviour and composition, with live brackets. **Macro** (M, since 1.5) for small life at your feet, graded on
frame fill, focus within about 12% of distance, and centring, recorded in the journal's field notebook (its own page,
A / D, since 1.9: only what you found). 47 subjects since 1.14, most with models WildLens generates (a pack's model
always wins); they come out for conditions (sun, sun after rain, warm hours, fair evenings, wet nights). Keep new modes
*beside* the telephoto pipeline, not inside it. Grades stay words (Poor/Good/Excellent). The journal is the only
record: no scores, no completion.

Detail: [Systems.md](Systems.md) (Camera, Photography, Macro).

## 6. Asset strategy

- **What matters in a model, in order** (director, 28 November 2026, the decision behind 1.14): **recognisable wildlife,
  biodiversity, animation quality, personality, realism.** "A recognizable owl is better than no owl." So a species whose
  shape reads (a tinted stand-in, if need be) is worth shipping before a perfect model exists, and realism comes last. It
  sits beside the mixed-look decision ([Roadmap.md](Roadmap.md), "Not to build"): reject by place, never by style.
- **Committed: free, and free to pass on** (director, November 2026: "assets no longer need to be CC0, just free"). Any
  free licence that allows redistribution is welcome in `Art~`: CC0, and attribution licences such as CC-BY **with the
  author credited** in [`Art~/CREDITS.md`](../Art~/CREDITS.md). So far: Poly Haven skies, terrain, surfaces, rocks, wood,
  plants; Quaternius animals; and, since 1.10, eight animals from OpenGameArt by several authors (all CC0 but the skunk,
  CC BY 4.0, credited). Keep sizes modest (2k): `Art~` ships to every user.
- **Store assets, free ones included, are never committed** (the Asset Store EULA forbids redistribution). The user
  imports them locally; WildLens finds and places them: the **Environment Kit** for scenery (by ecological role),
  **Animal Model Setup** and **Wildlife Pack Setup** for animals, **Macro Subjects From Packs** for small life, a
  named-pivot model for the bike. What the director has imported: [DirectorsPacks.md](DirectorsPacks.md).
- **Everything else is generated**: meshes, icons, materials, the terrain's landforms.
- Still not committable, because their licences forbid passing the files on: Asset Store packs (free ones included),
  "personal use only" models, re-uploads of paid packs. The user may import any free asset into their own project.
  HDRP-only environments remain unusable.

Detail: [VisualRoadmap.md](VisualRoadmap.md), [EnvironmentMigration.md](EnvironmentMigration.md),
[WildlifeAssetStrategy.md](WildlifeAssetStrategy.md) ("Licence rules").
