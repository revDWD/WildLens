# History and lessons

Every release, why it was made and what it taught. Read this when you want to know *why* something is the way it
is before changing it. The lessons alone, grouped by theme, are in [Lessons.md](Lessons.md); the design they
shaped is in [Design.md](Design.md); where the project stands now is in [ProjectState.md](ProjectState.md).

## Release history and lessons

**0.1.0 Vertical slice.** A trail loop builder, five species, photography and a journal. *Lesson:* the loop
was fun immediately; everything after has been about trust and presentation. Installing as a package (not copying
files) mattered to the user from day one, so do things the proper way.

**0.2.0 Camera & awareness.** A camera mode with raise and zoom steps, shutter feedback, the Calm/Aware/Alert/Fleeing
awareness model, behaviour states and quality classes in place of numeric scores. *Why:* the camera had to feel
like an instrument, and animals had to react to *you*, not to a timer. Numbers were replaced by Poor/Good/Excellent
because a grade you can read beats a score you can't interpret.

**0.3.0 Encounters.** Grading switched to linear frame fill with clear thresholds; crouch; identification by
observation; framing brackets; a 16× step; habitat hotspots; awareness retuned. *Why hotspots:* animals wandering
randomly over a big map meant long empty walks. Hotspots give the player readable places to look, which is also
how real wildlife watching works. *Why awareness tuning:* the first tuning was realistic and miserable. Animals fled
too far and stayed wary. "Approachable realism" (patience always works) made encounters enjoyable.

**0.4.0 Visual quality & first zoom fix.** Zoom did nothing on Unity 6: the Input System reports ±1 per notch, and
the code divided by 120. The fix was to use the wheel direction only. Also added: painted terrain, terrain grass,
lighting, post-processing and the F3 diagnostics. *Lesson:* never trust input magnitudes across backends.

**0.5.0 Zoom you can see, plus scanned art.** The player still saw no zoom. The causes were init order (ZoomLens
cached a null controller in scenes upgraded at runtime) and "preselect while lowered" by design (the UI changed but
the view didn't). The fix: zoom input raises the camera, references resolve lazily, and the FOV is applied late and
re-asserted before rendering. The F4 self-test now *measures* rendered magnification and saves screenshots. *Why
redesigned:* a feature the player can't perceive is broken, whatever the code says. *Then* CC0 scanned art: HDRI
skies with sun alignment, photographed terrain, bark, rocks, ferns and deadwood.

**0.6.0 Presentation pass.** The playtest showed zoom, photography and encounters working, and art as
the weakness. Screenshot critique found the player's scene had **not been rebuilt** since 0.3, so two milestones
of art were invisible. Hence the stale-scene detector. Then: leaf-card trees, grass-coloured terrain, a deer
silhouette fix, photo polish and the animal-model setup tool. Researched free wildlife art: none is both licence-safe
and realistic. *Why visuals became the focus:* once the loop worked, every playtest comment was about how it looked,
and a photography game is judged through a 16× lens.

**0.7.0 The Reserve.** After the rebuild, playtesters found the meadows believable and the world
pleasant to walk through, and asked to **go farther**. So: four destinations with purpose and residents, routed
reserve tracks, a gentle trail bike to cover distance (loud to wildlife, so you still walk the last stretch), and the
trailhead kiosk board as an in-world dashboard. The "black slab" in a screenshot turned out to be the solid
underside of a conifer tier hanging at head height; tiers are now open and higher. *Lesson:* when the world is good
enough that exploring is its own reward, add places, not square metres. *Lesson:* ask what an odd shape in a
screenshot *is* before theorising; usually it's geometry seen from an angle nobody designed for.
*0.7.1:* the first reserve playtest couldn't get into the Meadow Blind: its doorway (0.7 m) was narrower than the
player's capsule (0.7 m + skin). *Lesson:* size every walkable opening against the CharacterController.

**0.8.0 Ecosystem Pass.** The 0.7 playtest confirmed the foundations (zoom, photography, destinations,
kiosk, bike) and said the reserve felt like isolated destinations with too-even density, and the blind didn't work
as a space. So: Willow Creek as the backbone (carved, bridged, alive), density zones, a distinct identity for each
destination, light-touch stewardship, pull-offs that make "ride → stop → observe" natural, residences that put
animals where they'd really be, and a rebuilt blind. *Lessons from 0.7 playtesting:* a destination alone is not a
place; it needs surroundings that lead up to it. A perfect circle (the first pond) reads as man-made instantly.
A "grove" is defined by shade and enclosure, not by three big trees. A space the player must enter needs designing
from the inside: door, floor, sightline, and a message that says what it's for.

**0.9.0 Time of Day.** 0.8 worked: the reserve became enjoyable to simply be in, Willow Creek tied it
together. The reserve was frozen in one moment, so 0.9 gave it a day: periods with distinct light, dawn mist, and
wildlife that keeps hours by placement. Riding exposed a layout problem (every path was a footpath), solved with a
trail hierarchy (Reserve Road + footpaths) rather than a faster bike. Trees got real structure. The reserve got a name
and one sign standard. *Lessons from 0.8 playtesting:* connective tissue (the creek) did more for "realness" than any
destination; density needs to be *felt* along a route, not just measured; the blind worked once designed from inside;
the grove still read as parkland until the canopy actually closed; a perfectly circular feature always reads as
man-made; signs only feel curated when they share one style.

**1.0.0 Field Season**. A consolidation release, no new systems. The Reserve Road became infrastructure
worth riding (wider, smoothed, graded, with sight lines and posts; the bike gained suspension-like smoothing, not
speed). Every destination got a signature detail that says what it's for (telescope and cairn, canoe, Grandmother
Oak, bird feeder). Woodland edges grade through young trees; pines join the firs. The species framework (generic
bodies, data rhythms, water habitat) makes the ecosystem expandable with data. A committed compile check and a
handoff (this file, CONTRIBUTING.md) make the project continuable. *Lessons from 0.9:* the bike exposed every layout
weakness; fixing infrastructure beat tuning vehicles. Time of day multiplied the value of every existing place
without adding one. Players learn patterns only if they're consistent and stated somewhere in-world (the board's
"Now" line, signs' best times).

