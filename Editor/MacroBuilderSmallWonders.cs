using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WildLens.Core;
using WildLens.Data;
using WildLens.Environment;
using WildLens.Photography;

namespace WildLens.EditorTools
{
    /// <summary>
    /// 1.14 "Small Wonders" (part of <see cref="VegetationBuilder"/>, beside MacroBuilder.cs): where the fourteen new macro subjects go, the
    /// flower drifts, and the Nurse Log's own small life. Everything here runs AFTER every subject placed before 1.14 and reads only lists of
    /// its own (its flowers, its trunks, all the dead wood), each subject from its own seeded stream (the same per-subject seed as always) and
    /// each drift from a private stream, so nothing placed before 1.14 moves. New private members carry the S14 prefix.
    /// </summary>
    public partial class VegetationBuilder
    {
        private float _s14TrunkRadius = 0.3f;              // the radius of the trunk TryTrunk last chose (a bracket's straight back on round bark)
        private Quaternion _s14Tilt = Quaternion.identity;  // a fairy ring's ground plane, from S14Ring
        private Vector3 _s14Face;                            // a web's way to the nearest path; a salamander's log axis; zero for none

        private delegate bool S14Finder(System.Random rng, out Vector3 p);

        /// <summary>The new subjects' own lists, built on first use. Nothing placed before 1.14 reads any of them.</summary>
        private class S14Context
        {
            public readonly List<FlowerSpot> flowers = new List<FlowerSpot>(); // violets, trillium, goldenrod: the spring azure's and nobody earlier's
            public List<Transform> trunks, bigTrunks, wood, rocks;
            public List<(Vector3 centre, float radius)> creekSpots, stillSpots;
            public readonly Dictionary<Transform, int> onLog = new Dictionary<Transform, int>();
            public Transform group;                                      // the Macro Subjects group (read only: where the earlier trunk subjects sit)
            public List<Vector3> barkSpots;                              // bark spots taken: the earlier trunk subjects' and each 1.14 one's
            public Vector3 colonyCentre;
            public int colonyLeft;
            public void BeginSubject() { onLog.Clear(); colonyLeft = 0; }
            public void EndColony() { colonyLeft = 0; }
        }

        /// <summary>Placement order: the flowers of 1.9 (0), then the rest (1), the 1.11.2 subjects (2), the 1.14 wildflowers (3) and the other 1.14 subjects (4).</summary>
        private static int S14Rank(NaturalistSubject s)
        {
            if (SubjectDefaults.IsNewIn114(s.subjectId)) return s.group == SubjectGroup.Wildflower ? 3 : 4;
            return IsFlowerSubject(s) ? 0 : IsNewIn1112(s.subjectId) ? 2 : 1;
        }

