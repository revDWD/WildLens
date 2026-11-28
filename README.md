# WildLens: Willow Creek Nature Reserve

A quiet, first-person wildlife photography game set in a nature reserve. Walk the Meadow Loop or ride the trail bike
along the Reserve Road to a ridge overlook, a reedy pond, an old-growth grove and a meadow blind; learn where and
*when* the deer, foxes, hawks, crows, chickadees, a shy black bear and the rest of its thirty-eight species are; approach without spooking them; and take photographs
worth keeping. The reserve changes from dawn mist to golden hour to dusk, and its wildlife keeps hours and answers the
weather: deer shelter from rain and step out in the first sun, songbirds bathe after it, fireflies rise on fair evenings. Since 1.10
the reserve has **sound**: bird song and a dawn chorus, frogs and crickets at dusk, all made in code and heard from the animal itself.

**New here?** Players: read *Install & run* and *Controls* below. Contributors (people or AI agents): start with
[`AGENTS.md`](AGENTS.md), then [`CONTRIBUTING.md`](CONTRIBUTING.md).

| Document | What's in it |
|---|---|
| [`AGENTS.md`](AGENTS.md) | The index of the project's context: a few lines on each topic and a link to the document that holds it |
| [`CONTRIBUTING.md`](CONTRIBUTING.md) | Setup, the build → playtest loop, compile checks without Unity, release checklist |
| [`CHANGELOG.md`](CHANGELOG.md) | Every release |
| [`Documentation~/Design.md`](Documentation~/Design.md) | Vision, design philosophy, what we deliberately avoid, the wildlife, environment and photography directions, asset strategy |
| [`Documentation~/ProjectState.md`](Documentation~/ProjectState.md) | Where the project stands: newest evidence, what is proven, what is unseen, what is weakest |
| [`Documentation~/Lessons.md`](Documentation~/Lessons.md) | Every mistake that cost a milestone, by theme |
| [`Documentation~/DirectorsPacks.md`](Documentation~/DirectorsPacks.md) | The asset packs in the director's project and what WildLens does with each |
| [`Documentation~/Architecture.md`](Documentation~/Architecture.md) | Packaging, the file map and the key flows through the code |
| [`Documentation~/Systems.md`](Documentation~/Systems.md) | How each system works and where to tune it |
| [`Documentation~/History.md`](Documentation~/History.md) | Every release, why it was made and what it taught |
| [`Documentation~/Roadmap.md`](Documentation~/Roadmap.md) | What to build next, in order, and what not to build |
| [`Documentation~/ReserveExpansion.md`](Documentation~/ReserveExpansion.md) | Reserve design principles and next places |
| [`Documentation~/WildlifeExpansion.md`](Documentation~/WildlifeExpansion.md) | Adding species: the framework, ten planned species, assets |
| [`Documentation~/VisualRoadmap.md`](Documentation~/VisualRoadmap.md) | Art sources, licences, visual weaknesses, Unity 6 notes |
| [`Documentation~/EnvironmentMigration.md`](Documentation~/EnvironmentMigration.md) | Environment audit, free asset list, migration plan, before/after |
| [`Documentation~/WildlifeAssetStrategy.md`](Documentation~/WildlifeAssetStrategy.md) | Animal models: stylised and mixed packs welcome, free sources, Wildlife Pack Setup |
| [`Documentation~/WildlifeCampaign.md`](Documentation~/WildlifeCampaign.md) | The plan, filled in from a real pack audit (1.8): which species to keep, replace and add, small life, the bike, where each animal belongs |
| [`Documentation~/TrailBike.md`](Documentation~/TrailBike.md) | The bike model, free models reviewed, dropping one in, next improvements |

## Install & run

WildLens is a Unity package installed straight from GitHub (Unity 2021.3 LTS or newer, including Unity 6;
Built-in, URP or HDRP; legacy Input Manager or Input System).

