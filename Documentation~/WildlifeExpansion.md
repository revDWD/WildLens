# Wildlife expansion

WildLens 1.0 ships five species and a framework for more. A new species is **data, not code**: a Species Definition
asset (behaviour, senses, habitat, daily rhythm, generic placeholder body), optionally replaced by a purchased model.
This document is the plan for growing the reserve's ecosystem without growing its mechanics. The candidate list
still waiting for a model (goose, woodpecker, dove, bat, beaver; the duck, turtle, skunk and snake arrived in 1.11, the chipmunk and vulture in 1.14 as tinted stand-ins), each with its place and
hours, is in [WildlifeCampaign.md](WildlifeCampaign.md) §2. Crow, robin, chickadee, goldfinch, song sparrow and black
bear were added in 1.8, and eastern bluebird, tufted titmouse and Louisiana waterthrush in 1.9 (below), and **mallard, painted turtle, striped skunk and common garter snake in 1.11**, and **wild boar and common muskrat in 1.13**, and **eastern chipmunk, turkey vulture, Baltimore oriole, indigo bunting and eastern box turtle in 1.14** (tinted stand-ins; [Systems.md](Systems.md) "Small Wonders (1.14.0)"): thirty-eight species.

## Principles
1. **Every species earns its place in the reserve's story.** It should live somewhere specific and be active at a
   specific time, so it gives the player a new reason to be in a place at an hour ("herons at the pond at dawn",
   "the owl calls from the grove at dusk").
2. **Encounters from placement and rhythm, not new AI.** Use the existing brains (`GroundAnimal`, `FlyingAnimal`),
   awareness, hotspots, residences and `DailyRhythm`. If a species seems to need new behaviour code, first ask whether
   a hotspot, a rhythm or behaviour weights can express it.
3. **Recognisable at a distance, even as a placeholder.** Silhouette, colour blocks and field marks (mask, ringed tail,
   red epaulettes) matter more than detail.
4. **Licence safety is absolute.** Only free art that may be passed on is committed (CC0, or CC-BY with credit; since 1.10); store assets and "personal use" models are imported locally (see below).

## The framework (implemented in 1.0)

| Piece | Where | What it gives a new species |
|---|---|---|
| `PlaceholderBody.Generic` + `BodyPlan` | `Scripts/Data/SpeciesDefinition.cs`, `PlaceholderAnimalBuilder.BuildGeneric` | A recognisable body from proportions: **Quadruped**, **WadingBird**, **GroundBird**, **PerchingBird** (flight-capable, scaled), with options (face mask, ringed tail, tail length/thickness, beak/snout, ears) |
| `DailyRhythm` | `SpeciesDefinition.rhythm`, read by `WildlifeSchedule` | Where it spends dawn / morning / midday / golden hour / dusk / night: Home, Meadow, MeadowEdge, Brush, Woodland, Water, Ridge, Perch |
| `HotspotType.Water` | pond shallows (builder) | Water-edge homes (herons, raccoons); combine with Meadow/BrushPile/MatureTree/Perch |
| Weather habits (1.9) | `SpeciesDefinition.weatherHabits`, decided by `WeatherHabitRules`, applied by `WildlifeSchedule` | Where it goes in rain, after rain and in fair weather only; a livelier window after rain. See "Events as data" below |
| Behaviour weights | `SpeciesDefinition.behaviors` + `WeatherHabitRules.Bias` (via `WildlifeSchedule.Bias`) | Grazing, foraging, resting, sitting, perching, climbing... weighted by time of day |
| Residences | `WildlifeResidence` (builder) | Pin a species group to a specific place (a log pile, a snag) |
| Real models | **WildLens ▸ Wildlife Pack Setup** (many species, 1.6) / **Animal Model Setup** (one) | Animator Controller + correctly scaled prefab from any animated model; stand-ins and tints |

**Worked examples:** tick **Preview expansion species** in the builder settings and rebuild. `Raccoon` (generic
quadruped with mask and ringed tail; woodland by day, creek and pond at dusk and night) and `Great Blue Heron` (wading
bird; always at the water, wary, motionless hunting) are defined in `SpeciesDefaults.CreateExpansionPreview()`. Copy
their pattern.

### Adding a species: steps
(For a bank or ledge dweller that must stay out of the water, set `maxStepDown` (metres below its home) in step 4.)
1. Create a definition (copy an example in `SpeciesDefaults`, or **Create ▸ WildLens ▸ Species Definition**). Give it
   a stable, never-changing `speciesId` (save files use it).
