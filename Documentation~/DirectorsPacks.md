# The director's packs

The asset packs in the director's Unity project, and what WildLens does with each. From the Asset Audit pasted on
28 November 2026 (WildLens 1.13.0, Unity 6000.6.10f1, URP).

**Two rules:**
- **Packs are never committed.** Asset Store packs, free ones included, may not be passed on. They live only in the
  director's project; WildLens finds them there and places them. The licence rule in full: [Design.md](Design.md)
  section 6.
- **The audit is the only way to see them.** No agent can look inside the director's project. Run **WildLens ▸ Asset
  Audit Report** and paste it. Do not build on a pack the audit does not show, and do not guess what a pack contains
  ([Lessons.md](Lessons.md), "Packs and audits"). **This file is a snapshot:** when a newer audit arrives, update it.

How the pipelines choose models: [WildlifeAssetStrategy.md](WildlifeAssetStrategy.md) (animals),
[EnvironmentMigration.md](EnvironmentMigration.md) (scenery), [Systems.md](Systems.md) 1.7.0 and 1.13.0 (audit, small
life, ranking). The older, per-species view of the same packs: [WildlifeCampaign.md](WildlifeCampaign.md) section 1.

## Animals

| Pack | What WildLens does with it |
|---|---|
| **ithappy Animals_FREE** | The deer. The chicken, tinted, stands in for the turkey. Dog, horse, kitty, penguin and tiger are unused. |
| **living birds** | All the songbirds. Since 1.14 the robin, tinted orange, stands in for the Baltimore oriole and the sparrow, tinted blue, for the indigo bunting (unseen). Its `scripts` and `demo` folders **must stay deleted** on Unity 6 (they do not compile and block every update). |
| **Blink stylised Bear** | The black bear. |
| **Wild Boar** | The boar, from `Wild Boar/Prefabs/URP/Mobile/Wild_Boar.prefab`, built at 1.30 m. The HD variant is 344k triangles with fur shells and is never used. |
| **Quirky Series Ultimate FREE** | The Muskrat (`FREE/Prefabs/Muskrat.prefab`, an LODGroup prefab) is used twice: as the muskrat and, tinted, as the groundhog. **Both came out giant in 1.13.0; fixed in 1.13.1, unconfirmed.** The Sparrow never replaces the Living Birds songbirds. The Gecko serves as the red-spotted newt for the macro lens. Colobus, Herring, Pudu, Squid and Taipan are unused (not Willow Creek's animals). |

## Small life (macro lens)

| Pack | What WildLens does with it |
|---|---|
| **BugPack** | Insects for the macro lens. |
| **Patchmesh Stylized Critter Collection** | Insects for the macro lens. |
| **SinuousShrooms** | Mushrooms (the cap texture is bound). |

## Scenery

| Pack | What WildLens does with it |
|---|---|
| **BrokenVector** | Low-poly trees and rocks. Welcome since the mixed-look decision (1.13). |
| **Darth_Artisan** | Listed in the audit. What it holds and whether the Environment Kit uses it is not recorded: check the next audit and the `[WildLens] Environment Kit` Console line. |
| **TerrainSampleAssets** and **TerrainDemoScene_URP** | Unity's terrain samples: scenery, through the Environment Kit. |
| **TerrainDemoScene_HDRP** | HDRP only: unusable. |
| **Forst Conifers BOTD** | Only its Built-in (BIRP) prefabs were seen, and those are rejected under URP. It needs the pack's URP variant imported. |
| **Point-Grass-Renderer** | Under `Assets/Packages`, with its own assembly definitions. Not used. |

## Vehicles and starters

| Pack | What WildLens does with it |
|---|---|
| **MotorcyclePack_ SuperMotors** | Rejected: supermoto bikes, no named pivots. The generated trail bike stays ([TrailBike.md](TrailBike.md)). |
| **Starter Assets** | Unused. |

## New in this audit: bridges, icons, a settings menu

Since 1.14 WildLens uses two of them, the hanging bridge and the cog icon (`Editor/PackFittings.cs`; [Systems.md](Systems.md)
"Small Wonders (1.14.0)"). **Neither has been seen in Unity**, and no audit has run since they were written. With the packs
absent, nothing changes.

**MaxiBrut BridgesPack**

| Model | Size (m) | Verdict |
|---|---|---|
| `Art/Meshes/BridgeHanging.fbx` | 3.0 × 1.36 × 8.75, 3584 triangles, 3 parts, no colliders, long axis Z | **Used since 1.14 (unseen)**: the look of the footbridges whose span and width suit it. See below. |
| BridgeRock | 6.5 × 4.7 × 12.3, a stone arch | Too wide for a footpath. It could carry the Reserve Road over the creek: an idea, not built. |
| BridgeRockBroken | | Too wide for a footpath. |
| BridgePontoon | 8.6 × 6.3 × 3.6 | Too wide for a footpath. |
| SmallBoat | | A second boat for the pond: an idea, not built. |
| Well, Pedestal | | No use planned. |

**Layer Lab 2D Casual Icon Pack.** Fifteen icons at 128, 256 and 512 pixels: Bag, Trophy, Shop, Sword, CogWheel, Gem,
Map, Mission, Calendar, Chat, GiftBox, Coin, Heart, Lightning, Star. **Only CogWheel (settings) and Map fit.** The rest
are currency, reward and quest icons, which the design rules exclude ([Design.md](Design.md) section 4).

**What WildLens does with them (1.14, unconfirmed in Unity):**
- **The hanging bridge.** Found by name (`BridgeHanging`), measured from its own vertices (6 to 12 m long and 1 to 4 m wide to
  be accepted; the walking surface at both ends and mid-span, and the plank width, by rays against its triangles). A generated
  footbridge (9.5 m) wears it when the length and plank-width scales are each within 0.75 to 1.35, the ends are level within
  0.2 m and the sag is 0.25 m or less. Only the look changes: **the generated deck, rail colliders and sign panel stay**, so it
  has no colliders of its own to need. From the audit's numbers the main trail's 2.3 m creek crossings and the wider
  ravine-path crossings should wear it; the road, track and narrow footpath bridges keep the generated look. Its materials
  are converted for URP into `Assets/WildLens/Generated/PackFittings`. Builder setting "Use Pack Footbridge" (on); Console
  `[WildLens] Footbridge:`.
- **The cog.** The square CogWheel sprite (128 px preferred) is stored in the scene on a "Pause Icons" object and shown beside
  the pause card's Settings row. A texture not imported as a Sprite is skipped and the Console says so (`[WildLens] Pause
  icons:`). **The Map icon is not used**: no row suits it.
- The Asset Audit's new section **"Pack fittings (1.14)"** reports both.

**CitrioN (the settings-menu pack).** The folder exists, but the audit counts 0 files of every kind in it, so it is not
really imported. It would not be used anyway: the pause card is built into WildLens, because a package cannot depend on
a store pack's code.

## What to do with this

Next steps that depend on these packs are in [ProjectState.md](ProjectState.md) section 5: confirm the hanging footbridge
and the cog (written in 1.14, unseen), import the Forst URP variant.