        private static bool S14InNurseLog(Transform t, Transform env)
        {
            for (var x = t; x != null && x != env; x = x.parent)
                if (x.name.IndexOf("Nurse Log", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // ------------------------------------------------------------------ one spot for a new subject

        /// <summary>
        /// The point a 1.14 subject's underside rests on (or, on a trunk, its contact with the bark and the bark's normal), by its habitat and its own
        /// rules; <paramref name="keepOut"/> is the radius of grass to clear when it stands on the ground. False when nowhere suitable was found.
        /// </summary>
        private bool S14Spot(NaturalistSubject s, int index, System.Random rng, Transform env, S14Context ctx,
            out Vector3 surface, out Vector3 normal, out bool onGround, out float keepOut)
        {
            surface = default;
            normal = Vector3.up;
            onGround = true;
            keepOut = 0.7f;
            _s14Face = Vector3.zero;
            string id = s.subjectId;
            switch (s.where)
            {
                case SubjectHabitat.Flowers:
                    if (TryFlower(rng, ctx.flowers, FlowerPreference(id), out surface)) { onGround = false; return true; }
                    return S14Verge(rng, out surface);

                case SubjectHabitat.Trunk:
                {
                    // A bracket keeps to big trunks (a straight back on thin bark would stand off it) and grows low: 0.3 to 1.2 m.
                    bool bracket = s.generatedModel == SmallLifeModel.ArtistsConk;
                    if (ctx.trunks == null)
                    {
                        ctx.trunks = FindTrunks(env);
                        ctx.bigTrunks = ctx.trunks.FindAll(t => t != null && t.GetComponent<EnvironmentFeature>() != null && t.GetComponent<EnvironmentFeature>().radius >= 0.25f);
                    }
                    var trees = bracket && ctx.bigTrunks.Count > 0 ? ctx.bigTrunks : ctx.trunks;
                    if (ctx.barkSpots == null)
                    {
                        // Where the earlier trunk subjects already sit (read from the placed instances; their placement is untouched).
                        ctx.barkSpots = new List<Vector3>();
                        if (ctx.group != null)
                            foreach (var m in ctx.group.GetComponentsInChildren<MacroSubject>())
                                if (m != null && m.subject != null && m.subject.where == SubjectHabitat.Trunk) ctx.barkSpots.Add(m.transform.position);
                    }
                    // Up to four tries for a spot at least 0.3 m from every subject already on bark (a 20 cm conk and an 8 cm butterfly must not overlap).
                    for (int attempt = 0; attempt < 4; attempt++)
                    {
                        if (!TryTrunk(rng, trees, ctx.onLog, out surface, out normal, MaxPerLog, bracket ? 0.3f : 0.4f, bracket ? 0.9f : 1.2f)) break;
                        bool crowded = false;
                        foreach (var q in ctx.barkSpots) if ((q - surface).sqrMagnitude < 0.09f) { crowded = true; break; }
                        if (crowded) continue;
                        ctx.barkSpots.Add(surface);
                        onGround = false;
                        return true;
                    }
                    normal = Vector3.up;
                    if (bracket) return false; // a bracket on a log top would stand up like a fan: with no trunk free it is left out
                    if (TryDeadWood(rng, S14Wood(ctx, env), ctx.onLog, out surface)) { onGround = false; return true; }
                    return S14Floor(s, index, rng, env, ctx, out surface, ref keepOut);
                }

                case SubjectHabitat.DeadWood:
                    if (TryDeadWood(rng, S14Wood(ctx, env), ctx.onLog, out surface)) { onGround = false; return true; }
                    return S14Floor(s, index, rng, env, ctx, out surface, ref keepOut);

                case SubjectHabitat.Rock:
                    if (ctx.rocks == null) ctx.rocks = FindRocks(env);
                    if (TryDeadWood(rng, ctx.rocks, ctx.onLog, out surface)) { onGround = false; return true; }
                    return S14Floor(s, index, rng, env, ctx, out surface, ref keepOut);

                case SubjectHabitat.PathEdge:
                    // Tiger beetles: two in three on the bare edge of a path through the woods, one in three sunning on a log.
                    if (index % 3 == 2 && TryDeadWood(rng, S14Wood(ctx, env), ctx.onLog, out surface)) { onGround = false; return true; }
                    if (S14PathEdge(rng, out surface)) return true;
                    if (TryDeadWood(rng, S14Wood(ctx, env), ctx.onLog, out surface)) { onGround = false; return true; }
                    return S14Floor(s, index, rng, env, ctx, out surface, ref keepOut);

                case SubjectHabitat.WaterEdge:
                {
                    // A darner keeps to still water (the ponds and any pool not on the creek); a cardinal flower takes any bank. Never in the bed:
                    // TryWaterEdge keeps to the bank and above the water line.
                    bool still = s.group == SubjectGroup.Dragonfly;
                    if (ctx.creekSpots == null)
                    {
                        ctx.creekSpots = FindCreekWaterSpots();
                        ctx.stillSpots = ctx.creekSpots.FindAll(x => CreekDistance(x.centre) > 15f);
                    }
                    for (int attempt = 0; attempt < 4; attempt++)
                        if (TryWaterEdge(rng, still ? ctx.stillSpots : ctx.creekSpots, still ? 3 : 0, out surface) && S14Clear(surface, Mathf.Min(s.size, 0.6f))) return true;
                    return false;
                }

                case SubjectHabitat.WoodlandFloor:
                    return S14Floor(s, index, rng, env, ctx, out surface, ref keepOut);

                default: // MeadowVerge
                    if (s.generatedModel == SmallLifeModel.FairyRing) return S14Ring(s, rng, out surface, out keepOut);
                    if (s.generatedModel == SmallLifeModel.Goldenrod)
                    {
                        keepOut = 0.45f; // clumps: stems half a metre to 1.2 m apart
                        return S14Colony(rng, ctx, 2, 4, 0.5f, 1.2f, 3f, S14Verge, out surface);
                    }
                    if (!S14Verge(rng, out surface)) return false;
                    if (s.generatedModel == SmallLifeModel.GardenSpider)
                    {
                        keepOut = 0.35f; // the tall growth stays round it; only the web's own patch is cleared
                        _s14Face = S14TowardPath(surface);
                    }
                    return true;
            }
        }

        private List<Transform> S14Wood(S14Context ctx, Transform env) => ctx.wood ?? (ctx.wood = FindDeadWood(env, true));

        /// <summary>The woodland floor: trillium in loose colonies (the Old-Growth Grove first), spotted salamanders mostly beside a log, the rest as the earlier floor subjects.</summary>
        private bool S14Floor(NaturalistSubject s, int index, System.Random rng, Transform env, S14Context ctx, out Vector3 surface, ref float keepOut)
        {
            surface = default;
            if (s.generatedModel == SmallLifeModel.Trillium)
            {
                keepOut = 0.45f;
                return S14Colony(rng, ctx, 3, 5, 0.5f, 1.5f, 2.5f, S14GroveFloor, out surface);
            }
            if (s.generatedModel == SmallLifeModel.SpottedSalamander && index % 3 != 2 && S14BesideWood(rng, S14Wood(ctx, env), out surface)) return true;
            _s14Face = Vector3.zero;
            for (int attempt = 0; attempt < 4; attempt++)
                if (TryWoodlandFloor(rng, out surface) && S14GroundOk(surface, 0.25f)) return true;
            return false;
        }

        /// <summary>
        /// A colony (trillium) or clump (goldenrod): the first member at a new centre from <paramref name="centre"/>, the next few within rMin to rMax of it.
        /// Members respect every keep-out (so each other's too); a member that finds no room ends the colony and the next one starts a new one.
        /// </summary>
        private bool S14Colony(System.Random rng, S14Context ctx, int min, int max, float rMin, float rMax, float creekMin, S14Finder centre, out Vector3 p)
        {
            if (ctx.colonyLeft > 0)
            {
                for (int attempt = 0; attempt < 14; attempt++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = rMin + (float)rng.NextDouble() * (rMax - rMin);
                    Vector3 q = TerrainUtil.Ground(ctx.colonyCentre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
                    if (InKeepOut(q) || PathDistance(q) < _s.trailWidth * 0.5f + 0.5f || TerrainUtil.SlopeDegrees(q) > 26f || CreekDistance(q) < creekMin || !S14GroundOk(q, 0.4f)) continue;
                    ctx.colonyLeft--;
                    p = q;
                    return true;
                }
                ctx.colonyLeft = 0;
            }
            if (!centre(rng, out p)) return false;
            ctx.colonyCentre = p;
            ctx.colonyLeft = min - 1 + rng.Next(max - min + 1);
            return true;
        }

        /// <summary>A colony's centre: three times in four the Old-Growth Grove's floor (4 to 18 m from its centre), else the woodland floor as for the other floor subjects.</summary>
        private bool S14GroveFloor(System.Random rng, out Vector3 p)
        {
            var grove = _sites.Find(x => x.kind == DestinationKind.OldGrowth);
            if (grove != null && rng.NextDouble() < 0.75)
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 4f + (float)rng.NextDouble() * 14f;
                    p = TerrainUtil.Ground(grove.centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
                    if (PathDistance(p) < 1.5f || InKeepOut(p) || CreekDistance(p) < 2.5f || TerrainUtil.SlopeDegrees(p) > 28f || !S14GroundOk(p, 0.4f)) continue;
                    return true;
                }
            for (int attempt = 0; attempt < 4; attempt++)
                if (TryWoodlandFloor(rng, out p) && S14GroundOk(p, 0.4f)) return true;
            p = default;
            return false;
        }

        /// <summary>A sunny Meadow Loop verge (TryVerge's rules) with nothing standing there.</summary>
        private bool S14Verge(System.Random rng, out Vector3 p)
        {
            for (int attempt = 0; attempt < 4; attempt++)
                if (TryVerge(rng, out p) && S14GroundOk(p, 0.4f)) return true;
            p = default;
            return false;
        }

        /// <summary>Bare ground 0.2 to 0.8 m beyond the edge of a path (the loop or a footpath) where it runs through the woods, but not the darkest of them.</summary>
        private bool S14PathEdge(System.Random rng, out Vector3 p)
        {
            var paths = _tracks.FindAll(t => t != null && t.kind == TrackKind.Footpath && t.Points.Count > 1);
            float trailHalf = _s.trailWidth * 0.5f;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                int k = rng.Next(paths.Count + 1);
                Vector3 c, dir;
                float half;
                if (k == 0)
                {
                    float d = (float)rng.NextDouble() * _trail.Length;
                    c = _trail.GetPoint(d); dir = _trail.GetDirection(d); half = _trail.Width * 0.5f;
                }
                else
                {
                    var t = paths[k - 1];
                    int seg = rng.Next(t.Points.Count - 1);
                    c = Vector3.Lerp(t.Points[seg], t.Points[seg + 1], (float)rng.NextDouble());
                    dir = TerrainUtil.Flat(t.Points[seg + 1] - t.Points[seg]).normalized;
                    half = t.Width * 0.5f;
                }
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                p = TerrainUtil.Ground(c + side * (half + 0.2f + (float)rng.NextDouble() * 0.6f));
                float f = Forest(p);
                if (f < 0.45f || f > 0.85f) continue; // in the woods, where the sun still reaches the path
                if (PathDistance(p) < trailHalf + 0.1f || RunDistance(p) < 2f || InKeepOut(p) || TerrainUtil.SlopeDegrees(p) > 20f || CreekDistance(p) < 2.5f || !S14GroundOk(p, 0.15f)) continue;
                return true;
            }
            p = default;
            return false;
        }

        /// <summary>
        /// On the ground beside a fallen log or stump, lying along it: a point on the wood (a ray down onto its collider), a spot 0.25 to 0.6 m out from it
        /// in a random direction, then a ray from there back toward the wood, 8 cm above the ground and 0.45 m long, that must hit that same log; the
        /// salamander lies 12 cm out from the hit, heading along the bark (the cross of up and the hit's normal). Retried otherwise.
        /// </summary>
        private bool S14BesideWood(System.Random rng, List<Transform> wood, out Vector3 p)
        {
            p = default;
            if (wood == null || wood.Count == 0) return false;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                var log = wood[rng.Next(wood.Count)];
                if (log == null || !TryBounds(log.gameObject, out Bounds b)) continue;
                Vector3 xz = new Vector3(b.center.x + ((float)rng.NextDouble() - 0.5f) * b.size.x * 0.8f, 0f, b.center.z + ((float)rng.NextDouble() - 0.5f) * b.size.z * 0.8f);
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, out0 = 0.25f + (float)rng.NextDouble() * 0.35f;
                if (!Physics.Raycast(new Vector3(xz.x, b.max.y + 0.5f, xz.z), Vector3.down, out RaycastHit top, b.size.y + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || top.collider == null || !top.collider.transform.IsChildOf(log)) continue;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 start = TerrainUtil.Ground(new Vector3(top.point.x, 0f, top.point.z) + dir * out0) + Vector3.up * 0.08f;
                if (!Physics.Raycast(start, -dir, out RaycastHit side, 0.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || side.collider == null || !side.collider.transform.IsChildOf(log)) continue;
                Vector3 n = TerrainUtil.Flat(side.normal);
                if (n.sqrMagnitude < 0.01f) continue;
                n.Normalize();
                Vector3 q = TerrainUtil.Ground(side.point + n * 0.18f); // 0.18: a round log bulges out above the 8 cm hit, and the clearance test below is at 18 cm
                if (TerrainUtil.SlopeDegrees(q) > 26f || PathDistance(q) < 1.2f || InKeepOut(q) || CreekDistance(q) < 2.5f || !S14GroundOk(q, 0.12f)) continue;
                p = q;
                _s14Face = Vector3.Cross(Vector3.up, n).normalized;
                return true;
            }
            return false;
        }

        /// <summary>
        /// A fairy ring: short grass 0.5 to 2.7 m beyond the ring's own edge off the Meadow Loop's tread, sunny, clear of every keep-out, and on ground a flat
        /// plane fits to within 1.2 cm at the ring's rim (sampled at 8 points at the largest radius the size variation can give): the ring is tilted to that plane,
        /// so no cap is buried or floating on a slope. The plane may slope up to 10 degrees.
        /// </summary>
        private bool S14Ring(NaturalistSubject s, System.Random rng, out Vector3 p, out float keepOut)
        {
            float R = s.size * 0.5f * 1.25f; // PlaceGenerated varies a fungus 0.8 to 1.25 times its size
            keepOut = R + 0.25f;
            float half = _trail.Width * 0.5f;
            for (int attempt = 0; attempt < 80; attempt++)
            {
                float d = (float)rng.NextDouble() * _trail.Length;
                Vector3 c = _trail.GetPoint(d), dir = _trail.GetDirection(d);
                Vector3 side = Vector3.Cross(Vector3.up, dir) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                Vector3 q = TerrainUtil.Ground(c + side * (half + R + 0.5f + (float)rng.NextDouble() * 2.2f));
                if (InKeepOut(q) || Forest(q) > 0.4f || CreekDistance(q) < 3f + R || TerrainUtil.SlopeDegrees(q) > 12f || !S14GroundOk(q, 0.1f)) continue;
                float sum = 0f;
                var h = new float[8];
                bool clear = true;
                for (int k = 0; k < 8 && clear; k++)
                {
                    float a = k * Mathf.PI * 0.25f;
                    Vector3 rim = q + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R;
                    h[k] = TerrainUtil.SampleHeight(rim);
                    sum += h[k];
                    if (InKeepOut(rim) || PathDistance(rim) < _s.trailWidth * 0.5f + 0.3f || !S14Clear(new Vector3(rim.x, h[k], rim.z), 0.1f)) clear = false;
                }
                if (!clear) continue;
                float mean = sum / 8f;
                float dx = (h[0] - h[4]) / (2f * R), dz = (h[2] - h[6]) / (2f * R);
                if (Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg > 10f) continue;
                float worst = 0f;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI * 0.25f;
                    worst = Mathf.Max(worst, Mathf.Abs(h[k] - (mean + dx * Mathf.Cos(a) * R + dz * Mathf.Sin(a) * R)));
                }
                if (worst > 0.012f || Mathf.Abs(q.y - mean) > 0.03f) continue; // a bump or a hollow in the middle shows through a ring too
                _s14Tilt = Quaternion.FromToRotation(Vector3.up, new Vector3(-dx, 1f, -dz).normalized);
                p = new Vector3(q.x, mean, q.z);
                return true;
            }
            p = default;
            return false;
        }

        /// <summary>The way to the nearest path (the loop or a track) from a point: of sixteen directions, the one whose point 1.2 m out is nearest a path.</summary>
        private Vector3 S14TowardPath(Vector3 p)
        {
            float best = float.MaxValue;
            Vector3 bestDir = Vector3.forward;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float score = PathDistance(p + d * 1.2f);
                if (score < best) { best = score; bestDir = d; }
            }
            return bestDir;
        }

        /// <summary>Dry ground (not in a pond, the Hidden Pond or the rock shelter's floor) with nothing standing there (see <see cref="S14Clear"/>).</summary>
        private bool S14GroundOk(Vector3 p, float height)
        {
            foreach (var site in _sites)
                if (site.kind == DestinationKind.Wetland && TerrainUtil.FlatDistance(p, site.centre) < PondRadius(site, p) + 0.5f) return false;
            if (GeographyNoGrass(p) || RunDistance(p) < 2f) return false; // not in Hemlock Run either
            return S14Clear(p, height);
        }

        /// <summary>No collider (a trunk, a rock, a log, a wall) in a 10 cm-wide column from 8 cm above the point to <paramref name="height"/> (at least 18 cm): nothing is placed inside one.</summary>
        private static bool S14Clear(Vector3 p, float height)
        {
            try
            {
                Vector3 a = p + Vector3.up * 0.18f, b = p + Vector3.up * Mathf.Max(0.18f, height);
                return !Physics.CheckCapsule(a, b, 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            catch (System.Exception) { return true; }
        }

        // ------------------------------------------------------------------ after placing, and poses

        private void S14AfterPlace(NaturalistSubject s, MacroSubject m, S14Context ctx)
        {
            if (s.generatedModel == SmallLifeModel.Trillium || s.generatedModel == SmallLifeModel.Goldenrod || s.subjectId == "white_trillium" || s.subjectId == "canada_goldenrod")
                S14AddFlower(ctx, m, s.subjectId);
        }

        private static void S14AddFlower(S14Context ctx, MacroSubject m, string kind) => S14AddFlower(ctx.flowers, m, kind);

        private static void S14AddFlower(List<FlowerSpot> list, MacroSubject m, string kind)
        {
            if (m == null) return;
            Vector3 head = m.focusPoint != null ? m.focusPoint.position : m.transform.position;
            Vector3 sit = head + Vector3.up * FlowerLift(kind);
            // A goldenrod's focus is the middle of its plume, on the stem: an insect sits on the plume's top instead (its highest vertex, 2 mm down).
            if (kind == "canada_goldenrod" && S14TopOf(m.transform, "Head", out Vector3 top)) sit = top - Vector3.up * 0.002f;
            list.Add(new FlowerSpot { p = sit, kind = kind, hasStem = true, root = m.transform.position, top = head });
        }

        /// <summary>The highest vertex, in world space, of the meshes under the child named <paramref name="child"/>; false when there is none.</summary>
        private static bool S14TopOf(Transform root, string child, out Vector3 top)
        {
            top = default;
            var c = FindDeep(root, child);
            if (c == null) return false;
            bool any = false;
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) continue;
                foreach (var v in mesh.vertices)
                {
                    Vector3 w = mf.transform.TransformPoint(v);
                    if (!any || w.y > top.y) { top = w; any = true; }
                }
            }
            return any;
        }

        /// <summary>
        /// The 1.14 subjects' own poses for a generated model, applied after it is scaled. Conventions (stated for the model recipes):
        /// <list type="bullet">
        /// <item>On a trunk (cicada, mourning cloak, and anything else new there): authored as if on the ground, back +Y, head +Z, pivot at the feet. Turned so +Y is
        /// the bark's normal and +Z points up the trunk, then turned up to 20 degrees either way about the normal (a heading on the bark, not a roll off it).</item>
        /// <item>Artist's conk: the trunk convention, as the generated model is authored (+Y out of the bark, +Z up the trunk, pivot at the middle of its curved
        /// back), turned with no heading and set 3 mm into the bark. A model that is thinner along Y than along Z is taken as a shelf instead (top +Y, back at
        /// its minimum Z, reaching out along +Z): +Z turned to the bark's normal, +Y up, its straight back sunk by the trunk's sag so the ends touch.</item>
        /// <item>Fairy ring: flat on the ground, ring centred on the pivot; tilted to the plane S14Ring fitted, with a random heading; its Focus moved onto one cap.</item>
        /// <item>Garden spider: the web upright, its plane the model's XY (or YZ, whichever horizontal side is thinner), pivot on the ground below it; turned so the web's
        /// face looks at the nearest path, up to 12 degrees off.</item>
        /// <item>Spotted salamander beside a log: lies along the log, either way, up to 25 degrees off.</item>
        /// </list>
        /// </summary>
        private void S14Pose(NaturalistSubject s, GameObject go, Vector3 surface, Vector3 normal, System.Random rng)
        {
            var t = go.transform;
            float jitter = (float)(rng.NextDouble() - 0.5);
            if (s.generatedModel == SmallLifeModel.ArtistsConk && normal.y < 0.7f)
            {
                S14PoseBracket(go, surface, normal);
                return;
            }
            if (normal.y < 0.7f)
            {
                t.rotation = Quaternion.LookRotation(Vector3.up, normal) * Quaternion.Euler(0f, jitter * 40f, 0f);
                t.position = surface;
                return;
            }
            switch (s.generatedModel)
            {
                case SmallLifeModel.FairyRing:
                    t.rotation = _s14Tilt * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    t.position = surface;
                    S14FocusOnCap(go);
                    break;
                case SmallLifeModel.GardenSpider:
                    if (_s14Face.sqrMagnitude > 0.5f)
                    {
                        t.rotation = Quaternion.identity;
                        Vector3 localFace = TryBounds(go, out Bounds b) && b.size.x < b.size.z ? Vector3.right : Vector3.forward;
                        t.rotation = Quaternion.AngleAxis(jitter * 24f, Vector3.up) * Quaternion.LookRotation(_s14Face) * Quaternion.Inverse(Quaternion.LookRotation(localFace));
                        // On a slope the two anchor stems (0.2 m either side across the web, scaled) must not hang above the ground: the pivot goes to the lowest of the three.
                        Vector3 across = t.rotation * (localFace == Vector3.forward ? Vector3.right : Vector3.forward) * (0.2f * t.localScale.x);
                        float low = Mathf.Min(TerrainUtil.SampleHeight(surface), Mathf.Min(TerrainUtil.SampleHeight(surface + across), TerrainUtil.SampleHeight(surface - across)));
                        t.position = new Vector3(surface.x, low, surface.z);
                    }
                    break;
                case SmallLifeModel.SpottedSalamander:
                    if (_s14Face.sqrMagnitude > 0.5f)
                    {
                        Vector3 along = _s14Face * (rng.NextDouble() < 0.5 ? -1f : 1f);
                        t.rotation = Quaternion.AngleAxis(jitter * 50f, Vector3.up) * Quaternion.LookRotation(along);
                        t.position = surface;
                    }
                    break;
            }
        }

        /// <summary>A bracket fungus against the bark (see <see cref="S14Pose"/> for the conventions).</summary>
        private void S14PoseBracket(GameObject go, Vector3 surface, Vector3 normal, bool packShelf = false)
        {
            var t = go.transform;
            t.rotation = Quaternion.identity;
            if (!TryBounds(go, out Bounds b)) { t.rotation = Quaternion.LookRotation(Vector3.up, normal); t.position = surface; return; }
            Vector3 o = t.position;
            if (!packShelf && b.size.y > b.size.z)
            {
                // The trunk convention (the generated conk): +Y out of the bark, +Z up the trunk, the pivot at the middle of its back, which is already
                // curved to hug a trunk (so its ends lie behind the pivot): the pivot goes on the bark, 3 mm in.
                t.rotation = Quaternion.LookRotation(Vector3.up, normal);
                t.position = surface - normal * 0.003f;
                return;
            }
            // A shelf (a pack model always; a generated one thin top to bottom, deep along Z): +Z out of the bark, +Y up, the back at its minimum Z. The middle of a straight back goes into the bark
            // by the sag of the trunk's curve under it, so its ends touch rather than stand off.
            Quaternion rot = Quaternion.LookRotation(normal, Vector3.up);
            Vector3 back = new Vector3(b.center.x - o.x, b.center.y - o.y, b.min.z - o.z);
            float halfWidth = b.size.x * 0.5f, r = Mathf.Max(0.05f, _s14TrunkRadius);
            float sag = Mathf.Min(halfWidth < r ? r - Mathf.Sqrt(r * r - halfWidth * halfWidth) : r, 0.03f);
            t.rotation = rot;
            t.position = surface - rot * back - normal * sag;
        }

        /// <summary>
        /// A ring's Focus on one cap (the grade is taken on one mushroom, not on the bare ground in the middle): the highest vertex of the ring in its own frame,
        /// 1.5 cm down. Left alone when the model already puts Focus away from its centre.
        /// </summary>
        private static void S14FocusOnCap(GameObject go)
        {
            var root = go.transform;
            var focus = FindDeep(root, "Focus");
            if (focus == null) return;
            Vector3 lf = root.InverseTransformPoint(focus.position);
            float across = 0f;
            if (TryBounds(go, out Bounds b)) across = Mathf.Max(b.size.x, b.size.z);
            if (new Vector2(lf.x, lf.z).magnitude * root.lossyScale.x > across * 0.2f) return; // already on a cap
            bool any = false;
            Vector3 best = default;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null) continue;
                var verts = mesh.vertices;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 l = root.InverseTransformPoint(mf.transform.TransformPoint(verts[i]));
                    if (!any || l.y > best.y) { best = l; any = true; }
                }
            }
            if (!any) return;
            focus.position = root.TransformPoint(best) - root.up * 0.015f;
        }