**1.1.0 More Life.** Ten more species as data on the 1.0 framework (heron, raccoon, turkey, barred owl, groundhog,
cardinal, blue jay, red-winged blackbird, opossum, coyote), each with residents at a destination; small-bird flight
as species data. *Lesson:* the framework held: fifteen species with no new AI.

**1.2.0 Habitat Kit**. Gameplay had outgrown the environment's look, and the brief was to replace as
much generated scenery as possible with free, high-quality assets. *Why a kit, not an import:* every store asset,
free or not, is barred from this public repo, and the scene is rebuilt from code, so assets have to be found in the
user's project and placed by the builder. *Why by ecological role:* a random list of tree prefabs ignores the forest
field, the creek and the grove; roles keep "ecology over geography". Also: two CC0 scanned rock faces as bedrock
outcrops. The compile check was found broken (its project file had never been committed). *Lessons:* Unity's
best free environments (Book of the Dead, Fontainebleau) are HDRP-only; Unity's free *Terrain URP Demo Scene* is the
realistic free source of game-ready trees. Scanned "rock faces" are open shells: measure which way they face before
placing them. Never change the random sequence for users who don't opt in, or every reserve silently changes.

**1.3.0 Trailhead**. The playtest said the reserve was looking good and was now limited by presentation and
readability: the kiosk read like software release notes, signs needed standing next to, the creek was a blue ribbon,
ferns carpeted sunny banks, and distant broadleaf trees looked like acacias. So: a park-style trailhead board (name,
time, conditions, map, destinations), one sign standard with big titles, one short line and pictograms (`SignKit`),
scanned wood on the woodwork, tea-coloured flowing water, sedge banks, rounder crowns. *Lessons:* a sign is read in
two seconds from several metres away, so it gets a title, a number and an icon, and the paragraph goes. Measure text
with the font's own glyph advances instead of guessing board widths. A mirror-smooth water material reflects the sky's
most saturated colour at exactly the angle players look at a creek. Add visual detail from a separate random source,
or every tree after it moves. Players asked for wildlife already added in 1.1: say what's already there before
building more.