1. Install [Git](https://git-scm.com/downloads) if it isn't already installed, then restart Unity Hub. Unity uses
   it to download packages.
2. In Unity, open **Window ▸ Package Manager**, click **+ ▸ Add package from git URL…** and enter
   `https://github.com/revDWD/WildLens.git`
3. Open a scene (ideally one with a Terrain) and choose **WildLens ▸ Build Vertical Slice In Open Scene**.
4. Save the scene and press **Play**. Click the Game view to capture the mouse.

**Updating:** in Package Manager, select WildLens and click **Update**. If no Update button appears, remove the
package and add the URL again. Updates that change the environment (0.4.0, 0.5.0, 0.6.0) need a **rebuild** of the
slice to take effect: **WildLens ▸ Vertical Slice Builder ▸ Rebuild Slice In Open Scene**. Since 0.6.0 an out-of-date
scene says so: a notice when you press Play, a warning in the builder window, and a line in the F3 overlay. Run **WildLens ▸ Capture Comparison Shots** before and after to compare.

The builder puts everything under one root object, **`WildLens Vertical Slice`**, so you can rebuild or remove
it at any time. Painting the ground and shaping the reserve (a pond basin, an overlook hill) change your Terrain's
data, so it is **backed up first** to `Assets/WildLens/Generated/Backup`; rebuilding gives the same shape rather than
digging deeper. If the scene has no Terrain, it creates a 900 m fallback with room for the reserve.
It also disables other enabled scene cameras in favour of the player camera (this is undoable, and you can
turn it off in the settings). Files you can edit (species tuning, builder settings, generated meshes and
materials) are written to your project's `Assets/WildLens/` folder, because the package itself is read-only.

## Controls

| Input | Action |
|---|---|
| WASD / Shift | Walk / sprint |
| **C** | Crouch (toggle; Left Ctrl hold also works in builds) |
| Mouse | Look |
| **Hold RMB** | Camera mode: raise the camera (slower, steadier, viewfinder) |
| Scroll, or E / Q | Zoom 1× / 2× / 4× / 8× / 16×. Zooming while lowered raises the camera; zoom out past 1× to lower it |
| LMB or F (in camera mode) | Take photo |
| J or Tab | Field journal (pauses the world) · W/S to browse · A / D for the Field notebook page |
| **R** | Ride the trail bike (next to it) · park and step off (while riding) |
| W / S · A / D (riding) | Throttle / brake (and slow reverse) · steer |
| **Hold T** | Let time pass (standing still): wait for dawn, golden hour, dusk |
| **H** | Field Guide: Controls (every key on one card) |
| **M** | Macro lens (camera raised, a small subject near) |
| **A / D** (in the journal) | Switch pages: Wildlife and Field notebook |
| F3 / F4 | Camera diagnostics overlay / zoom self-test |
| Esc | Pause & settings (Resume, Controls, Settings, Journal); closes the journal and cards |

**Finding and approaching wildlife:** deer graze in flower meadows, rabbits and foxes stay near brush piles,
squirrels live around big old trees, and hawks perch on dead snags at meadow edges. Raise the camera and hold an
animal in the viewfinder to **identify** it (no photo needed). Then **crouch** and creep closer. When it stops and
stares, freeze until it relaxes. The viewfinder brackets turn green (Good) or gold (Excellent) when the shot is
right.

**Time of day (0.9):** the reserve runs from dawn to dusk (about sixteen minutes of daylight; hold T to let time
pass). Mist lies on the pond at dawn, the ridge glows at golden hour, deer move to the meadows in the morning, bed
down in the woods at midday and come to the water at dusk. The trailhead board says what's happening now and when
each destination is best. Ride the **Reserve Road** between destinations; footpaths are for walking.

**Willow Creek (0.8)** runs from the ridge to the pond; cross it on footbridges, listen for it, and look for deer
drinking where it runs through open ground. Riding into a **pull-off** the HUD offers to park; the walk from there
keeps your engine out of the animals' earshot. In the **Meadow Blind** the HUD shows *HIDDEN*: sit at the window.

**The reserve (0.7):** the trailhead board's map shows four destinations beyond the Meadow Loop: **Ridge Overlook**
(hawks, the widest view), **Cattail Pond** (deer drink at the reed edge), **Old-Growth Grove** (squirrels, a fox) and
the **Wildflower Meadow Blind** (step inside the hide and wildlife can't see you). Fingerposts mark where each reserve
track leaves the loop. The trail bike at the trailhead gets you there; its engine carries, so park short and walk
in. See [`Documentation~/ReserveExpansion.md`](Documentation~/ReserveExpansion.md) for the plan beyond this.

See [`Documentation~/Systems.md`](Documentation~/Systems.md) for how every system works and where to
tune it.

## Architecture

Two assemblies: `Scripts/` (runtime, `WildLens.Runtime`) and `Editor/` (scene builder and tools, `WildLens.Editor`).
The full file map, data flow and build pipeline are in [`Documentation~/Architecture.md`](Documentation~/Architecture.md); per-system detail is in
`Documentation~/Systems.md`. Written into your project (editable): `Assets/WildLens/Data/` (species assets, species
database, builder settings) and `Assets/WildLens/Generated/` (meshes, materials, textures, terrain backups).

### Adding or tuning a species
- Tune behaviour, senses, population, habitat and daily rhythm on the assets in `Assets/WildLens/Data/Species/`.
  Rebuilds don't overwrite them.
- New species need **data, not code**: a Species Definition with a generic placeholder body (`Placeholder Body:
  Generic` + `Body Plan`), a `Daily Rhythm`, optional `Weather Habits` (1.9: where it goes in rain and after it), and habitat hotspots. See
  [`Documentation~/WildlifeExpansion.md`](Documentation~/WildlifeExpansion.md). Tick **Preview expansion species** in
  the builder settings to see the worked examples (Raccoon, Great Blue Heron).
- Real art (1.6): import free animal packs (stylised and mixed styles are fine), then **WildLens ▸ Wildlife Pack Setup ▸
  Scan project ▸ Set up ticked species** matches models to species (with stand-ins such as a wolf for the coyote) and
  makes their prefabs. **WildLens ▸ Animal Model Setup** does one species by hand. See
  [`Documentation~/WildlifeAssetStrategy.md`](Documentation~/WildlifeAssetStrategy.md).
- Not sure what your packs contain? (1.7) **WildLens ▸ Asset Audit Report** lists every model by pack, which reserve
  species it can be, its animations and any shader problems, saves `WildLensAssetAudit.md` in your project folder and
  copies it to the clipboard. It changes nothing. (1.8) Pack models set themselves up with real sizes, looping clips and
  URP-ready material copies; the journal list scrolls.

### Small life for the macro lens (1.7, generated since 1.9)
Press **M** with the camera raised to photograph small subjects at your feet; the journal keeps a **Field notebook** page
(A / D) of what you found, never a total. **47 subjects** (butterflies, a moth, dragonflies and a damselfly, two bees, a firefly,
beetles, an ant, a caterpillar, two spiders, a mantis, a grasshopper, a cicada, three frogs and a toad, three salamanders, a snail,
five fungi, wildflowers, a fern, a moss and a cattail). Since
1.9 **most of them have stylised models that WildLens generates**, so they appear with nothing imported (builder setting
*Generated Small Life*); a model of your own from **WildLens ▸ Macro Subjects From Packs** always wins. They sit where they
would live (flowers, trunks, boulders, the water's edge, logs, the woodland floor) and come out for the conditions: butterflies
and bees in sunshine (more after a shower), dragonflies on warm days, fireflies on fair evenings, frogs after rain and at dusk,
treefrogs on wet nights. Details: [`Documentation~/Systems.md`](Documentation~/Systems.md).

### What's new in 1.14 ("Small Wonders")
- **Five new species** (thirty-eight in all): an **eastern chipmunk** in the Old-Growth Grove, **turkey vultures** soaring over the
  Ridge Overlook on fair middays, a **Baltimore oriole** across Cattail Pond, an **indigo bunting** singing through midday by the
  Meadow Blind, and an **eastern box turtle** out after rain. Each is a tinted stand-in until a model of its own is imported.
- **Fourteen new macro subjects** (forty-seven in all), among them a tiger beetle, a grasshopper, an American toad, a spotted
  salamander, a cicada, a mourning cloak, a garden spider in its web, trillium, goldenrod, cardinal flower, a bracket fungus and a
  fairy ring after rain. **Flower drifts**: dense wildflower patches with butterflies and bees by the pond, the blind and the road.
- **The Nurse Log**, a new hidden place in the deep woods (with *More Hidden Places* on).
- **Your packs:** footbridges that suit it wear your **hanging bridge** (the walkable deck is unchanged; untick *Use Pack
  Footbridge* if it looks wrong), and the pause card's Settings row shows your **cog** icon.
- Update the package, check the Console has no red errors (if it has, send them), then **Rebuild** and run the Asset Audit again.
  Nothing in 1.14 has been seen in Unity yet: screenshots, please (the list is in [`CHANGELOG.md`](CHANGELOG.md)).

### What's new in 1.13.1 (fixes)
- **Groundhogs and muskrats at their true size.** In 1.13.0 they came out as tall as trees. Models are now re-measured and corrected.
- **Stray magenta shapes** in the grass and by the road are replaced with a working material, and the Console names each one.
- Update the package, check the Console has no red errors (if it has, send them), then **Rebuild**. Neither fix has been seen in
  Unity yet: please screenshot a groundhog or muskrat beside the bike or a sign, and paste the Console lines that start
  `[WildLens] Material guard`.

### What's new in 1.13 ("Rooting Around")
- **Two new species** (thirty-three in all): a **wild boar** sounder in the old-growth woods (from your Wild Boar pack; a placeholder
  body without it) and **muskrats** on the banks of Cattail Pond and the Hidden Pond (from the free Quirky Series pack).
- **Press Esc for a pause card** (Resume, Controls, Settings, Journal). Settings: master volume, animal voices, mouse sensitivity,
  invert look, graphics quality, fullscreen and reset; W / S choose, A / D change, Enter toggles. They are remembered between sessions.
- **A mixed look is welcome:** the Environment Kit now accepts stylised and low-poly scenery as well as realistic, choosing the better
  model for the place.
- The **Asset Audit Report** has new sections (every kind of file, bridges, icons and UI art, UI prefabs) so more of your packs show.
- Update the package, check the Console has no red errors (if it has, send them), then **Rebuild** and run the Asset Audit again.
  1.13.0 runs on Unity 6 (your screenshots, November 2026). The boar and the pause card have not been seen yet: screenshots, please.

### What's new in 1.11 ("On the Bank")
- **Four new species** (thirty-one in all): **mallards** on the bank at Cattail Pond and the Hidden Pond, **painted turtles** on a new
  Basking Log, **a striped skunk** at the Old Cabin Ruins from golden hour, and **garter snakes** on the warm rock by the Rock Shelter.
- **Basking**: turtles and snakes come out only in fair weather (turtle 09:30 to 18:30, snake 09:00 to 15:30) and are not there in
  rain, under grey skies or at dusk. Look for them at midday on forecast day 1.
- Ducks stay on dry ground and stop at the water's edge; sit still and they settle. The mallard has a voice (a descending quack).
- Update the package, check the Console has no red errors (if it has, send them), then **Rebuild** and run **WildLens ▸ Asset Audit Report**.
  Nothing in 1.11 has been seen in Unity yet: screenshots, please.

### What's new in 1.10 ("Voices")
- **The animals have voices** (22 of the 27 species; the fox, cottontail, raccoon, opossum and bear stay silent), plus frogs, a
  soft bee buzz and crickets at dusk. A dawn chorus, a burst of song in the first sun after rain, near-silence in rain, an owl
  at dry dusks. Calls come from the animal, sparse and gentle. **Nothing is downloaded: it is all made in code.** Nothing has been
  heard in Unity yet: tell us what is too loud, too frequent or wrong-sounding.
- **Shelter from rain**: under the Meadow Blind, the Reserve Board's roof and the Rock Shelter the rain stops and its sound goes
  quieter and duller. (F3 shows a `shelter` line.)
- **Fixes from your first 1.9 screenshots**: pack birds that rendered magenta, a turkey that was almost black, and a flood of
  animation-event errors. After updating, **Rebuild** (required), then run **WildLens ▸ Asset Audit Report** and paste it.
- Controls are unchanged. (Since 1.13 the volume is a setting on the Esc pause card.)

### What's new in 1.9 ("After the Rain")
- **The wildlife answers the weather** (never scripted): rain, the first sun after it, grey days and fair evenings change where
  animals go. Watch forecast day 3's shower. Three new birds (bluebird, titmouse, waterthrush).
- **A quiet screen**: empty by default, prompts that fade and retire, **H** for the controls card, one notice style.
- **Hemlock Ravine** with a cascade and four more hidden places, found by exploring.
- Nothing new to import. Update the package, then **Rebuild**. Better animal models you add later (a real fox, a real turkey)
  replace the stand-ins by themselves on the next Rebuild.
- If an update will not install, look for **red errors in the Console** first: a pack with old scripts (Living Birds on Unity 6)
  can block every update. See [`CHANGELOG.md`](CHANGELOG.md).

### Using your own scenery assets (Environment Kit, 1.2)
Import free nature packs into your project (Unity's free **Terrain URP Demo Scene** and **Terrain Sample Asset Pack**
are the best start), then **WildLens ▸ Vertical Slice Builder ▸ Scan Project for Nature Assets** and Rebuild. The
kit sorts trees, shrubs, rocks, terrain layers and grass by ecological role, and the builder places each where it
belongs with the colliders and wildlife data gameplay needs. Store assets are never committed to this repository.
Details: [`Documentation~/EnvironmentMigration.md`](Documentation~/EnvironmentMigration.md). (The older **Tree / Bush
/ Rock prefabs** lists in the builder settings still work, and place prefabs at random.)

## Save data
- Journal: `Application.persistentDataPath/WildLens/journal.json`
- Photos (JPG): `Application.persistentDataPath/WildLens/Photos/`
- Reset: **WildLens ▸ Reset Journal Save Data**, or the **Reset Journal** context menu on `WildLensGame` in Play mode.