        /// <summary>1.14: a pack model on a trunk (new subjects only): its up the bark's normal, its forward up the trunk, its back to the bark, not half inside it.</summary>
        private static void S14PoseOnBark(GameObject go, Vector3 surface, Vector3 normal)
        {
            var t = go.transform;
            t.rotation = Quaternion.LookRotation(Vector3.up, normal);
            if (!TryBounds(go, out Bounds b)) return;
            float halfDepth = Mathf.Abs(normal.x) * b.extents.x + Mathf.Abs(normal.z) * b.extents.z;
            t.position += surface - b.center + normal * halfDepth;
        }

        // ------------------------------------------------------------------ flower drifts and the Nurse Log

        private void S14BuildExtras(Transform group, Transform env, Dictionary<string, NaturalistSubject> subjects, Dictionary<string, RuntimeAnimatorController> controllers,
            S14Context ctx, System.Text.StringBuilder summary, ref int total, ref int generated, ref int extras)
        {
            if (_s.flowerDrifts)
            {
                try { S14Drifts(group, subjects, controllers, summary, ref total, ref generated, ref extras); }
                catch (System.Exception e) { Debug.LogWarning("[WildLens] Small life: the flower drifts were skipped: " + e.Message); }
            }
            try { S14NurseLog(group, env, subjects, controllers, summary, ref total, ref generated, ref extras); }
            catch (System.Exception e) { Debug.LogWarning("[WildLens] Small life: the Nurse Log's small life was skipped: " + e.Message); }
        }

