# Roadmap

What to build next, in order, and what not to build. Each step names the document with the detail. Reorder only on
playtest evidence (screenshots). Every item must pass the questions in [Design.md](Design.md): *would this make
the place feel more real?* and *why would a photographer come here?*

## Recommended next milestone: 1.15 "Seen and Heard"

**1.14 "Small Wonders" was an expansion release, made at the director's request ahead of the tuning step** (item 1 below):
the director called the wildlife pass "a major success" and asked for more biodiversity, more for the macro lens, reserve
polish and use of the imported packs, with an order for models: recognisable wildlife, biodiversity, animation quality,
personality, realism ("A recognizable owl is better than no owl"; [Design.md](Design.md) section 6). It added five species
(all tinted stand-ins), fourteen macro subjects, flower drifts, the Nurse Log, the pack footbridge and the cog icon. None of it
is seen. The lead's recommendation for the next release:

1. **A tuning release** from the director's screenshots and ears of 1.13.1 and 1.14: sizes, tints, the footbridge, the Nurse
   Log, the drifts' density, performance (the drifts add about 300,000 triangles). The 1.14.0 changelog entry lists what to
   screenshot.
2. **The cicada's buzz and other small-life sound.** `VoiceDirector` voices only frogs (and since 1.14 the toad) among small
   life; a recipe for the cicada exists in the 1.14 macro report, not in the code.
3. **Real models for the stand-ins**, if the director imports any (a browser job): chipmunk, vulture, oriole, bunting and box
   turtle now join turkey, heron, raccoon, owl, sandpiper, groundhog and opossum.
4. **Water life** (water striders, whirligig beetles, tadpoles) once a still-water surface habitat exists for subjects.
5. **Night worth staying out for** (item 6 of 2.0).

## Then: 2.0 "True to Life"

1.9 made the place respond to the weather; 1.10 gave the animals voices; 1.11 added four bank, log, den and rock species; 1.11.1 found and
fixed the magenta birds (the director confirmed the cardinal and blue jay); 1.12 added insects from the director's packs and depth-tested
sign text; **1.13 added a wild boar and a muskrat, a pause card with settings (Esc), a mixed look in the scenery and new Asset Audit
sections**; **1.14 added five species, fourteen macro subjects, flower drifts, the Nurse Log and the first pack fittings (above).**
**The voices have never been heard**, most of 1.9 to 1.14 is unseen, the turkey still reads as a chicken, and heron, raccoon,
owl, sandpiper and groundhog (a muskrat stand-in at most) are placeholder bodies; the five 1.14 species are tinted stand-ins. 2.0 is about making what exists true to life
before adding more. In order:

0. **Confirm the 1.13.1 fixes.** 1.13.0 compiles and runs on Unity 6000.6.10f1 (director, 28 November 2026: "it is looking great
   though"), with two bugs: tree-sized groundhogs and magenta blobs in the grass that are not animals. 1.13.1 re-measures and corrects
   model sizes and adds a scene-wide material guard. Wanted: a groundhog and a muskrat beside the bike or a sign, whether any magenta is
   left, and the pasted `[WildLens] Material guard (scene)` and `size corrected` Console lines. The state in full:
   [ProjectState.md](ProjectState.md).
0b. **Use what the new audit showed** ([DirectorsPacks.md](DirectorsPacks.md)). **Done in 1.14, unseen:** `BridgeHanging` (MaxiBrut
   BridgesPack) is the look of the footbridges whose span and width suit it (measured from its vertices; the generated deck stays the
   walkable collider), and Layer Lab's cog is on the Settings row. Confirm both from screenshots and the `[WildLens] Footbridge:` and
   `[WildLens] Pause icons:` Console lines. Ask the director for the Forst Conifers URP variant (only Built-in prefabs were seen, and URP rejects them). Ideas, not plans: the
   stone arch carrying the Reserve Road over the creek, a second boat on the pond. The settings-menu pack (CitrioN) is an empty
   folder and is not needed.
1. **Tuning from the screenshots and the director's ears (1.9 to 1.14).** A **tuning release: no new features until it looks
   and sounds right** (set aside once, for 1.14, at the director's request; 1.15 above is that tuning release). First the 1.14 and 1.13 lists (the boar sounder at dawn and dusk, the muskrat on the bank, the Esc card and settings, the Console's
   `[WildLens] Wildlife models` lines, any stylised scenery the kit now accepts), then the 1.11 list (ducks on the bank, the Basking Log with turtles at midday and gone in rain, the Sunken Log, the snake and the skunk, and their colours and sizes), then the 1.10 list (any magenta on the cardinal and jay, the `[WildLens] Wildlife models refreshed` Console
   text, the Asset Audit's "animals as built" table, the three unidentified things from the wide screenshot, the voices by ear,
   F3 inside the shelters). Then the screenshot list in the 1.9.0 changelog (the `[WildLens] Reserve:` and `Small life:` Console lines; the empty screen, prompts,
   controls card and notebook page; a monarch on milkweed; fireflies at a fair dusk; frogs after the shower; songbirds bathing;
   the owl on a snag; Hemlock Ravine from its seat and rim; each hidden place; the re-tinted fox and turkey). Fix sizes,
   facings, the Rock Shelter's crag, the cascade's ledges and any generated model that does not read.
2. **Real models.** 1.10 added eight free animals, and **1.11 gave the duck, turtle, skunk and snake species of their own** (mallard,
   painted turtle, striped skunk, common garter snake: thirty-eight species with the 1.13 boar and muskrat and the five of 1.14, all unseen). The next step after tuning is real models for the **turkey** and
   the placeholders (heron, raccoon, owl, sandpiper, groundhog), a truer opossum, and the 1.14 stand-ins (chipmunk, vulture, oriole,
   bunting, box turtle). Since 1.10 the rule is "free", not
   "CC0": anything free that may be passed on can be committed with credit, and anything free can be imported locally
   ([WildlifeAssetStrategy.md](WildlifeAssetStrategy.md)). **The search is finished** (opengameart.org and quaternius.com answer;
   poly.pizza wants a browser check, kenney.nl refuses, Quaternius' downloads are on Google Drive), so the rest is a browser job for the director. The **upgrade rule** swaps models in on the
   next Rebuild (never replacing a model chosen by hand). A new species gets a voice in `VoiceBank` too.
3. **Sound: written in 1.10, awaiting ears.** 27 of 38 species (the mallard joined in 1.11, the boar in 1.13, the chipmunk, oriole and bunting in 1.14), frogs, the toad (1.14), bees and crickets, from the animals themselves, driven by the
   same natural conditions as the habits. What remains is tuning by ear (loudness, frequency, any call that sounds wrong), (the volume is a setting on the Esc card since 1.13), a quieter cricket bed under a roof, and the species still silent on purpose.
4. **More relief.** Late carving is proven (1.9): a taller ridge companion and a deeper valley (the world is 900 m with about 26
   to 30 m of relief and a mean slope of about 4°), then the remaining hidden places (fern valley, observation ledge,
   creek-side hollow) and the wetland boardwalk with a second blind ([ReserveExpansion.md](ReserveExpansion.md)). Prototype and
   measure outside Unity first; carve in the late geography step.
5. **Trees.** Prove the Environment Kit's SpeedTree route in Unity ([EnvironmentMigration.md](EnvironmentMigration.md) §5):
   still the largest visual weakness.
6. **Night.** A night sky, and the fireflies, owls and treefrogs worth staying out for. **A game night lasts about 11 real
   seconds, so night voices are in practice heard at dusk:** decide first whether nights should be playable.
7. **The journal.** Decide whether unseen species should stop appearing as "???" rows with "Species X of N" (it sits
   uneasily with "no checklists"; the Field notebook page already shows only what was found).

## Next, after 2.0, in order

1. **Prove the Environment Kit in Unity** if not done in 2.0 ([EnvironmentMigration.md](EnvironmentMigration.md) §5). Import
   Unity's free *Terrain URP Demo Scene* / *Terrain Sample Asset Pack*, scan, rebuild, send comparison captures; tune
   `treeScale`, grass densities and role assignments.
2. **Macro, the rest** ([Systems.md](Systems.md), Macro). 1.9 generated 26 models so every subject appears without packs (43 since
   1.14); ~~more plants and fungi (trillium, goldenrod, bracket fungus, a fairy ring)~~ done in 1.14, unseen (with a cardinal flower
   and ten small animals; [Systems.md](Systems.md) "Small Wonders (1.14.0)"). What remains: dragonfly perches that read, sound for
   the cicada, water life on a still-water surface, and a check that movement never breaks "standing still lets it settle".
3. **Playtest-driven tuning of 1.0–1.10.** Road routing and grading, ride comfort, each destination at each time of day,
   schedules and weather habits being learnable, animals' awareness with new models (silhouettes change what is "visible").
4. **Props worth looking at** ([VisualRoadmap.md](VisualRoadmap.md)). Bevelled posts, a shingled roof for the Reserve
   Board, a timber blind; lit sign lettering (TextMeshPro with a free, redistributable font, if one fits).
5. **Bike looks** ([TrailBike.md](TrailBike.md)). Shaped fender and tank, real wheels, a dusk headlight. Never speed.
6. **Wet weather.** Wet surfaces and puddles in rain, and **rain that stops under tree canopy** (1.10 stops it at three roofs: the
   blind, the Reserve Board and the Rock Shelter; canopy needs data the game does not have at runtime).
7. **Expansion species, one at a time** ([WildlifeExpansion.md](WildlifeExpansion.md); candidates and places in
   [WildlifeCampaign.md](WildlifeCampaign.md) §2). Goose, woodpecker, dove, bat, beaver (the duck, turtle, skunk and snake arrived in 1.11; the chipmunk and vulture, with an
   oriole, an indigo bunting and a box turtle, in 1.14 as tinted stand-ins), each when the
   audit shows a usable model and the place it would really live exists. The niche, and its weather habit if it has one, comes first.
8. **A hand-authored reserve terrain** shipped as free, redistributable data, so the reserve no longer depends on the user's terrain.

## Not to build

- **No progression, XP, currency, unlocks, missions, quests, achievements, checklists, inventory, crafting, survival,
  combat or hunting.** They turn attention into accumulation. The journal is the only record.
- **No collectibles.** Hidden places are found and named once, never counted, marked or rewarded.
- **No faster or more capable bike** (no boost, upgrades, fuel, damage, stunts). Fix routes and infrastructure.
- **No scripted or triggered wildlife events, spawns on cue, quest markers, compass HUDs or an always-on HUD.** **Natural,
  condition-driven events are wanted since 1.9** (the hour, the weather now, the weather lately, the forecast: the same
  every time, never aimed at the player, counted or rewarded). Rhythms come from the clock, the weather and placement;
  players find animals by learning the place. The screen is empty by default.
- **No predator–prey hunting, breeding or population simulation.** Simulation depth with little photographic payoff.
- **No bigger map without a reason to go to the new part** (destinations, not distance).
- **No scenery that does not fit the place.** Since 1.13 a mixed look is welcome (director: "i do not mind a mixed look, of stylized and
  realistic, whichever model is better for the situation"): stylised and low-poly scenery is eligible, chosen by habitat fit, grounded on
  the terrain, and whether it reads through the lens. Still out: voxel and pixel art, fantasy or alien-world plants, and plants of the wrong
  biome (palm, cactus, snow, autumn).
- **No files in the repository that may not be passed on**: free Asset Store packs and "personal use" models stay local (since 1.10 CC0 and credited CC-BY files are welcome). Don't adopt HDRP-only environments.
- **No hand-edited scenes.** Everything the player sees is generated; improvements land by rebuilding.
- **No technology for its own sake.** Unity features earn their place only with a visible gain.