**1.4.0 Changing Skies**. The 1.3 playtest liked the reserve a lot (biodiversity, the road, the
trailhead, the ridge) and reported two things: sign lettering missing or unreadable, and that **elevation made the
place**. The lettering was there but mirrored: `SignKit` placed left-aligned text on the reader's right, off the board
(a sign's front faces +Z, so its reader's right is its -X; centred labels before 1.3 hid the convention). Fixed with a
reader-space convention and a probe (`SignCheck`) that measures lettering against boards after every build. The
fallback terrain had 7 m of relief and a 2.6° mean slope, so landforms v2 (prototyped and measured in Python first) gives a
lowland-to-upland reserve with ridges, valleys and shelves, regenerated every build. Weather arrived as a learnable
four-day forecast (overcast sky, rain, wildlife sheltering). The Creek Ford gave the creek its own place and its own
species (kingfisher, sandpiper). *Lessons:* a coordinate convention used in one direction only (centred text) can hide
for releases; probe output beats confidence in code you can't run. Prototype terrain numerically before shipping it.
The noise "forest field" is not the forest: paint and plant from where trees actually stand. Weather must be a
rhythm, not dice, or players can't plan around it. *What worked from the biodiversity expansion:* species justified
by places (pond, grove, riffle), data-only bodies, residents that stay home to make a place reliable.