        private NaturalistSubject S14Usable(Dictionary<string, NaturalistSubject> subjects, string id) =>
            subjects.TryGetValue(id, out var s) && s != null && s.count > 0 && HasModel(s) ? s : null;

        /// <summary>One more instance of an existing subject (a drift's flower or insect, the Nurse Log's fungi), its tier drawn from <paramref name="rng"/> by the subject's own share.</summary>
        private MacroSubject S14PlaceExtra(Transform group, NaturalistSubject s, Vector3 surface, System.Random rng, Dictionary<string, RuntimeAnimatorController> controllers,
            ref int total, ref int generated, ref int extras)
        {
            bool pack = s.prefab != null;
            var m = pack ? PlaceModel(group, s, surface, rng, controllers, Vector3.up) : PlaceGenerated(group, s, surface, Vector3.up, rng, true);
            if (m == null) return null;
            if (s.extraWhen != SubjectExtra.None && rng.NextDouble() < s.extraFraction) { m.tier = s.extraWhen; m.hideWhenNotShowing = true; extras++; }
            total++;
            if (!pack) generated++;
            return m;
        }

        private static readonly string[] S14DriftFlowers = { "common_milkweed", "black_eyed_susan", "oxeye_daisy", "canada_goldenrod" };
        private static readonly float[] S14DriftWeights = { 0.25f, 0.3f, 0.25f, 0.2f };
        private static readonly string[] S14DriftInsects = { "monarch_butterfly", "bumble_bee", "honey_bee", "eastern_tiger_swallowtail", "cabbage_white" };

