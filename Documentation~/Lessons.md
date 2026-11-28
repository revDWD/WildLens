# Lessons: common mistakes

Each of these has cost at least one milestone. They are grouped by theme; the release in brackets is where the lesson
was learnt, and the story is in [History.md](History.md) under that release. This list used to be the "Common
Mistakes" section of [AGENTS.md](../AGENTS.md) (moved here in 1.13.1, nothing dropped). The rules that follow from
them are in [CONTRIBUTING.md](../CONTRIBUTING.md) ("Checklist for every change").

**Add a lesson here whenever a playtest or an audit proves an assumption wrong.**

## 1. Rebuilding and evidence

- **Not rebuilding** (0.6). A scene not rebuilt since an update shows none of it: two milestones of art were
  invisible. The stale-scene notice exists for this; bump `WildLensVersion.Environment` when builder output changes.
- **Trusting code over screenshots** (0.4, 0.5). "It should work" is not evidence. Build a probe, then ask for a
  screenshot.
- **Building what's already there** (1.3). Players asked for species added in 1.1: check, and say what is already
  there, before building more.
- **A thing nobody could see was missing** (1.9). Willow Falls' water and the pond's lily pads were drawn far away for
  four releases. Ask for a screenshot of each new thing, not just of the place. (The cause is under "Terrain" below.)
- **Probes rendered once** (1.5). A reflection probe baked at build time is a photograph of the wrong sky.

## 2. Terrain, placement and the random sequence

- **Consuming the shared random sequence** (1.2, 1.3, 1.9). New detail from the builder's RNG moves every tree after it. Use
  a separate, seeded `System.Random`, and never change the sequence for users who haven't opted in.
- **Carving terrain early** (1.9). It moves every tree after it through the shared random sequence and changes every
  earlier decision made from slope and path: **carve late and settle.**
- **Shipping terrain changes unmeasured** (1.4). Prototype landforms outside Unity and measure relief and slope first.
- **Placing from a single point on a slope** (1.5). Posts, legs and seats float. Name supports (`Post`, `Leg`, `Seat
  Log`) for the grounding pass.
- **The noise "forest field" is not the forest** (1.4). Paint and plant from where trees actually stand.
- **World-coordinate meshes under a moved parent** (1.9). A mesh built in world coordinates must sit on an identity
  transform, and `MeshPart` takes a LOCAL position.
- **Mirror-smooth water** (1.3). It reflects the sky's most saturated colour exactly where players look.
- **Openings sized to the model, not the player** (0.7.1). Doorways narrower than the CharacterController (a 0.7 m blind
  door). Doorways are at least 1.0 m × 1.95 m, steps at most 0.4 m.
- **A new species can quietly move every old one** (1.11). A shared counter or random stream does it: new species go in
  the newest late-stream set.
- **Deleting scenery can move old things as surely as adding it** (1.14). The Nurse Log's first draft cleared rocks and logs
  from its site; small life is placed by walking lists of them in order, so older fungi and moss would have moved. Any list
  a later step draws from must not shrink: clear only what nothing later counts (the Nurse Log clears trees and bushes only,
  and keeps 8 m from every older rock, log and stump).
- **A sit point on a composite model must be a surface, not a box centre** (1.14). Insects hung inside the goldenrod's plume
  and floated over trillium; find the surface by a ray, or name the part.

## 3. Signs, UI and input

- **Signs in the wrong space** (1.3, fixed 1.4). `SignKit` positions are in **reader space** (x = the reader's right; a
  sign's front faces +Z, so the reader's right is its −X). 1.3 shipped mirrored lettering that only a screenshot caught.
- **A convention used in one direction only** (1.4). Centred text hid the sign mirroring for releases.
- **Fitting text instead of shortening it** (1.3, 1.6). Long lines shrink to unreadable capitals. Two seconds, from the
  trail.
- **Default text materials ignore depth** (1.12.1). `TextMesh` with the font's own material is drawn over everything, so
  sign lettering showed through boards. Sign text uses `SignKit.TextMaterial` ("WildLens/Sign Text"); never assign
  `font.material`.
- **Input magnitudes** (0.4, 0.5). The two input backends report the scroll wheel on different scales (0.4 divided ±1 by
  120, so zoom did nothing on Unity 6): use direction only.
- **Assuming a ground subject can be approached to 8 cm** (1.9). The camera is 1.65 m up standing and 0.95 m crouched,
  so a subject on the ground is never nearer than about a metre. Set grading thresholds from that arithmetic, and grade
  a tall plant on one part.
- **Events that react to the player** (1.9). A natural event answers the hour, the weather and the forecast; if it needs
  the player to be present, near or watching, it is a script ([Design.md](Design.md) section 2).
- **An icon pack is not automatically usable** (1.13). Most "casual" icons are coins, trophies and quests, which the
  design excludes. Of fifteen icons in the director's pack, two fit (a cog and a map).

## 4. Models, materials and pipelines

- **Sizes from proportions instead of real measurements** (1.8). Every songbird came out 0.67 m: give a species its
  real size (`AnimalPrefabFactory.RealSize`).