**1.5.0 Falls & Field Notes**. The 1.4 playtest loved the skies, the elevation and the weather, and
reported floating signs. So: a grounding pass for every post and leg; Willow Falls, made by concentrating the creek's
own fall (from the new landforms) into one lip with a ravine below, and tied to the weather (spate after rain); hidden
places (overlook, fern glade, creek alcove) found and named once, never counted; groundwork for macro photography
(a lens mode, a data type for small subjects, close-range grading, a field notebook, two real plant scans); a Trail
125-style bike with visible suspension and better parking; the pond's reflections following the sky; and a wildlife
asset strategy. *Lessons:* a destination built from what the world already does (the creek's fall, the weather) beats
one dropped in. Placing from a single point is a slope bug waiting to happen: ground supports per footprint. A
realtime probe rendered once is a photograph of the wrong sky. Keep new photography modes beside the old ones
(macro sits next to the telephoto pipeline, not inside it). Animal style is a direction decision, not an asset drop:
present the routes, don't impose one.

**Cross-cutting lessons**
- When the player says something doesn't work, believe them and **build a probe** before theorising.
- Make invisible state visible: stale scenes, ignored inputs and FOV overrides each cost a milestone before they
  were surfaced.
- Primitive placeholders read as toys next to photographic surroundings; mixing fidelity levels is worse than
  either alone.
- Keep package size in mind: `Art~` ships to every user. Use 2k skies and ground, and drop unused files.

**1.6.0 Trailhead & Wildlife Packs**. The 1.5 playtest found signs readable at last, and four things:
the trailhead was a cluster of separate signs and posts, secondary sign text was too small (interpretive panels had
long lines fitted down to 3.5 cm capitals), a log seat floated at the ford, and the animals were still the weakest
thing in every photograph. The director then changed the wildlife direction: **stylised and mixed free assets are
welcome**; silhouettes, animation and variety matter more than realism. So: one three-sided Reserve Board under a
single roof (live board; etiquette; the road and register) with the bike in a bay beside it; larger sign lines,
pictograms, panels and board text; log seats bedded on slopes; and Wildlife Pack Setup, which matches any free
animal packs to all eighteen species with stand-ins and per-species tints. AGENTS.md became a navigation guide, with
history, architecture and roadmap in their own documents. *Lessons:* consolidation beats addition at an entrance:
four signs said less than one. Text that has to be fitted down to fit is a text problem, not a size problem: shorten
the words. A style rule that made sense for scenery ("don't mix fidelities") was blocking the biggest improvement
available for animals; check whether a rule's reason still applies to every place it's used.

**1.7.0 Field Audit & Small Life**. 1.6.1 shipped two animals and a way to fill the rest from free packs, but the
director had imported animal, nature and vehicle packs into the Unity project and nobody working on the code could see
them: they live only in that project and may never be committed. So 1.7 starts with a probe: **WildLens ▸ Asset Audit
Report** lists what is there, which reserve species each model can be, its clips and its shader problems, and puts it on the
clipboard to paste into the chat. The matching was widened and made deterministic (more stand-ins, the closer look-alike
first, names held for future species never used as stand-ins, ties broken by path), and clip names are read word by word
so "Threat" is no longer "eat" and death clips are ignored. The macro lens grew its second round, first step: twelve
small-life subjects (butterfly, moth, dragonfly, bee, beetle, mantis, frog, newt, snail, firefly, mushroom, daisy) as
data, found in the user's packs, placed in their habitats on their own random sequences, with simple movement and
hours and weather ("after rain" is three game hours). Nothing is faked: no model, no subject. The director also wrote
`WildlifeCampaign.md`, the plan the audit's answers will fill in. No new animal species were added: they wait for the
audit. *Lessons:* **the packs were in the user's project, not the repository. When you cannot see the thing, build the
probe that reports it (the Asset Audit) instead of guessing an inventory.** Name matching that is too loose is as
harmful as too tight: "Foxglove" is not a fox, "Threat" is not "eat", and a woodpecker is not a cardinal. Give every
placement its own seeded random source so adding one subject moves nothing else, and never use `string.GetHashCode` for a
seed (it differs between machines). None of this has run in Unity yet.

**1.8.0 New Neighbours**. The director imported animal, bird, bear, mushroom, tree and motorcycle packs, ran the
1.7 Asset Audit and pasted it: the first report from inside Unity. It proved the automatic setup worked (the deer from
ithappy, the chicken as the turkey, the shipped wolf and eagle), and showed what else the packs held (seven Living Birds,
a stylised bear, eleven mushrooms, eighteen motorcycle models) and what was wrong. Built-in-shader models would be pink in
URP, so the factory now makes converted copies of the materials. A pack with scripts reloaded Unity's scripts and the
queued set-up was lost, so the watcher keeps its state across reloads. The wrong clips were chosen (a bear's jump as its
walk, fly-left as fly, pecking as idle), so clip choice now prefers plain names and earlier keywords. Pack scripts stayed on
the models, so they are stripped. Bird sizes were two to five times too big because sizes came from proportions, so there is
now a table of real sizes (and the old auto-built models are refreshed once, from the same models). Pack clips did not
loop, so the factory loops copies. The journal showed only about eight species rows, so it scrolls. Six species a place had
been waiting for were added: crow and robin (trailhead), chickadee (Fern Glade, grove), goldfinch (the blind), song
sparrow (pond brush, Creek Alcove) and one black bear (deep woods). Mushrooms from SinuousShrooms are the first small life
(up to six variants, sizes varied, two to a log). *Lessons:* **the audit paid for itself: it showed real clip names,
shaders and sizes, and each one broke an assumption.** A review by someone who did not write the code caught the 0.67 m
songbirds; the author had checked that things compiled, not that the numbers were true. Give every species a real size
from a real measurement. Add new species on their own random streams, so a build moves nothing else. A factory that
improves must be able to refresh what it made before, without touching what a person tuned. None of 1.8 has run in Unity
yet; its first test is the user's screenshots.

**1.9.0 After the Rain**. The 1.8 playtest was the first full run of the pack pipeline in Unity, and the director
called it a major success: "the reserve immediately feels more alive". Two notes: the fox reads like a dog (it is a tinted
dog model) and the turkey like a chicken. It also cost a round: the Living Birds pack's `scripts` and `demo` folders do not
compile on Unity 6, and compile errors **block every package update** until the folders are deleted (WildLens needs only the
models and clips). 1.9 answers the success by making the place answer the weather. **Natural events** came first: the big animals
now go where the hour and the weather would send them (deer under the trees in rain and out in the first sun, songbirds bathing
after the shower, the hawk soaring only in fair weather, the owl on a snag at a dry dusk, crows roosting at the trailhead),
as data on each species and decided by pure rules from the four-day forecast; nothing is triggered by the player. A stagger
stops a flock moving on one frame. Three birds for the new places followed (bluebird, titmouse, waterthrush). An **upgrade
rule** lets a truer model replace an automatically chosen stand-in when it is imported. **Small life** stopped needing packs:
26 generated stylised models and 29 subjects that come out for sun, sun after rain, warm hours, fair evenings, wet nights.
The **screen** was emptied (a faint dot; prompts that retire; a controls card on H; one notice style; a journal notebook
page). The **reserve** gained geography instead of size: Hemlock Ravine with its tributary and cascade, and four more hidden
places (seven in all), carved late so nothing built earlier moved. *Lessons:* **a mesh built in world coordinates under a moved parent is drawn far away, and nobody notices what they cannot see**: Willow Falls' falling water (since 1.5) and the Cattail Pond's lily pads were misplaced for four releases, so ask for a screenshot of each new thing, not just of the place. **An independent review before release paid
off again** (it found a viewfinder row under the brackets, wings that were one-sided, two memories of the rain, and
subjects that could not be graded from where the camera can stand), as it did in 1.8. **Carve late and settle**: terrain shaped before the scenery changes
every earlier decision and, through the shared random sequence, every tree after it; measured in a prototype on eight seeds, the
existing paths and destinations changed by 0.00 m. **Events are conditions, never scripts**: the same hour and forecast always
give the same result, and nothing is aimed at the player. **Grade from the arithmetic**: the camera is 1.65 m up (0.95 m
crouched), so ground subjects are never nearer than about a metre, and a tall plant is graded on one part. **Baked colours**
need a factory-version bump to reach models already built. **The build machine cannot reach CC0 model hosts**
(quaternius.com, poly.pizza, opengameart.org, itch.io and kenney.nl are all blocked from it), so it could not find or check models
for the fox, the turkey or the eight placeholder species: sourcing is the director's job, from a shopping list, and the upgrade
rule swaps the files in. If a pasted audit shows an older WildLens version than the one released, ask for the Console's red
lines first. Left honest: nothing of 1.9 has run in Unity, the generated models and the Rock Shelter's crag and the cascade's
ledges are the least proven shapes, rain still falls through roofs, and the journal's Wildlife page still shows "???" rows beside
"no checklists" (a decision for the director).


**1.10.0 Voices**. The director's **first 1.9 screenshots, taken in real Unity** (URP, Unity 6000.6), were the first time
1.9 was seen running. What worked: the viewfinder (data row, brackets, grade word), the keeper print, the generated wildflowers, the
pull-off, the bike, a distant waterfall. What was wrong: the **Northern Cardinal rendered solid magenta** (and every Living Birds bird
used untinted was expected to), the **turkey was almost black at dusk**, and the Console filled with `AnimationEvent 'ResetHopInt' … has
no receiver`. 1.10 answers them and adds what the reserve lacked, **sound**. **Voices** are generated in code (22 species, three
frogs, a bee, crickets), come from the animal itself, follow the same conditions as everything else (dawn chorus, the first sun after
rain, near-silence in rain, the owl at dry dusks, crows at the roost; the one player-linked sound is an alarm at the moment an animal
turns Alert), and are tuned in one file, `VoiceBank`. **Shelter from rain** stops the rain and softens its sound under the blind, the
Reserve Board's eaves and the Rock Shelter. The **material repair** replaces anything URP cannot draw (a structural test of the shader's
passes, empty slots, models already built) and prints what every model has; the audit gained an "animals as built" table.
*Lessons:* **the first real screenshots found in minutes what code reading could not**, the same lesson as 1.8 and 1.9 (magenta
birds, a black turkey, event errors): ask for a screenshot of every new thing the moment it exists. **A shader's name is not evidence**:
a pack's surface shader can be called anything and still carry only built-in passes, so 1.10 asks the shader what it draws, and prints the
answer, because the magenta's true cause could not be proven from code and a probe is better than a guess. **Pack clips call the pack's
scripts**: animation events survive when the scripts are stripped, so `fireEvents` is off. **A tint replaces a material's colour and
multiplies its texture**, so a "dark bronze" on a textured model came out black: tints on textured materials are now lifted. **The licence
rule was relaxed, and why:** the director decided "assets no longer need to be CC0, just free". CC0 only had kept out good free models
(CC-BY ones with the author credited) while the build machine could not reach model sites anyway; free and redistributable is enough to
commit with credit, and Asset Store packs and personal-use models still cannot be committed because their licences forbid passing files
on. The build environment's allowlist now includes opengameart.org, quaternius.com, poly.pizza and kenney.nl, and a model search was started; it
finished later the same day and eight free models were added to 1.10 (see the changelog's "New models"). **Sound was verified by spectrogram only**: a harness outside Unity rendered every call
and checked its pitch contour against how birders describe it (convincing for cardinal, chickadee, waterthrush, owl, coyote, goldfinch,
treefrog, leopard frog, hawk, kingfisher and crickets; the timbre is only plausible for jay, crow, heron, turkey, squirrel, deer,
blackbird, sparrow and bluebird), which says nothing about loudness or taste: the director's ears decide. **Night lasts about 11 real
seconds**, so night voices are in practice heard at dusk, and any "night" feature must first decide whether nights should be playable.
Left honest: nothing in 1.10 has been heard or run in Unity; the magenta cause is unproven; a tan block on a rock by a viewing platform,
a purple speck on distant rocks and low-poly-looking trees in one wide screenshot are unidentified; rain still falls under tree canopy;
the fox and the turkey are still stand-ins and eight species are still placeholders; the journal's "???" rows are still a decision for
the director.

**1.10.1 A compile error on Unity 6000.6.** 1.10.0 did not compile on the director's Unity 6000.6: the Asset Audit read an object's
instance ID through `objectReferenceInstanceIDValue`, which Unity 6 turned into an error. The compile check builds against 2021
libraries and could not see it, and one error stops the whole package from compiling, so the update "did nothing". The director
reported it and a hotfix was released within the hour (the value is now read by reflection, which works on every version). *Lesson:* an
API that newer Unity turns into an error is invisible to the compile check. Before a release, grep new code for instance-ID APIs
(`objectReferenceInstanceIDValue`, `GetInstanceID`, `InstanceIDToObject`), reach version-dependent members by reflection, and when an update
does nothing, **ask for the Console's red lines first** (the same lesson as the Living Birds scripts in 1.8). It is not yet confirmed that
1.10.1 compiles for the director.

**1.11.0 On the Bank**. Four free models (a duck, a turtle, a skunk and a snake) had shipped with 1.10 and waited. 1.11 gives each
a species and a place it would really live: **mallards** on the dry banks of Cattail Pond and the Hidden Pond, **painted turtles** beside a
new Basking Log and at the Hidden Pond's Sunken Log, **one striped skunk** denned at the Old Cabin Ruins, and **garter snakes** on the warm
rock by the Rock Shelter (each with a fallback place if the hidden places are off). Thirty-one species. With them came a new natural event,
**basking**: turtles and snakes are out only in fair weather and otherwise simply not there (`awayUnlessFair`, `fairFromHour`, one small
component, `AnimalRetreat`), because a turtle's day is its weather and a dive animation would have been a system for one species. The
independent review caught what reading code does not: homes chosen "a metre beyond the shore" that were in the water (the pond's real
waterline wanders about a metre from the circle the builder uses, so spots are found by stepping outward until the ground is dry), a Sunken
Log that lay along the shore instead of reaching in from it, a cornered duck that was frightened again every few frames, and five over-broad
"never" words that would have blocked real animals in other packs (they were made per-species). *Lessons:* **a new species can quietly move
every old one** (a shared counter or random stream): the four use late-stream counters so nothing that was already there changed;
**decide what "absent" means before building it** (not rendered, not photographable, not startled, not heard, brain stopped, never because
of the player). Left honest: nothing in 1.11 has run in Unity; the turtle is a generic tortoise shape in its own colours, the snake and skunk
rely on textures inside their model files, the duck has no run or look clip, the skunk walks through the cabin's low walls, and the 1.10
checks (magenta birds, voices, the new fox, rabbit and squirrel, the three unidentified things) are still waiting for the director.

**1.11.1 to 1.12.1** (the magenta fix, insects, sign text). The director's Asset Audit showed why five birds stayed magenta through three
releases: they pointed at a material file that no longer existed, and every rebuild traced them to the wrong source and skipped them. Rebuilds
now start from the real source, a damaged model is always rebuilt, and `MaterialGuard` repairs one at runtime. 1.12 brought insects from the
BugPack and Patchmesh packs the second audit had listed. 1.12.1 fixed sign lettering that showed through boards (Unity's default text
material ignores depth). *Lessons:* **never let a step skip a damaged thing silently**; and the audit, not guessing, said which packs existed.

**1.13.0 Rooting Around**. A **wild boar** and a **muskrat** (thirty-three species), a **pause card with settings** on Esc, and a change
of mind. The director, looking at stylised tree packs the Environment Kit had pulled in: "keep them, i do not mind a mixed look, of stylized and
realistic, whichever model is better for the situation." The rule "don't mix fidelities" had already proved wrong for animals (1.6); now it was
wrong for scenery too, so the Kit rejects by place and by what URP can draw, never by style, and ranks by pipeline folder, size, prefab and LODs.
Pack handling grew the same way (pipeline folder first, heavy models last, LOD prefabs flattened, fur shells removed rather than turned solid).
The settings card is built into WildLens, not from the director's settings-menu pack: a package cannot depend on a store pack's code. The
director's bridge, icon and menu packs were **not visible** in the last audit, so bridges and icons are unused and the audit gained sections
for every kind of file. *Lessons:* **ask for the audit before assuming a pack is imported** (and before building on it); **a rule must be
re-asked when the director's taste says otherwise**; and a third late stream keeps older animals in place. Left honest: nothing in 1.13 has
run in Unity.

**1.13.1 Rooting Around, fixes and a compendium**. The director's first 1.13.0 screenshots and Asset Audit (Unity 6000.6.10f1, URP):
1.13.0 compiles and runs, "it is looking great though", the mixed look reads well. Two bugs: **"the groundhogs are huge!"** (the tinted Quirky
Muskrat, an LODGroup prefab, stood taller than the conifers) and **magenta blobs** in the grass and on the road verge that were not animals
(the audit showed 29 species prefabs with no undrawable material). 1.13.1 re-measures built models from the skinned vertices and corrects them, and
adds a scene-wide material guard that replaces magenta materials and names them in the Console. Neither root cause is proven. The audit's new
sections finally showed the director's bridge, icon and menu packs: one usable footbridge, two usable icons of fifteen, and a settings-menu
folder with no files in it ([DirectorsPacks.md](DirectorsPacks.md)). At the director's request AGENTS.md became a **compendium**: a short index
that links to the document holding each topic, with its detail moved to [Design.md](Design.md), [ProjectState.md](ProjectState.md),
[Lessons.md](Lessons.md), [DirectorsPacks.md](DirectorsPacks.md), [Architecture.md](Architecture.md) and
[CONTRIBUTING.md](../CONTRIBUTING.md). *Lessons:* **a model measured wrongly comes out giant: re-measure the finished model by an independent
method and compare with the real size**; **magenta that is not an animal: guard and name every material in the scene, not only the animals'**;
**an icon pack is not automatically usable** (most "casual" icons are coins, trophies and quests, which the design excludes). Left honest:
nothing in 1.13.1 has run in Unity.

**1.14.0 Small Wonders** (current). No new screenshots arrived after 1.13.1; a request did. The director called the wildlife pass "a
major success" and asked for more biodiversity (insects, birds, amphibians, small wildlife), more reasons to use the macro lens, reserve
polish and use of the imported packs, with an order for models: recognisable wildlife, biodiversity, animation quality, personality,
realism ("A recognizable owl is better than no owl"). That set aside, for one release, the roadmap's "no new features until it looks and
sounds right"; the tuning list stays open. Five species (chipmunk, turkey vulture, Baltimore oriole, indigo bunting, box turtle;
thirty-eight in all), every one a tinted stand-in on a model the project already had; fourteen macro subjects with generated models
(forty-seven); flower drifts; the **Nurse Log**, an eighth hidden place; and the first uses of the director's packs: the hanging bridge
as the look of the footbridges whose span and width suit it (the generated deck stays the walkable one) and the cog on the pause card.
Five implementation agents on disjoint files and two independent reviewers. The reviewers caught: the vulture popping in near the ground
and vanishing mid-air (it had been given the ground baskers' "away unless fair"); a rhythm argument out of order; the Nurse Log deleting
older rocks and logs, which would have moved older fungi and moss; insects hanging inside the goldenrod plume and floating over trillium
and beside violets; salamanders 2 m from "their" log; a tiger beetle whose Good threshold sat under the analyzer's speck floor; the
footbridge scaled by its overall width instead of its planks; the grounding pass able to stretch a pack bridge's "Post"; a pack conk posed
as a fin; "locust" matching locust trees; drifts too sparse; a second chipmunk able to spawn inside the log. New this release: the small-life
models were rendered outside Unity with a throwaway software rasteriser and judged from a contact sheet. *Lessons:* **an "absent" habit
built for ground animals must not be given to a flyer**; **deleting scenery is as dangerous to "keep everything in place" as adding it:
any list a later step draws from must not shrink**; **a sit point on a composite model must be a surface, not a box centre**; **scale a
pack model by the part people use (the planks), not its bounds**. Left honest: nothing in 1.14 has run in Unity, the 1.13.1 fixes are
unconfirmed, and the voices are unheard.