2. Body: `Placeholder Body = Generic`, fill the `Body Plan`. Check the silhouette at 8× zoom.
3. Movement: `Ground` (mammals, waders, turkeys) or `Flying` (songbirds, owls; with a `PerchingBird` body).
4. Senses: start from the most similar species' awareness values; tune so patience always works.
5. Habitat: `habitat`, `preferredHotspots`, `hotspotAffinity`; add a `WildlifeResidence` in the builder if it should
   live somewhere specific.
6. Rhythm: enable `Daily Rhythm` and choose a place per period.
7. Photography: `photoSizeScale` (small animals < 1), `clearPhotoDistance`.
8. Add it to `SpeciesDatabase` (the journal picks it up automatically), rebuild, play a whole day.
9. **A real size** in `AnimalPrefabFactory.RealSize` (metres: birds beak to tail, mammals nose to tail or height; give a
   heron-like bird `MeasuredByHeight`). Without it a model is scaled from the placeholder's proportions, which is how
   every 1.7 songbird came out too big.
10. **Add its id to `WildlifeSpawner.OwnStreamSpecies`** if it is appended after 1.7, so it draws from its own random
    stream and moves no animal that was already there. **Since 1.11 also add it to the newest late-stream set** (1.10's four are in `LateStreamSpecies`, 1.13's in `LateStream2Species`, 1.14's in `W14LateStream3Species`; once a set has shipped, a new species needs a new set with its own salts in `WildlifeSpawner` and `WildlifeSchedule`). A place that holds only that set's species takes its own place number, and its animals their own seed and schedule counters, so nothing already there moves. Append to `SpeciesDefaults.CreateAll()`; never reorder.
11. Later: import a free pack and run Wildlife Pack Setup (or Animal Model Setup for one model). **A species also needs
   an entry in `WildlifePackSetup.Names`** (its exact names and stand-ins) or no pack model will ever be matched to it;
   check `Reserved` too (woodpecker, hummingbird, duck, mallard, goose and swan are held back for their own species; the duck is now the mallard's own exact word, so a duck model can only be the mallard).

## Planned species (roadmap)

Ordered by how much each adds to the reserve's story for the effort. All fit the existing brains. (This was the 1.1 plan.)

| # | Species | Body | Habitat & hotspots | Rhythm | Story it adds | Notes |
|---|---|---|---|---|---|---|
| 1 | **Great Blue Heron** | WadingBird (preview) | Pond shallows, creek mouth (Water) | Water all day; most active dawn | "The pond at dawn" gains a centrepiece | Flushes by walking for now; a take-off/flight-away would need FlyingAnimal support for ground birds |
| 2 | **Raccoon** | Quadruped, mask, ringed tail (preview) | Creek banks, mature trees (Water, MatureTree) | Woodland by day; water at dusk and night | Gives dusk at the creek a reason | Climbing behaviour exists (squirrel code); test with raccoon scale |
| 3 | **Wild Turkey** | GroundBird | Meadow edges, open woodland (Meadow, BrushPile) | Meadows morning and evening; woodland midday | Flocks (group size 4–8) crossing the Reserve Road | Fan tail via `tailLength`; strut display is a future behaviour weight |
| 4 | **Barred Owl** | PerchingBird (round head: add `headSize`) | Old-Growth Grove (MatureTree, Perch) | Perched by day (Resting), hunting meadow edges at dusk | The grove at dusk; a reason to stay late | A call (procedural hoot, like `AmbientSound`) would sell it |
| 5 | **Groundhog** | Quadruped (short legs, chunky) | Meadow edges by the road (BrushPile) | Meadow edge morning and late afternoon; burrow (Home) otherwise | Sentinel posture (Sitting weight) beside the road | A burrow mound prop at its residence |
| 6 | **Red-winged Blackbird** | PerchingBird (small) | Pond and creek reeds (Water, Perch) | Reeds all day; noisy at dawn | Life in the reeds; the first songbird | Needs perch points on reeds (`EnvironmentFeature` on reed clumps) |
| 7 | **Northern Cardinal** | PerchingBird (small, red) | Brush and the blind's feeder (BrushPile) | Feeder at dawn and dusk | Colour, and the blind feeder pays off | Add an `EnvironmentFeature` perch to the feeder |
| 8 | **Blue Jay** | PerchingBird (small, blue) | Mature trees, grove (MatureTree) | Active morning | Noise and colour in the woods | |
| 9 | **Coyote** | Quadruped (like fox, larger, grey) | Open grassland, far from paths (Meadow) | Dawn and dusk only; distant otherwise | Rare, wary, memorable | Very large awareness radius; one individual |
| 10 | **Virginia Opossum** | Quadruped (pale face, bare tail) | Woodland, creek (Woodland, Water) | Night and dusk | Night photography, if night becomes playable | Low priority until night is more than a time-lapse |

All ten above shipped in 1.1. **1.4 added two creek specialists**, because the creek itself (not the pond, not the
woods) had no wildlife of its own:

| Species | Body | Where | Rhythm | Why it earns its place |
|---|---|---|---|---|
| **Belted Kingfisher** | PerchingBird (big head, crest), low flight 1.5–4 m, patrols 8–16 m | Creek Ford only (residence; `groupCount` 0) | Home all day | Moving water plus a fast, wary bird on a snag: a hard, rewarding photograph |
| **Spotted Sandpiper** | WadingBird (small, short legs) | The ford's gravel bar | Home all day | A patient, close subject on stones and gravel; a reason to sit at the ford |

**What worked in the expansions (lessons):** each species was justified by a *place* (heron → pond shallows, owl →
grove, kingfisher → riffle), not by a count. Data-only bodies kept the cost to an afternoon each. Residents that
stay home (`RhythmPlace.Home`) make a place reliably "about" its animal; species that commute make the clock matter.
Use both deliberately.

**1.8 added six more, each because a place was waiting for it:**

| Species | Where | Why it earns its place |
|---|---|---|
| **American crow** | the trailhead (between the Reserve Board and the bike bay) and one road pull-off | The trailhead and the road had no wildlife; the first life you see |
| **American robin** | trailhead grass, the Meadow Loop's edge | A common bird close to the start |
| **Black-capped chickadee** | Fern Glade (hidden), Old-Growth Grove | Gives a hidden place a resident; the tamest animal in the reserve |
| **American goldfinch** | the blind's meadow | Colour in the wildflowers in front of the hide |
| **Song sparrow** | pond brush, Creek Alcove, loop brush piles | A small voice at the water's edge |
| **American black bear** | one, deep woods; dawn at the woodland edge, dusk at the creek | The director's decision: one individual, the widest awareness, always moves away, no failure state |

**What worked (1.8):** every one was added for a place first, and the pack model was found afterwards. Residences made from
existing site data (no random draws) moved nothing else in a rebuild. **What didn't:** the first placeholder bodies for
the songbirds were sized from proportions and came out far too big, and a pack model scaled from the same numbers was
0.67 m long. Give every species its real size.

**1.9 added three more for the new places** (residents only, `groupCount` 0, each a tinted Living Birds stand-in until a truer
model arrives):

| Species | Where | Why it earns its place |
|---|---|---|
| **Eastern bluebird** | the fence posts of the Old Cabin Ruins | a post to perch on and a meadow to drop to; out in the first sun after rain |
| **Tufted titmouse** | the woods in front of the Rock Shelter | nearly as tame as the chickadee; a bird for the woods round a hidden place |
| **Louisiana waterthrush** | Hemlock Run, below the cascade | the ravine's own bird: bobbing on wet stones, wary, busiest just after rain |

### Events as data (1.9)

A **natural event** is a species that moves because of the hour, the weather now, the weather lately or the forecast. It is
**data**: `SpeciesDefinition.weatherHabits` (`WeatherHabits`), read by `WeatherHabitRules`. **Never** a trigger, a spawn, a
counter or anything aimed at the player. To give a species a habit:
1. In `SpeciesDefaults`, set `s.weatherHabits = Habits(rainPlace, activeAfterRain, After(place, hours, needsSun)...)` (or
   `Bathes(s, hint)` for a songbird that sits in brush in rain and bathes after it). `rainPlace` null means the general rule
   (open ground goes to the woods, the ridge to a perch; animals in brush, at water or at home stay put). A species that
   should only be out in fair weather in certain periods sets `fairOnlyPeriods` (`WeatherHabits.PeriodMask(2, 3, 4)`) and a
   `foulPlace`. `overcastEarly` brings the next period's hours on a grey day. `RhythmPlace.Roost` with `roostLabel` gathers it at one of its own residences.
2. Add **one short natural sentence** to its field notes with `Hint(s, "...")`: a hint, never an instruction. The same
   sentence lets the migration add it to an existing asset without overwriting hand-edited notes.
3. Existing assets receive it by `SpeciesDefaults.ApplyHabits` (data version 4; 5 since 1.10). A species whose **rhythm or colours** changed
   must be listed in `RhythmRevisedIn19` / `ColoursRevisedIn19` (or a new set) so they reach assets that still have the old values.
4. Check the day: forecast day 3's shower (about 13:30 to 16:06 and the hours after) and day 4's dusk rain are the test days.
   Animals must never all move on one frame (the stagger handles it) and **standing still must still let an animal settle**.

**Absent at times (1.11).** A species that is simply not there in some weather (the painted turtle and garter snake, which bask) sets
`weatherHabits.awayUnlessFair = true`, `fairOnlyPeriods` (the periods it may be out in) and `fairFromHour` (the earliest hour).
`WildlifeSpawner` then gives it an `AnimalRetreat`, and `WildlifeSchedule` tells it when to go away or come out. While away it is not
rendered, photographable, startable or heard, and its brain stops; there is no dive or hide animation. Give it a hint sentence
("On sunny days from mid-morning, look for them basking on the log; on grey days they stay under."), and give its rhythm `Home` so
the schedule never moves it. Detail: [Systems.md](Systems.md) "On the Bank (1.11.0)". **Never give it to a flyer** (1.14: the turkey
vulture popped in near the ground and vanished mid-air): a bird that should not fly in bad weather keeps to its perch instead
(`fairOnlyPeriods` with `foulPlace` Perch and `Habits(rainPlace: Perch)`, the hawk's data).

### Giving a species a voice (1.10)

Every species has a voice or a stated reason for silence (the fox, cottontail, raccoon, opossum, black bear, turtle, skunk, snake, muskrat, turkey vulture
and box turtle are silent on purpose: see `VoiceBank`). A **new species should get a voice**:
1. Add **one entry** to `Scripts/Audio/VoiceBank.cs` (`Add("species_id", "one field-guide sentence", V(...))`): its calls as notes (a
   pitch sweep, length, gap and texture, written as birders describe it), then when and how far it is heard (calls per minute,
   dawn/dusk multipliers, rain and after-rain behaviour, range). Follow a similar species' line. Assets leave `voice` disabled; the
   director uses the bank. Ticking **Enabled** on one asset overrides only that species, by hand.
2. The field-guide sentence is added to the species' notes by `SpeciesDefaults`; no other code changes. Existing assets receive it
   by `ApplyHabits` (data version 5).
3. A voice is a **condition, never a script**: it follows the hour, the weather and the animal's own timer. The one allowed
   player-linked sound is an **alarm on the Alert transition** (`alarmChance`, `alarmCooldown`).
4. A species with no honest voice is left silent, and says why in a comment.

**Next candidates, only with a place:** a wood duck would need a marsh (mallards and painted turtles took the existing pond banks and a basking log in 1.11); a green frog chorus now has its evening audio (1.10) and needs only its pond; a pileated woodpecker needs big dead trees in the
grove. Swimming locomotion would be a new system: avoid until a marsh makes it essential.

**Not planned:** predators actively hunting other species, nests and breeding, population dynamics. These are
simulation systems with little photographic payoff (see [Roadmap.md](Roadmap.md), "Not to build").

## Assets: what exists and how to use it

Researched November 2026. **Re-check licences on each listing before buying or importing.**

**CC0 (could be committed):** none found that are realistic, rigged and animated for these species. Generic
placeholder bodies are the committed baseline.

**Paid / royalty-free (import locally, never commit):**
* Raccoon: Asset Store *Raccoon Animated* (~$25, many animations).
  [listing](https://assetstore.unity.com/packages/3d/characters/animals/raccoon-animated-176750);
  *Realistic Raccoons and Red Panda*.
  [listing](https://assetstore.unity.com/packages/3d/characters/animals/realistic-raccoons-and-red-panda-126443)
* Heron: Asset Store *Heron* (low-poly, 13 animations; check licence and style).
  [listing](https://assetstore-fallback.unity.com/packages/3d/characters/animals/birds/heron-298519);
  Blender-rigged grey heron walk/flight models on Superhive (Blender format; check Unity export and licence).
  [walk](https://superhivemarket.com/products/grey-heron-bird-walk-animated-rigged-for-blender/docs)
* Owls: *Low Poly Bird: Predator Pack* (owls, ~$25).
  [listing](https://assetstore-fallback.unity.com/packages/3d/characters/animals/birds/low-poly-bird-predator-pack-204079)
* Broad packs (raccoon, owl, coyote, turkey): *Quirky Series* (stylised; large bundle).
  [listing](https://marketplace.unity.com/packages/3d/characters/animals/quirky-series-209771). Stylised art is fine
  since 1.6 for animals (and, since 1.13, a mixed look is welcome in the environment too, director 2026-11-28); the Quirky Series already supplies the muskrat.
* Budget: *Low Poly Wild Animals Pack (Animated)* includes a raccoon (~$5).
  [listing](https://assetstore-fallback.unity.com/packages/3d/characters/animals/mammals/low-poly-wild-animals-pack-animated-296252)
* Free-to-download but **not CC0** (custom royalty-free licences; fine for a local project, not for this repo):
  a Free3D animated game raccoon. [listing](https://free3d.com/3d-model/animated-game-raccoon-1556.html)

**Recommendation:** keep realism consistent. Buy realistic models species by species, starting with the deer (still
the most-photographed animal), then heron and raccoon (the expansion's anchors). Integrate each with Animal Model
Setup in an afternoon; the species asset, rhythm and habitat stay the same.