- **A model measured wrongly comes out giant** (1.13). Tree-sized groundhogs from an LODGroup prefab. Re-measure the
  finished model by an independent method and compare with the real size.
- **Baked colours** (1.9, 1.10). A species' colours are baked into its model's materials when the model is built: bump
  `AnimalPrefabFactory.FactoryVersion` whenever colours or factory output change, or existing models never change.
- **A shader's NAME does not tell you whether URP can draw it** (1.10: magenta birds). Test its passes, fill empty
  slots, and print what each model ended up with.
- **Letting a step skip a damaged thing silently** (1.11.1). Five birds pointed at a deleted material and every rebuild
  skipped them, for three releases. A damaged model is always rebuilt.
- **Magenta that is not an animal** (1.13). Guard and name every material in the scene, not only the animals'.
- **Sounds and animation events from a pack's clips call the pack's scripts** (1.10). Turn `Animator.fireEvents` off on
  models whose scripts were removed.
- **Matching parts by a bare word** (1.13). "fur", "hair", "shell" are also ordinary material names (the shipped
  Rabbit's only material is `Fur.001`); never delete by name without proving something else survives.
- **Scale a pack model by the part people use, not its bounds** (1.14). The hanging bridge was first scaled by its overall
  width (posts and rope anchors included), so its planks would not have met the generated deck. Measure the planks.
- **Applying a rule beyond its reason** (1.6, 1.13). "Don't mix fidelities" was right for scenery and wrong for
  animals, and (1.13) wrong for scenery too: the director likes the mix. Reject by place and by what a pipeline can
  draw, not by style.

## 5. Packs and audits

- **Guessing an inventory you cannot see** (1.7). The user's packs live in their project, not the repository: build the
  probe that reports them (the Asset Audit) instead of assuming what they contain.
- **Assuming a pack is imported** (1.13). The director's bridge, icon and menu packs were not in the audit. Ask for the
  audit (it now lists every kind of file) before building on a pack. One of them (CitrioN) turned out to be an empty
  folder.
- **A package cannot depend on a store pack's code** (1.13). The director's settings-menu pack may not be in anyone's
  project, so the pause card is built into WildLens, with an icon hook for later.
- **Old pack scripts that do not compile block every update** (1.8). The Living Birds pack's `scripts` and `demo`
  folders on Unity 6; WildLens needs only its models and clips. If a pasted audit shows an older WildLens version than
  the one released, **ask for the Console's red lines first**.
- **Committing store assets** (free ones included), secrets or generated `Assets/` content. Never.

What the director's project holds today: [DirectorsPacks.md](DirectorsPacks.md).

## 6. Unity versions

- **APIs that newer Unity turns into errors** (1.10.0, fixed 1.10.1). One obsolete member broke the whole package on
  Unity 6000.6, and the compile check could not see it. Avoid instance-ID APIs (`objectReferenceInstanceIDValue`,
  `GetInstanceID`, `InstanceIDToObject`), use reflection for version-dependent members, and when an update "does
  nothing", ask the user for the Console's red lines first.
- **The compile check uses 2021 libraries.** It proves the code compiles there; it cannot see what Unity 6 rejects, and
  it cannot see whether anything works. Any uGUI, Input System or URP member you use must exist in real Unity, not just
  in the compile-check stubs.
- **Version strings** (1.10). 1.10 comes after 1.9; never compare them as text (nothing in WildLens does: scenes compare
  the integer `Environment`).

## 7. Process

- **Skipping the independent reviewer** (since 1.7). It has paid for itself every time: 0.67 m songbirds, clips that did
  not loop, frogs that could not hop, colours that never reached the models, a viewfinder row under the brackets, homes
  "a metre beyond the shore" that were in the water.
- **New systems during presentation milestones** (0.6). When the loop works and the look doesn't, fix the look.
- **Decide what "absent" means before building it** (1.11). Not rendered, not photographable, not startled, not heard,
  brain stopped, never because of the player.
- **An "absent" habit built for ground animals must not be given to a flyer** (1.14). The turkey vulture was first
  "away unless fair" like the basking turtles: it popped in near the ground and vanished mid-air. A flyer stays present
  and sits on its perch instead (the hawk's data).
- **A rule must be re-asked when the director's taste says otherwise** (1.13).
- **The authors never ran Unity** (0.7 to 1.14). Say what is unverified, every time, and say what to screenshot next.
- **A baked skinned mesh must be placed with the renderer's own matrix (1.13.1).** `BakeMesh(mesh, true)` with a scale-one matrix divides the measure by the mesh node's scale: the Quirky muskrat came out tree-sized. Measure from skinned vertices and re-check the finished model against its real size.
- **Terrain detail meshes are invisible to renderer-based material guards (1.13.1).** The terrain draws them itself, so a pack material URP cannot draw shows as magenta blobs in the grass. Check a detail mesh's material before giving it to the terrain.
- **1.13.1 shipped without the independent reviewer** because the session was ending. Review `SkinnedBounds`, `DetailInstancingProblem` and `MaterialGuard.CheckScene` before building on them.