        /// <summary>
        /// Flower drifts (1.14, <c>SliceBuildSettings.flowerDrifts</c>): dense, mixed patches 5 to 8 m across (30 to 40 flowers of milkweed, black-eyed Susan, oxeye
        /// daisy and goldenrod, two thirds of them in the inner half of the radius, 0.3 m apart or more) with six to eight butterflies and bees among them, one per flower, at places a photographer stops: the pond's
        /// meadow, in front of the Meadow Blind, and a sunny Reserve Road verge (with no reserve, one on the Meadow Loop's verge). Each drift has its own stream;
        /// the flowers are more instances of the same subjects, so the field notebook is unchanged.
        /// </summary>
        private void S14Drifts(Transform group, Dictionary<string, NaturalistSubject> subjects, Dictionary<string, RuntimeAnimatorController> controllers,
            System.Text.StringBuilder summary, ref int total, ref int generated, ref int extras)
        {
            var kinds = new List<NaturalistSubject>();
            var weights = new List<float>();
            for (int k = 0; k < S14DriftFlowers.Length; k++)
            {
                var f = S14Usable(subjects, S14DriftFlowers[k]);
                if (f != null) { kinds.Add(f); weights.Add(S14DriftWeights[k]); }
            }
            if (kinds.Count == 0) return;
            var insects = new List<NaturalistSubject>();
            foreach (string id in S14DriftInsects) { var n = S14Usable(subjects, id); if (n != null) insects.Add(n); }

            var anchors = S14DriftAnchors(new System.Random(unchecked(_s.seed * 709 + 41)));
            var parts = new List<string>();
            int flowersTotal = 0, insectsTotal = 0;
            float trailHalf = _s.trailWidth * 0.5f;
            for (int k = 0; k < anchors.Count; k++)
            {
                var (name, centre, R) = anchors[k];
                var rng = new System.Random(unchecked(_s.seed * 709 + 41 + 977 * (k + 1)));
                int target = 30 + rng.Next(11);
                var spots = new List<FlowerSpot>();
                var pending = new List<Vector3>();
                for (int attempt = 0; attempt < target * 10 && pending.Count < target; attempt++)
                {
                    // Two in three within the inner half of the radius, the rest in the ring outside it: a dense heart thinning to the edge.
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                    float r = u < 0.667f ? 0.5f * R * Mathf.Sqrt(v) : R * Mathf.Sqrt(0.25f + 0.75f * v);
                    double pick = rng.NextDouble();
                    Vector3 q = TerrainUtil.Ground(centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
                    if (InKeepOut(q) || PathDistance(q) < trailHalf + 0.5f || TerrainUtil.SlopeDegrees(q) > 18f || CreekDistance(q) < 3f || Forest(q) > 0.45f) continue;
                    bool crowded = false;
                    foreach (var o in pending) if (TerrainUtil.FlatDistance(o, q) < 0.3f) { crowded = true; break; }
                    if (crowded || !S14GroundOk(q, 0.5f)) continue;
                    int kind = S14Weighted(weights, pick);
                    var m = S14PlaceExtra(group, kinds[kind], q, rng, controllers, ref total, ref generated, ref extras);
                    if (m == null) continue;
                    pending.Add(q);
                    S14AddFlower(spots, m, kinds[kind].subjectId);
                }
                foreach (var q in pending) AddKeepOut(q, 0.3f); // thin the tall grass round each stem, after the drift (its own flowers are spaced by the 0.3 m rule)
                int bugs = 0;
                if (insects.Count > 0)
                {
                    int want = 6 + rng.Next(3);
                    for (int j = 0; j < want; j++)
                    {
                        var ins = insects[rng.Next(insects.Count)];
                        if (!TryFlower(rng, spots, FlowerPreference(ins.subjectId), out var on)) break;
                        if (S14PlaceExtra(group, ins, on, rng, controllers, ref total, ref generated, ref extras) != null) bugs++;
                    }
                }
                flowersTotal += pending.Count;
                insectsTotal += bugs;
                parts.Add($"{name}: {pending.Count} flowers, {bugs} insects");
            }
            if (parts.Count > 0)
                summary.Append("\n  Flower drifts: ").Append(parts.Count).Append(" (").Append(flowersTotal).Append(" flowers, ").Append(insectsTotal)
                       .Append(" butterflies and bees; ").Append(string.Join("; ", parts)).Append(")");
        }

        /// <summary>The index <paramref name="u"/> (0 to 1) falls on when the weights are laid end to end.</summary>
        private static int S14Weighted(List<float> weights, double u)
        {
            float sum = 0f;
            foreach (float w in weights) sum += w;
            float acc = 0f;
            for (int i = 0; i < weights.Count; i++)
            {
                acc += weights[i] / sum;
                if (u < acc) return i;
            }
            return weights.Count - 1;
        }

        /// <summary>Where the drifts go: (name, centre, radius 2.5 to 4 m). Each is the best of a fixed number of tries, so the choice repeats.</summary>
        private List<(string name, Vector3 centre, float radius)> S14DriftAnchors(System.Random rng)
        {
            var list = new List<(string, Vector3, float)>();
            bool Fits(Vector3 q, float R)
            {
                if (InKeepOut(q) || TerrainUtil.SlopeDegrees(q) > 12f || CreekDistance(q) < R + 3f || Forest(q) > 0.35f || !S14GroundOk(q, 0.4f)) return false;
                foreach (var (_, c, _) in list) if (TerrainUtil.FlatDistance(c, q) < 25f) return false;
                return true;
            }
            float half = _s.trailWidth * 0.5f;

            // Beside the pond, in its meadow, with a path passing a few metres from the drift's edge.
            var pond = _sites.Find(x => x.kind == DestinationKind.Wetland);
            if (pond != null)
            {
                float R = 2.5f + (float)rng.NextDouble() * 1.5f, best = float.MaxValue;
                Vector3 pick = default;
                for (int i = 0; i < 32; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float dist = PondRadius(pond, pond.centre + dir * pond.water) + R + 2f + (float)rng.NextDouble() * 6f;
                    Vector3 q = TerrainUtil.Ground(pond.centre + dir * dist);
                    if (q.y < pond.waterLevel + 0.15f || !Fits(q, R)) continue;
                    float score = Mathf.Abs(PathDistance(q) - (R + 2.5f));
                    if (score < best) { best = score; pick = q; }
                }
                if (best < 6f) list.Add(("by the pond", pick, R));
            }

            // In front of the Meadow Blind, in its view.
            var blind = _sites.Find(x => x.kind == DestinationKind.ObservationBlind);
            if (blind != null)
            {
                float R = 2.5f + (float)rng.NextDouble() * 1.5f, best = float.MaxValue;
                Vector3 pick = default;
                Vector3 from = blind.structure != Vector3.zero ? blind.structure : blind.centre;
                Vector3 face = TerrainUtil.Flat(blind.facing).sqrMagnitude > 0.01f ? TerrainUtil.Flat(blind.facing).normalized : TerrainUtil.Flat(blind.centre - from).normalized;
                if (face.sqrMagnitude < 0.5f) face = Vector3.forward;
                Vector3 lateral = Vector3.Cross(Vector3.up, face);
                for (int i = 0; i < 32; i++)
                {
                    float along = R + 4f + (float)rng.NextDouble() * 7f, across = ((float)rng.NextDouble() - 0.5f) * 10f;
                    Vector3 q = TerrainUtil.Ground(from + face * along + lateral * across);
                    if (!Fits(q, R) || PathDistance(q) < R * 0.6f + half) continue;
                    float score = Mathf.Abs(across) + Mathf.Abs(along - (R + 6f)) * 0.5f;
                    if (score < best) { best = score; pick = q; }
                }
                if (best < float.MaxValue) list.Add(("by the Meadow Blind", pick, R));
            }

            // A sunny Reserve Road verge: the sunniest of the tries.
            var roads = _tracks.FindAll(t => t != null && t.kind == TrackKind.Road && t.Points.Count > 1);
            if (roads.Count > 0)
            {
                float R = 2.5f + (float)rng.NextDouble() * 1.5f, best = float.MaxValue;
                Vector3 pick = default;
                for (int i = 0; i < 48; i++)
                {
                    var t = roads[rng.Next(roads.Count)];
                    int seg = rng.Next(t.Points.Count - 1);
                    Vector3 c = Vector3.Lerp(t.Points[seg], t.Points[seg + 1], (float)rng.NextDouble());
                    Vector3 dir = TerrainUtil.Flat(t.Points[seg + 1] - t.Points[seg]).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, dir) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                    Vector3 q = TerrainUtil.Ground(c + side * (t.Width * 0.5f + R * 0.6f + 1f + (float)rng.NextDouble() * 3f));
                    if (!Fits(q, R)) continue;
                    float score = Forest(q) + TerrainUtil.SlopeDegrees(q) * 0.01f;
                    if (score < best) { best = score; pick = q; }
                }
                if (best < 0.3f) list.Add(("on a Reserve Road verge", pick, R));
            }

            if (list.Count == 0)
            {
                // No reserve: one on the Meadow Loop's verge.
                float R = 3f;
                for (int i = 0; i < 40; i++)
                {
                    float d = (float)rng.NextDouble() * _trail.Length;
                    Vector3 c = _trail.GetPoint(d), dir = _trail.GetDirection(d);
                    Vector3 side = Vector3.Cross(Vector3.up, dir) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                    Vector3 q = TerrainUtil.Ground(c + side * (_trail.Width * 0.5f + R + 1f));
                    if (!Fits(q, R)) continue;
                    list.Add(("on the Meadow Loop", q, R));
                    break;
                }
            }
            return list;
        }

