# Project state

Where WildLens stands today: what has been seen working in Unity, what is written and unseen, what is broken, and what
is weakest. Honest by rule. **Update this file at every release** (it replaces the old "current state" section of
[AGENTS.md](../AGENTS.md)). What to build next is in [Roadmap.md](Roadmap.md); per-system detail in
[Systems.md](Systems.md); every release in [CHANGELOG.md](../CHANGELOG.md).

**Version: 1.14.0 "Small Wonders"** (an expansion release, unseen). Scene format `WildLensVersion.Environment` 28.
Thirty-eight species, 27 with voices, 47 macro subjects, eight hidden places.

## 1. Newest evidence (28 November 2026)

**No new evidence arrived with 1.14.** The newest is still the director's screenshots and Asset Audit on **WildLens 1.13.0,
Unity 6000.6.10f1, URP**, below; nothing of 1.13.1 or 1.14 has been seen. What arrived instead was a request: the director
called the wildlife pass "a major success" and asked for more biodiversity (insects, birds, amphibians, small wildlife),
more reasons to use the macro lens, reserve polish and use of the imported packs, with an asset philosophy in order:
**recognisable wildlife, biodiversity, animation quality, personality, realism** ("A recognizable owl is better than no
owl"). 1.14 answers that request ahead of the tuning step; the tuning list is still open.

**1.13.0 compiles and runs on Unity 6.** The director: "it is looking great though". Seen working: the keeper print
card, the viewfinder with its grade word, the Reserve Road, stylised conifers mixed with other trees, the groundhog
model present and looking animated, a gray squirrel.

**Two bugs, both addressed in 1.13.1 and not yet confirmed:**
- **"The groundhogs are huge!"** The groundhog stands taller than the conifers. It is a tinted Quirky Series Muskrat,
  built from `Quirky Series Ultimate/FREE/Prefabs/Muskrat.prefab`, an LODGroup prefab. The muskrat is very probably the
  same. 1.13.1 re-measures built models from the skinned vertices and corrects the size (`AnimalPrefabFactory.FactoryVersion`
  7, so every auto-built model rebuilds once). The root cause is not proven.
- **Magenta blobs** scattered in the grass and along the road verge, from specks to rabbit size. **Not the animals**
  (audit: 29 species prefabs, 41 material slots, 0 undrawable). The cause is not proven: small life from packs,
  particles or kit ground cover are the suspects. 1.13.1 adds a scene-wide material guard that replaces such materials
  and **names them in the Console** (`[WildLens] Material guard (scene)`), so the next Console paste should say what
  they were.

**Audit facts:**
- 29 of 33 species have built models: 18 real models, 11 stand-ins. 4 placeholders: heron, raccoon, owl, sandpiper.
- The boar is built from `Wild Boar/Prefabs/URP/Mobile/Wild_Boar.prefab` at 1.30 m.
- The muskrat and the groundhog are both built from the Quirky Muskrat.
- The skunk and snake textures are bound. The mushroom uses its cap texture.
- The Quirky Gecko serves as the red-spotted newt in the macro pipeline.
- The packs in the project, and what WildLens does with each: [DirectorsPacks.md](DirectorsPacks.md).

## 2. Proven in Unity

From the 1.7 audit, the 1.8 playtest ("a major success"), the 1.9 screenshots in URP on Unity 6000.6, screenshots after
1.11.1 and 1.12.1, and the 1.13.0 screenshots above:

- The automatic pack pipeline and the pack animals; the approach-and-photograph loop; camera feel; legible grading; the
  viewfinder and keeper print.
- The generated wildflowers; the bike; the distant waterfall; named places with real elevation; the day cycle and
  forecast; Willow Creek; hidden places; the Reserve Road and footpaths; one sign standard and the Reserve Board.
- **The magenta birds are fixed for the cardinal and blue jay** (director, 1.12.1 screenshots). 1.11.1 found the cause:
  five birds pointed at a deleted material and every rebuild skipped them. Models with a missing or undrawable material
  are now always rebuilt, and `MaterialGuard` repairs one at runtime.
- **1.13.0 compiles and runs on Unity 6000.6.10f1**, with the mixed look (stylised conifers among other trees).

## 3. Written and not yet seen, by release

Each compiles in five configurations. Detail in [CHANGELOG.md](../CHANGELOG.md) and [Systems.md](Systems.md).

- **1.14.0 "Small Wonders":** five species, all **tinted stand-ins** (eastern chipmunk on the gray squirrel's model,
  turkey vulture on the shipped eagle, Baltimore oriole on the Living Birds robin, indigo bunting on its sparrow, eastern
  box turtle on the shipped turtle), nine residences on a third late-stream set; **fourteen macro subjects** with
  generated models (tiger beetle, grasshopper, American toad with a trill, spotted salamander, cicada, mourning cloak,
  spring azure, green darner, trillium, goldenrod, artist's conk, fairy ring, cardinal flower, yellow garden spider);
  **flower drifts** (up to three); **the Nurse Log**, an eighth hidden place; the **hanging footbridge** from the
  director's BridgesPack on the spans that suit it (look only: the generated deck stays the walkable one) and the
  **cog icon** on the pause card's Settings row; an audit section "Pack fittings (1.14)". All unseen, unheard. The
  models were judged only from a contact sheet rendered outside Unity.
- **1.13.1:** the size correction and the scene-wide material guard. Unseen.
- **1.13.0:** two species: the **wild boar** (a sounder of 2 to 3 in the deep woods, away from the bear; built, per the
  audit, but not yet seen in a screenshot) and the **common muskrat** (Cattail Pond and the Hidden Pond; silent; also a
  tinted stand-in for the groundhog; seen giant as the groundhog). The **pause card and settings** (Esc: Resume,
  Controls, Settings, Journal; volume, voices, sensitivity, invert, quality, fullscreen, reset; saved): unseen. **A mixed
  look** (the Environment Kit accepts stylised scenery and ranks by pipeline folder, size, prefab, LODs): seen once, in
  the conifers. Pack handling (pipeline folder first, heavy models last, LOD prefabs flattened, fur shells removed, a
  pack model may replace a shipped stopgap). New **Asset Audit** sections (pack inventory, bridges, icons and UI art, UI
  prefabs): they worked, and produced [DirectorsPacks.md](DirectorsPacks.md).
- **1.12.0 and 1.12.1:** insects from the BugPack and Patchmesh packs, three new subjects (ant, cabbageworm, wolf
  spider), 33 subjects in all; skunk and snake textures as files (bound, per the audit); **sign lettering on a
  depth-tested material** (`Shaders/WildLensSignText.shader`) so it no longer shows through boards.
- **1.11.x:** four species (mallard, painted turtle, striped skunk, garter snake), **basking** (turtles and snakes out
  only in fair weather, `AnimalRetreat`), `maxStepDown` for bank dwellers; tints for the rabbit, fox, squirrel and turtle.
- **1.10:** eight free animal models, **voices** (`VoiceBank`, judged only from spectrograms), **rain shelter** at three
  roofs, the material repair.
- **1.9:** weather habits, 26 generated small-life models, the quieter screen, Hemlock Ravine and four hidden places.

## 4. Weakest, in order

1. **Sizes and magenta (1.13.0 bugs).** See section 1. Until the director confirms 1.13.1, treat both as open.
2. **Placeholder bodies:** heron, raccoon, owl and sandpiper; the **groundhog** has only a tinted muskrat stand-in (when
   the Quirky pack is present); the **turkey is still a tinted chicken** and the opossum a stand-in rat. **The five 1.14
   species are tinted stand-ins too** (the oriole on a one-material robin has no black hood; the bunting may read dull;
   the vulture is an eagle shape). The model search
   is finished: no free, redistributable model was found for the rest on the hosts the build machine can reach
   (poly.pizza asks for a browser check, kenney.nl refuses, Quaternius' downloads sit on Google Drive). It is a **browser
   job for the director**, and the upgrade rule swaps a better model in. See [WildlifeCampaign.md](WildlifeCampaign.md).
3. **Voices are unheard by anyone** (spectrograms only; the boar's grunt is the newest). Ask for ears.
4. **Unseen:** the boar and muskrat at their right size (facing, colour), the snake and skunk in a screenshot, the pause
   card at real screen sizes, the generated small life beyond the wildflowers, Willow Falls' curtain, the Rock Shelter's
   crag and the cascade's ledges. From 1.14: whether feet meet the pack footbridge's measured plank surface; the Nurse
   Log's generated moss and soil textures and its ends on the ground; the garden spider's 0.6 mm web strands (they may
   shimmer beyond 2 m); the fairy ring's bare circle, which stays on dry days. **If anything is pink, read the audit's "animals as built" table and the Console's
   `materials:` and `Material guard` lines first.**
5. **Three unidentified things from one wide screenshot (open):** a tan flat block on a rock by a viewing platform; a
   purple speck on distant rocks; trees that read as low-poly (the mixed-look decision now makes such trees acceptable).
   Ask for close-ups and the `[WildLens] Environment Kit` Console line.
6. **Trees** read as lollipops at distance (leaf cards, no LODs or billboards); the Kit's SpeedTree route was never
   confirmed. Grass is flat billboards unless the kit supplies mesh grass. Props are boxes; sign text is unlit TextMesh.
   See [EnvironmentMigration.md](EnvironmentMigration.md) and [VisualRoadmap.md](VisualRoadmap.md).
7. **Sky and water:** three HDRIs re-tinted, no night sky, no moving clouds; rain falls under tree canopy (three roofs
   stop it); no refraction or foam. A game night lasts about 11 real seconds, so night voices are heard at dusk.
8. **The journal's Wildlife page lists unseen species as "???" rows,** which sits uneasily with "no checklists"
   ([Design.md](Design.md) section 4): a decision for the director, still open.
9. **Untested at scale on low-end hardware** (about 450 generated small-life instances since 1.14, the drifts adding
   about 300,000 shadowless, static triangles; 38 species; ten pooled voices). Watch the frame rate.
10. **The authors of 0.7 to 1.14 never ran Unity.** Everything visual was verified only through screenshots, sound only
    through spectrograms. Expect tuning.

## 5. Next steps

In order. The full plan is [Roadmap.md](Roadmap.md) (2.0 "True to Life").

1. **Confirm the 1.13.1 fixes:** a groundhog and a muskrat beside something of known size; whether any magenta is left;
   the pasted `[WildLens] Material guard (scene)` line and any `size corrected` lines.
2. **See 1.14:** the Console lines `[WildLens] Wildlife models`, `Small life:`, `Reserve:`, `Footbridge:` and `Pause
   icons:`, and the screenshot list in the 1.14.0 changelog entry (the five species, the drifts, the new subjects, the
   Nurse Log, a creek footbridge side-on and ridden across, the Esc card).
3. **The 1.13.0 list still open:** the boar sounder, the Esc pause card and its settings page.
4. **The hanging footbridge** (MaxiBrut BridgesPack's `BridgeHanging`): **written in 1.14, unseen.** The generated deck
   stays the walkable collider; the pack model is the look on spans that suit it. Confirm feet meet its planks and its
   ends meet the banks. See [DirectorsPacks.md](DirectorsPacks.md).
5. **The cog icon on the Settings row** (Layer Lab's CogWheel): **written in 1.14, unseen.**
6. **1.15 "Seen and Heard"** (recommended, [Roadmap.md](Roadmap.md)): tune 1.13.1 and 1.14 from the director's
   screenshots and ears; then a cicada buzz and other small-life sound; real models for the stand-ins.
7. **Voices by ear.** Nobody has heard them.
8. **The journal's "???" rows:** the director's decision.
9. **Forst Conifers:** only its Built-in prefabs were seen and they are rejected under URP. It needs the pack's URP
   variant imported.