        private static readonly (string id, int count)[] S14NurseLife = { ("turkey_tail", 3), ("woodland_mushroom", 3), ("haircap_moss", 2), ("woodland_snail", 1) };

        /// <summary>
        /// The Nurse Log (1.14): its dead wood is left out of the lists of every subject placed before 1.14 (they stay put), so it gets its own life here from a private
        /// stream: turkey tails, honey mushrooms (their second tier by the subject's own share), haircap moss and a whitelip snail, at most two of a kind on one piece.
        /// The new subjects that use dead wood (tiger beetles, spotted salamanders beside it, a conk when no trunk is free) may also find it.
        /// </summary>
        private void S14NurseLog(Transform group, Transform env, Dictionary<string, NaturalistSubject> subjects, Dictionary<string, RuntimeAnimatorController> controllers,
            System.Text.StringBuilder summary, ref int total, ref int generated, ref int extras)
        {
            var nurse = FindDeadWood(env, true).FindAll(t => S14InNurseLog(t, env));
            if (nurse.Count == 0) return;
            var rng = new System.Random(unchecked(_s.seed * 733 + 57));
            int placed = 0;
            // Everything else in the Nurse Log's group (its seedlings, their roots, ferns, moss cushions, the root plate, boulders) has no collider to speak of:
            // a fungus must not stand inside one, so their renderer boxes (8 cm wider) are kept clear, as are colliders (S14Clear).
            var clutter = new List<Bounds>();
            var roots = new HashSet<Transform>();
            foreach (var w in nurse)
                for (var x = w; x != null && x != env; x = x.parent)
                    if (x.name.IndexOf("Nurse Log", System.StringComparison.OrdinalIgnoreCase) >= 0) { roots.Add(x); break; }
            foreach (var root in roots)
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (r == null) continue;
                    bool onWood = false;
                    foreach (var w in nurse) if (r.transform.IsChildOf(w)) { onWood = true; break; }
                    if (onWood) continue;
                    var bb = r.bounds;
                    bb.Expand(0.16f);
                    clutter.Add(bb);
                }
            bool Clear(Vector3 q)
            {
                foreach (var bb in clutter) if (bb.Contains(q + Vector3.up * 0.03f)) return false;
                return S14Clear(q, 0.2f);
            }
            foreach (var (id, count) in S14NurseLife)
            {
                var s = S14Usable(subjects, id);
                if (s == null) continue;
                var onLog = new Dictionary<Transform, int>();
                int done = 0;
                for (int attempt = 0; attempt < count * 4 && done < count; attempt++)
                {
                    if (!TryDeadWood(rng, nurse, onLog, out var p)) break;
                    if (!Clear(p)) continue; // the piece keeps the count TryDeadWood gave it: two of a kind at most, tried or not
                    done++;
                    if (S14PlaceExtra(group, s, p, rng, controllers, ref total, ref generated, ref extras) != null) placed++;
                }
            }
            if (placed > 0) summary.Append("\n  The Nurse Log: ").Append(placed).Append(" (turkey tail, honey mushroom, haircap moss, whitelip snail on its ").Append(nurse.Count).Append(" pieces of wood)");
        }
    }
}
