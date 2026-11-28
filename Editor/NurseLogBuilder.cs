using System.Collections.Generic;
using UnityEngine;
using WildLens.Core;
using WildLens.Environment;

namespace WildLens.EditorTools
{
    /// <summary>
    /// 1.14: The Nurse Log (part of <see cref="VegetationBuilder"/>; planned after the Old Cabin Ruins in the late geography step,
    /// built after them). An ancient giant fallen in the deep woods, far from any path: a mossy trunk 14–18 m long and 1.1–1.4 m
    /// thick lying along the contour, slightly sunk, a torn root plate (a ragged earth disc about 3 m across with stubby roots)
    /// standing at its foot, the trunk broken into two or three lengths toward the crown, and a row of seedlings and ferns growing
    /// out of its back. A smaller log lies beside it, two old stumps and a few boulders nearby. No sign, no marker: found and named
    /// once, like the other hidden places.
    ///
    /// It is a macro destination. MacroBuilder.FindDeadWood finds dead wood by name anywhere under the environment, and
    /// MacroBuilder.TryDeadWood samples a log by casting rays down along the long axis of its renderers' world bounds onto its own
    /// collider. A 16 m trunk lying diagonally would make that box huge and most rays would miss, so each length is built as
    /// sections of at most ~3 m, each its own "Mossy Log" with its own renderer and a MeshCollider of exactly the drawn surface:
    /// the rays land on the moss, and the fallback (the top centre of the box) lies on the trunk's top within a few centimetres.
    /// Seedlings, ferns and roots are siblings, never children, of the sections, so no ray can land on them.
    ///
    /// Random numbers: the plan draws from its own stream (dimensions first, a fixed number of draws; the site search draws
    /// nothing); the build swaps the builder's stream for a second private one while it runs (PlaceArt, Pick, the tree and kit
    /// helpers all draw from it), so no place built before moves. The site is registered in the hidden-place keep-out list only
    /// after every older place has been planned.
    ///
    /// Numbers (r = trunk radius 0.55–0.7 m at the root, 0.74–0.8 of that at the crown end):
    ///   axis height     fitted line through the lowest ground under the trunk (centre and ±r/2 either side), lowered until the
    ///                   worst-case underside (axis − 0.82 r: the mesh's flattened underside, 0.9 r, less its ±8.5% lumps; measured
    ///                   0.90 r outside Unity) is 8 cm below the ground everywhere. Nominal sink 0.08 + 0.08 r ≈ 13 cm at the
    ///                   tightest sample; a length whose ground leaves it buried more than 0.25 m anywhere (a bump: the thin end never low enough to step onto), or pitched
    ///                   over 9°, is rejected, so it can neither float nor bridge a dip.
    ///   top             axis + 1.07 r (lumps and moss) ≈ ground + 0.98 m (r 0.55) to 1.27 m (r 0.7): chest height, not climbable.
    ///   root plate      radius 1.45–1.65 m (rim 0.81–1.19 of that), 0.5 m thick, its lowest point 0.35 m in the ground. Its
    ///                   centre stands about 0.75 m above the trunk's axis; the trunk end (flared to 1.22 r) is checked to lie
    ///                   inside the rim at every angle, and the plate is lowered in 10 cm steps until it does. The trunk end runs
    ///                   0.2–0.37 m into the plate's back, so there is no gap.
    ///   seedlings       0.5–2.4 m tall, 1.3–2.2 m apart along the tops of the first two lengths, set 4 cm into the moss.
    /// </summary>
    public partial class VegetationBuilder
    {
        private class R14LogPiece
        {
            public Vector3 start, dir;   // start: the axis start (x, z); dir: horizontal, root end to crown end
            public float horiz;          // horizontal length
            public float a, b;           // axis height = a + b · h (h: horizontal metres from start)
            public float rStart, rEnd, flare, raggedStart, raggedEnd, burial;
            public float Slope3 => Mathf.Sqrt(1f + b * b);
            public float Length3 => horiz * Slope3;
            public Vector3 Axis(float h) => new Vector3(start.x + dir.x * h, a + b * h, start.z + dir.z * h);
            public Vector3 Ground(float h) => TerrainUtil.Ground(new Vector3(start.x + dir.x * h, 0f, start.z + dir.z * h));
            public Vector3 Along => new Vector3(dir.x, b, dir.z).normalized;
            /// <summary>The nominal radius h metres along (with the root flare): the mesh's own taper, at t ≈ h (pitch under 9°: under 1.3% apart).</summary>
            public float RadiusAt(float h)
            {
                float r = Mathf.Lerp(rStart, rEnd, Mathf.Clamp01(h / Mathf.Max(0.01f, horiz)));
                float f = 1f - h / 1.6f;
                if (flare > 0f && f > 0f) r *= 1f + flare * f * f;
                return r;
            }
        }

        private class R14NurseLogPlan
        {
            public Vector3 centre, side;
            public float length, r0, r1, plateR, pathDistance;
            public int meshSeed;
            public List<R14LogPiece> pieces;
            // Measurements drawn once (the layout for any site is a function of these).
            public float[] frac, gaps, yaws, lats;
            public R14LogPiece First => pieces[0];
        }

        private R14NurseLogPlan _r14NurseLog;
        private bool _r14Planned;
        private List<string> _r14Notes;

        // ================================================================== plan

        /// <summary>Called by PlanCabin after the cabin is planned (every older place is planned by then). Draws only from its own stream.</summary>
        private void R14PlanNurseLog(List<string> notes)
        {
            _r14Planned = true;
            _r14Notes = notes;
            _r14NurseLog = null;
            var rng = new System.Random(_s.seed * 6151 + 1409);
            float D(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            var plan = new R14NurseLogPlan();
            plan.length = D(14f, 18f);
            plan.r0 = D(0.55f, 0.7f);
            plan.r1 = plan.r0 * D(0.74f, 0.8f);
            plan.plateR = D(1.45f, 1.65f);
            int count = rng.NextDouble() < 0.3 ? 2 : 3;
            if (count == 2) { float f0 = D(0.55f, 0.65f); plan.frac = new[] { f0, 1f - f0 }; }
            else { float f0 = D(0.42f, 0.5f), f1 = D(0.28f, 0.34f); plan.frac = new[] { f0, f1, 1f - f0 - f1 }; }
            plan.gaps = new float[count];
            plan.yaws = new float[count];
            plan.lats = new float[count];
            for (int k = 0; k < count; k++) { plan.gaps[k] = D(0.25f, 0.6f); plan.yaws[k] = k == 0 ? 0f : D(-5f, 5f); plan.lats[k] = k == 0 ? 0f : D(-0.25f, 0.25f); }
            plan.meshSeed = rng.Next(1, 100000);

            // Older rocks, logs and stumps (what MacroBuilder.FindRocks / FindDeadWood list, in hierarchy order): the place is never sited
            // within 8 m of one, nor with one in the viewpoint's cone, so the build deletes none of them and no older small life moves.
            var older = R14OlderWoodAndRock();
            Vector3 tPos = _terrain.transform.position, size = _terrain.terrainData.size;
            float half = plan.length * 0.5f, best = float.MinValue;
            List<R14LogPiece> bestPieces = null;
            Vector3 bestCentre = Vector3.zero, bestDir = Vector3.forward;
            float bestPd = 0f;
            for (float x = tPos.x + 45f; x < tPos.x + size.x - 45f; x += 8f)
            for (float z = tPos.z + 45f; z < tPos.z + size.z - 45f; z += 8f)
            {
                Vector3 p = TerrainUtil.Ground(new Vector3(x, 0f, z));
                if (TerrainUtil.FlatDistance(p, _loop.center) > _s.reserveReach + 20f || LoopRadius(p) < 1.3f) continue;
                float slope = TerrainUtil.SlopeDegrees(p);
                if (slope > 9f) continue;
                // Distance is 1-Lipschitz, so the middle's distance less half the length (and 4 m for the stumps and stones beside it)
                // bounds every point of the place: everything is at least 45 m from every path.
                float pd = PathDistance(p);
                if (pd < 45f + half + 4f || WaterDistance(p) < 18f + half || InKeepOut(p)) continue;
                // 1.14 review: WildlifeSpawner.FindHome tests the nearest tree for candidates up to about 67 m from the Meadow Loop, on the
                // shared stream. Trees are cleared here, so the whole place stays beyond that reach, or older animals could move.
                if (_trail != null && _trail.DistanceToTrail(p) < 68f + half + 4f) continue;
                float forest = Forest(p);
                if (forest < 0.5f || MaxSlope(p, 8f) > 12f) continue;
                if (NearSite(p, 40f + half) || NearHiddenPlace(p, 50f + half)) continue;
                var near = new List<Vector3>();
                foreach (var q in older) if (TerrainUtil.FlatDistance(q, p) < half + 14f) near.Add(q);
                Vector3 fn = TerrainUtil.Flat(TerrainUtil.SampleNormal(p));
                Vector3 contour = fn.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, fn.normalized) : Vector3.forward;
                float[] offsets = slope < 2f ? new[] { 0f, 30f, 60f, 90f, 120f, 150f } : new[] { 0f, 15f, -15f, 30f, -30f };
                foreach (float off in offsets)
                foreach (float sgn in new[] { 1f, -1f })
                {
                    Vector3 d = (Quaternion.Euler(0f, off, 0f) * contour) * sgn;
                    var pieces = R14Layout(plan, p, d);
                    float worstBurial = 0f, worstPitch = 0f;
                    bool ok = true;
                    foreach (var pc in pieces)
                    {
                        if (!R14Fit(pc, 13f)) { ok = false; break; }
                        worstBurial = Mathf.Max(worstBurial, pc.burial);
                        worstPitch = Mathf.Max(worstPitch, Mathf.Abs(Mathf.Atan(pc.b) * Mathf.Rad2Deg));
                    }
                    if (!ok || TerrainUtil.SlopeDegrees(pieces[0].Ground(0f)) > 12f) continue;
                    R14View(pieces[0], R14Uphill(p, Vector3.Cross(Vector3.up, pieces[0].dir)), out Vector3 eyeG, out Vector3 look);
                    foreach (var q in near)
                    {
                        if (R14InView(q, eyeG, look)) { ok = false; break; }
                        foreach (var pc in pieces) if (R14SegDist(q, pc.start, pc.start + pc.dir * pc.horiz) < 8f) { ok = false; break; }
                        if (!ok) break;
                    }
                    if (!ok) continue;
                    float score = forest * 4f + Mathf.Min(pd, 110f) * 0.02f - Mathf.Max(0f, pd - 110f) * 0.05f
                                  - worstBurial * 4f - worstPitch * 0.15f - slope * 0.1f - Mathf.Abs(off) * 0.01f;
                    if (score > best) { best = score; bestPieces = pieces; bestCentre = p; bestDir = d; bestPd = pd; }
                }
            }
            if (bestPieces == null) { notes.Add("no Nurse Log (no gentle ground in deep woods 45 m from every path)"); return; }
            plan.centre = bestCentre;
            plan.side = Vector3.Cross(Vector3.up, bestDir);
            plan.pieces = bestPieces;
            plan.pathDistance = bestPd - half;
            _r14NurseLog = plan;
            _newHidden.Add((bestCentre, half + 4f)); // registered last: no older place's choice can see it
        }

        /// <summary>The lengths for a trunk centred at <paramref name="c"/> lying along <paramref name="d"/> (root end at c − d·L/2). No random draws.</summary>
        private static List<R14LogPiece> R14Layout(R14NurseLogPlan plan, Vector3 c, Vector3 d)
        {
            int count = plan.frac.Length;
            float gapsTotal = 0f;
            for (int k = 0; k < count - 1; k++) gapsTotal += plan.gaps[k];
            float usable = plan.length - gapsTotal, u = 0f;
            Vector3 at = TerrainUtil.Flat(c - d * plan.length * 0.5f), pd = d;
            var list = new List<R14LogPiece>();
            for (int k = 0; k < count; k++)
            {
                if (k > 0)
                {
                    pd = Quaternion.Euler(0f, plan.yaws[k], 0f) * pd;
                    at += Vector3.Cross(Vector3.up, pd) * plan.lats[k];
                }
                float horiz = usable * plan.frac[k];
                var pc = new R14LogPiece
                {
                    start = at, dir = pd.normalized, horiz = horiz,
                    rStart = Mathf.Lerp(plan.r0, plan.r1, u / usable),
                    rEnd = Mathf.Lerp(plan.r0, plan.r1, (u + horiz) / usable),
                    flare = k == 0 ? 0.22f : 0f,
                    raggedStart = k == 0 ? 0f : 0.3f,
                    raggedEnd = k == count - 1 ? 0.4f : 0.3f,
                };
                list.Add(pc);
                u += horiz;
                at += pd.normalized * (horiz + plan.gaps[k]);
            }
            return list;
        }

        /// <summary>
        /// Fits a straight length to the ground (see the class notes): false when it would be pitched over 9°, buried over 0.25 m by a
        /// bump, or lie on ground steeper than <paramref name="maxSlope"/> or in a keep-out.
        /// </summary>
        private bool R14Fit(R14LogPiece pc, float maxSlope)
        {
            int n = Mathf.Max(4, Mathf.CeilToInt(pc.horiz / 0.5f));
            var hs = new float[n + 1];
            var gs = new float[n + 1];
            var rs = new float[n + 1];
            Vector3 side = Vector3.Cross(Vector3.up, pc.dir);
            float mh = 0f, mg = 0f;
            for (int i = 0; i <= n; i++)
            {
                float h = pc.horiz * i / n;
                Vector3 q = new Vector3(pc.start.x + pc.dir.x * h, 0f, pc.start.z + pc.dir.z * h);
                float r = pc.RadiusAt(h);
                if (TerrainUtil.SlopeDegrees(q) > maxSlope || (i % 3 == 0 && InKeepOut(q))) return false;
                hs[i] = h;
                rs[i] = r;
                gs[i] = Mathf.Min(TerrainUtil.SampleHeight(q), Mathf.Min(TerrainUtil.SampleHeight(q + side * r * 0.5f), TerrainUtil.SampleHeight(q - side * r * 0.5f)));
                mh += h; mg += gs[i];
            }
            mh /= n + 1; mg /= n + 1;
            float cov = 0f, varh = 0f;
            for (int i = 0; i <= n; i++) { cov += (hs[i] - mh) * (gs[i] - mg); varh += (hs[i] - mh) * (hs[i] - mh); }
            float b = varh > 1e-6f ? cov / varh : 0f;
            if (Mathf.Atan(Mathf.Abs(b)) * Mathf.Rad2Deg > 9f) return false;
            float a = mg - b * mh;
            float c = float.MaxValue;
            for (int i = 0; i <= n; i++) c = Mathf.Min(c, gs[i] - 0.08f + 0.82f * rs[i] - (a + b * hs[i]));
            a += c;
            float burial = 0f;
            for (int i = 0; i <= n; i++) burial = Mathf.Max(burial, gs[i] - (a + b * hs[i] - 0.9f * rs[i]));
            if (burial > 0.25f) return false; // 1.14 review: was 0.48 (the thin crown end, r ≈ 0.45, could sink to under 0.4 m high)
            pc.a = a; pc.b = b; pc.burial = burial;
            return true;
        }

        // ================================================================== build

        /// <summary>
        /// Called at the end of BuildCabinRuins (or, with no cabin, of BuildSkunkAtMeadowEdge), after every older place is built.
        /// Builds the Nurse Log if it was planned, and the chipmunks' residences at the Fern Glade and the Hidden Overlook's rocks.
        /// </summary>
        private void R14BuildNurseLog(Transform hidden)
        {
            if (!_r14Planned || hidden == null) return;
            _r14Planned = false;
            var shared = _rng;
            _rng = new System.Random(_s.seed * 6151 + 2417); // private: PlaceArt, Pick, KitTree, Conifer… draw from this, so nothing else moves
            try
            {
                // 1.14 residents only (numbered apart by the spawner's third late-stream set): no existing place number moves.
                if (_fernGlade.HasValue) Residence(hidden, "Fern glade chipmunk", TerrainUtil.Ground(_fernGlade.Value), 4f, "eastern_chipmunk");
                var perch = hidden.Find("Overlook Perch"); // the Hidden Overlook's cairn (DiscoveryBuilder)
                if (perch != null) Residence(hidden, "Overlook rocks chipmunk", TerrainUtil.Ground(perch.position), 1.5f, "eastern_chipmunk");
                if (_r14NurseLog != null) R14BuildNurseLogNow(hidden, _r14NurseLog);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[WildLens] Reserve: the Nurse Log stopped part-way (rebuild to retry): " + e);
                _r14Notes?.Add("the Nurse Log stopped part-way (see the warning)");
            }
            finally { _rng = shared; }
        }

        private void R14BuildNurseLogNow(Transform hidden, R14NurseLogPlan pl)
        {
            var pieces = pl.pieces;
            var first = pl.First;
            Vector3 dir0 = first.dir, side0 = Vector3.Cross(Vector3.up, dir0);
            Vector3 rootBase = first.Ground(0f);
            Vector3 mid = pieces[pieces.Count > 2 ? 1 : 0].Ground(pieces[pieces.Count > 2 ? 1 : 0].horiz * 0.5f);
            // Uphill side (the viewpoint looks down onto the trunk's back from there); the sunny side faces south (−Z).
            float uphill = R14Uphill(pl.centre, side0);
            float sunny = side0.z <= 0f ? 1f : -1f;

            // ---- decide where everything goes (before clearing, so the clearing covers it)
            float maxR = pl.r0;
            float DistToTrunk(Vector3 p)
            {
                float best = float.MaxValue;
                foreach (var pc in pieces) best = Mathf.Min(best, R14SegDist(p, pc.start, pc.start + pc.dir * pc.horiz));
                return best;
            }

            // The viewpoint: uphill, 5.5 m off the trunk's first length, looking down onto its back with the root plate in frame.
            R14View(first, uphill, out Vector3 eyeGround, out Vector3 lookAt); // the same as the plan checked

            // The smaller log beside the giant: angled 25–50° off it, on the downhill side first, its near end 0.7 m clear.
            R14LogPiece cross = null;
            {
                var refPiece = pieces[pieces.Count > 2 ? 1 : 0];
                float hRef = refPiece.horiz * R(0.3f, 0.7f), len = R(4.5f, 6.5f), rad = R(0.2f, 0.27f), ang = R(25f, 50f);
                foreach (float sgn in new[] { -uphill, uphill })
                {
                    Vector3 sideDir = Vector3.Cross(Vector3.up, refPiece.dir) * sgn;
                    Vector3 e = Quaternion.Euler(0f, ang * sgn, 0f) * refPiece.dir;
                    float lateral = Vector3.Dot(e, sideDir);
                    if (lateral < 0f) e = Quaternion.Euler(0f, -2f * ang * sgn, 0f) * e; // lean away from the trunk, not across it
                    lateral = Mathf.Abs(Vector3.Dot(e, sideDir));
                    Vector3 c = TerrainUtil.Flat(refPiece.start + refPiece.dir * hRef) + sideDir * (maxR + rad + 0.7f + len * 0.5f * lateral);
                    var pc = new R14LogPiece { start = c - e * len * 0.5f, dir = e.normalized, horiz = len, rStart = rad, rEnd = rad * 0.9f, raggedStart = 0.15f, raggedEnd = 0.2f };
                    bool clear = true;
                    foreach (var mp in pieces)
                        if (R14SegSegDist(pc.start, pc.start + pc.dir * len, mp.start, mp.start + mp.dir * mp.horiz) < maxR * 1.1f + rad + 0.3f) clear = false;
                    if (TerrainUtil.FlatDistance(c, rootBase) < pl.plateR + len * 0.5f + 0.4f) clear = false;
                    if (R14SegDist(eyeGround, pc.start, pc.start + pc.dir * len) < rad + 1.5f) clear = false; // not across the viewpoint
                    if (!clear || !R14Fit(pc, 16f)) continue;
                    cross = pc;
                    break;
                }
            }
            float DistToCross(Vector3 p) => cross == null ? float.MaxValue : R14SegDist(p, cross.start, cross.start + cross.dir * cross.horiz);

            var stumpSpots = new List<Vector3>();
            for (int i = 0; i < 6 && stumpSpots.Count < 2; i++)
            {
                float s = stumpSpots.Count == 0 ? uphill : -uphill;
                Vector3 q = TerrainUtil.Ground(mid + side0 * s * (maxR + R(2.5f, 5f)) + dir0 * R(-4f, 4f));
                if (DistToTrunk(q) < maxR * 1.2f + 1f || DistToCross(q) < 1.3f || TerrainUtil.SlopeDegrees(q) > 15f || InKeepOut(q)) continue;
                if (TerrainUtil.FlatDistance(q, rootBase) < pl.plateR + 1f) continue;
                if (stumpSpots.Count > 0 && TerrainUtil.FlatDistance(q, stumpSpots[0]) < 3f) continue;
                if (TerrainUtil.FlatDistance(q, eyeGround) < 2f) continue;
                stumpSpots.Add(q);
            }

            var stoneSpots = new List<Vector3>();
            {
                Vector3 s1 = TerrainUtil.Ground(TerrainUtil.Flat(rootBase) + dir0 * 0.6f - side0 * uphill * (pl.plateR + 0.7f));
                Vector3 s2 = TerrainUtil.Ground(TerrainUtil.Flat(pieces[pieces.Count - 1].start + pieces[pieces.Count - 1].dir * pieces[pieces.Count - 1].horiz * 0.6f)
                                                 + side0 * uphill * (maxR + R(1.2f, 2.5f)));
                foreach (var q in new[] { s1, s2 })
                    if (DistToTrunk(q) > maxR * 1.2f + 0.6f && DistToCross(q) > 1f && TerrainUtil.FlatDistance(q, eyeGround) > 2f && !InKeepOut(q))
                    {
                        bool near = false;
                        foreach (var st in stumpSpots) if (TerrainUtil.FlatDistance(q, st) < 1.4f) near = true;
                        if (!near) stoneSpots.Add(q);
                    }
            }

            // ---- clear what stood there (trees and bushes only: never rocks or logs, which older small life chooses from), then build
            int cleared = R14Clear(p =>
            {
                if (DistToTrunk(p) < maxR * 1.22f + 1.4f) return true;
                if (TerrainUtil.FlatDistance(p, rootBase) < pl.plateR + 1.2f) return true;
                if (DistToCross(p) < 1.1f) return true;
                foreach (var q in stumpSpots) if (TerrainUtil.FlatDistance(p, q) < 1.2f) return true;
                foreach (var q in stoneSpots) if (TerrainUtil.FlatDistance(p, q) < 1.2f) return true;
                return TerrainUtil.FlatDistance(p, eyeGround) < 1.2f;
            });
            cleared += R14Clear(p => R14InView(p, eyeGround, lookAt)); // trees and bushes only (ClearCone would take rocks too)

            var group = new GameObject("The Nurse Log").transform;
            group.SetParent(hidden, false);
            group.position = pl.centre;

            var bark = Pick(_bark);
            var moss = GeneratedAssets.Material("NurseLogMoss", Color.white, 0.04f, GeneratedAssets.LoadOrCreate("T_NurseLogMoss", () =>
                GeneratedAssets.NoiseTexture(128, new Color(0.15f, 0.23f, 0.07f), new Color(0.34f, 0.44f, 0.13f), 7f, 1401, 0.05f, new Color(0.55f, 0.58f, 0.25f))));
            var heart = GeneratedAssets.Material("NurseLogHeartwood", Color.white, 0.05f, GeneratedAssets.LoadOrCreate("T_NurseLogHeartwood", () =>
                GeneratedAssets.NoiseTexture(128, new Color(0.3f, 0.19f, 0.11f), new Color(0.5f, 0.34f, 0.2f), 9f, 1402, 0.04f, new Color(0.2f, 0.12f, 0.08f))));
            var soil = GeneratedAssets.Material("NurseLogRootSoil", Color.white, 0.03f, GeneratedAssets.LoadOrCreate("T_NurseLogSoil", () =>
                GeneratedAssets.NoiseTexture(128, new Color(0.16f, 0.11f, 0.07f), new Color(0.29f, 0.21f, 0.14f), 8f, 1403, 0.1f, new Color(0.45f, 0.42f, 0.38f))));
            var limb = GeneratedAssets.LoadOrCreate("Mesh_FrustumLimb", () => ProceduralMeshes.Frustum(8, 0.4f)); // the trees' own limb mesh
            var mats = new[] { bark, moss, heart };

            // ---- the trunk: each length as ~3 m sections named "Mossy Log" (see the class notes)
            var sections = new List<(R14LogPiece pc, float from, float to, MeshCollider col)>();
            int deadWood = 0;
            for (int k = 0; k < pieces.Count; k++)
            {
                var pc = pieces[k];
                var lengthGroup = new GameObject($"Trunk Length {k + 1}").transform;
                lengthGroup.SetParent(group, false);
                float L3 = pc.Length3;
                int nSec = Mathf.Max(1, Mathf.CeilToInt(L3 / 3f));
                Quaternion rot = Quaternion.LookRotation(pc.Along, Vector3.up);
                Vector3 origin = pc.Axis(0f);
                for (int s = 0; s < nSec; s++)
                {
                    float from = L3 * s / nSec, to = L3 * (s + 1) / nSec;
                    var mesh = GeneratedAssets.Save(ProceduralMeshes.FallenTrunk(pl.meshSeed + k * 31, L3, pc.rStart, pc.rEnd, pc.flare, pc.raggedStart, pc.raggedEnd, from, to),
                        $"Mesh_NurseLog{k}_{s}");
                    var sec = new GameObject("Mossy Log"); // MacroBuilder.FindDeadWood finds it by this name
                    sec.transform.SetParent(lengthGroup, false);
                    sec.transform.SetPositionAndRotation(origin + pc.Along * ((from + to) * 0.5f), rot);
                    sec.AddComponent<MeshFilter>().sharedMesh = mesh;
                    sec.AddComponent<MeshRenderer>().sharedMaterials = mats;
                    var col = sec.AddComponent<MeshCollider>();
                    col.sharedMesh = mesh;
                    AddFeature(sec, FeatureKind.Log, (to - from) * 0.5f, pc.RadiusAt((from + to) * 0.5f / pc.Slope3) * 2f);
                    MakeStatic(sec);
                    sections.Add((pc, from, to, col));
                    deadWood++;
                }
            }

            // ---- the root plate: standing at the foot, front (+Z) facing away from the trunk, its bottom 0.35 m in the ground
            float thick = 0.5f;
            var plateMesh = GeneratedAssets.Save(ProceduralMeshes.RootPlate(pl.meshSeed + 7, pl.plateR, thick), "Mesh_NurseLogRootPlate");
            Vector3 plateAt = TerrainUtil.Flat(first.start) - dir0 * 0.05f;
            float gmin = float.MaxValue;
            for (float x = -1f; x <= 1.01f; x += 0.5f)
                foreach (float along in new[] { -0.3f, 0f, 0.3f })
                    gmin = Mathf.Min(gmin, TerrainUtil.SampleHeight(plateAt + side0 * x + dir0 * along));
            float plateY = gmin - 0.35f - plateMesh.bounds.min.y;
            // The trunk's end (flared 1.22, lumps 1.085) must lie inside the rim at every angle; lower the plate until it does.
            float endR = first.RadiusAt(0f) * 1.085f, axis0 = first.a;
            for (int step = 0; step < 8; step++)
            {
                bool inside = true;
                for (int i = 0; i < 16 && inside; i++)
                {
                    float a = i / 16f * Mathf.PI * 2f;
                    float lx = Mathf.Cos(a) * endR, ly = axis0 + Mathf.Sin(a) * endR - plateY; // plate-local (x = −side: the plate faces −dir)
                    float th = Mathf.Atan2(ly, -lx);
                    if (Mathf.Sqrt(lx * lx + ly * ly) > ProceduralMeshes.RootPlateRim(pl.meshSeed + 7, pl.plateR, th) - 0.05f) inside = false;
                }
                if (inside) break;
                plateY -= 0.1f;
            }
            var plate = new GameObject("Root Plate");
            plate.transform.SetParent(group, false);
            plate.transform.SetPositionAndRotation(new Vector3(plateAt.x, plateY, plateAt.z), Quaternion.LookRotation(-dir0, Vector3.up));
            plate.AddComponent<MeshFilter>().sharedMesh = plateMesh;
            plate.AddComponent<MeshRenderer>().sharedMaterial = soil;
            plate.AddComponent<MeshCollider>().sharedMesh = plateMesh;
            // Stubby torn roots round the rim (not the buried lower third) and out of the torn face, and two stones the roots lifted.
            for (int i = 0; i < 12; i++)
            {
                float th = i / 12f * Mathf.PI * 2f + R(-0.2f, 0.2f);
                if (Mathf.Sin(th) < -0.35f) continue;
                float rim = ProceduralMeshes.RootPlateRim(pl.meshSeed + 7, pl.plateR, th);
                var at = new Vector3(Mathf.Cos(th) * rim * 0.9f, Mathf.Sin(th) * rim * 0.9f, R(-0.15f, 0.15f));
                var rd = new Vector3(Mathf.Cos(th), Mathf.Sin(th), R(-0.5f, 0.2f));
                float rr = R(0.05f, 0.11f);
                MeshPart("Root", plate.transform, limb, bark, at, new Vector3(rr, R(0.35f, 0.95f), rr), Quaternion.FromToRotation(Vector3.up, rd));
            }
            for (int i = 0; i < 5; i++)
            {
                float th = R(-0.3f, Mathf.PI + 0.3f), rf = R(0.25f, 0.75f) * pl.plateR;
                var at = new Vector3(Mathf.Cos(th) * rf, Mathf.Sin(th) * rf, thick * 0.5f + 0.1f);
                float rr = R(0.04f, 0.08f);
                MeshPart("Root", plate.transform, limb, bark, at, new Vector3(rr, R(0.3f, 0.7f), rr),
                    Quaternion.FromToRotation(Vector3.up, new Vector3(R(-0.4f, 0.4f), R(-0.6f, 0.1f), 1f)));
            }
            for (int i = 0; i < 2; i++)
            {
                float sz = R(0.3f, 0.5f), sx = R(-0.7f, 0.7f), sy = -pl.plateR * R(0.35f, 0.6f);
                float ff = Mathf.Min(1f, Mathf.Sqrt(sx * sx + sy * sy) / pl.plateR);
                float face = thick * 0.5f + 0.2f * pl.plateR * (1f - ff * ff); // the domed front face there (RootPlateData)
                MeshPart("Root Stone", plate.transform, Pick(_rocks), Pick(_stone), new Vector3(sx, sy, face - sz * 0.15f), // about two thirds proud
                    new Vector3(sz, sz * 0.7f, sz * 0.8f), Quaternion.Euler(R(0f, 30f), R(0f, 360f), R(0f, 30f)));
            }
            MakeStatic(plate);

            // ---- seedlings, their roots and ferns on the trunk's back (found on the real collider)
            Physics.SyncTransforms();
            bool Surface(R14LogPiece pc, float h, float angleDeg, out Vector3 point, out Vector3 normal)
            {
                point = default; normal = Vector3.up;
                float t = h * pc.Slope3;
                MeshCollider col = null;
                foreach (var s in sections) if (s.pc == pc && t >= s.from && t <= s.to) col = s.col;
                if (col == null) return false;
                Quaternion rot = Quaternion.LookRotation(pc.Along, Vector3.up);
                Vector3 axis = pc.Axis(h);
                Vector3 outDir = rot * new Vector3(Mathf.Cos(angleDeg * Mathf.Deg2Rad), Mathf.Sin(angleDeg * Mathf.Deg2Rad), 0f);
                float r = pc.RadiusAt(h);
                if (!col.Raycast(new Ray(axis + outDir * (r * 2f + 0.3f), -outDir), out RaycastHit hit, r * 2f + 0.3f)) return false;
                point = hit.point; normal = hit.normal;
                return true;
            }

            int seedlings = 0;
            for (int k = 0; k < Mathf.Min(2, pieces.Count); k++)
            {
                var pc = pieces[k];
                for (float h = k == 0 ? 1.8f : 0.9f; h < pc.horiz - 0.9f && seedlings < 7; h += R(1.3f, 2.2f))
                {
                    if (!Surface(pc, h, 90f + R(-14f, 14f), out Vector3 top, out Vector3 nrm)) continue;
                    float target = seedlings < 2 ? R(1.6f, 2.4f) : R(0.5f, 1.6f);
                    GameObject sap = null;
                    if (HasKitTrees && KitTreeOptions(TreeRole.Young).Count > 0) sap = KitTree(TreeRole.Young, group, top);
                    if (sap == null) sap = R() < 0.75f ? Conifer(group, top) : Deciduous(group, top); // mostly hemlock-like, as on real nurse logs
                    float k2 = target / Mathf.Max(0.5f, RenderedHeight(sap));
                    sap.transform.localScale *= k2;
                    sap.transform.position = top - nrm * 0.04f;
                    sap.name = "Seedling";
                    // No EnvironmentFeature: a seedling on a log is not a tree for the wildlife's nearest-tree tests.
                    foreach (var fe in sap.GetComponentsInChildren<EnvironmentFeature>()) Object.DestroyImmediate(fe);
                    MakeStaticExceptSway(sap);
                    AddDistanceCull(sap, 0.012f);
                    seedlings++;
                    // The bigger ones send roots down the log's flanks to the ground, as real nurse-log trees do.
                    if (target < 1.1f) continue;
                    foreach (float sgn in new[] { 1f, -1f })
                    {
                        float rr = R(0.018f, 0.032f), hh = h;
                        Vector3? prev = top;
                        foreach (float ang in new[] { 55f, 20f, -12f })
                        {
                            hh += R(-0.12f, 0.12f);
                            float a = 90f + sgn * (90f - ang);
                            if (!Surface(pc, hh, a, out Vector3 q, out Vector3 qn)) break;
                            if (q.y < TerrainUtil.SampleHeight(q) - 0.02f) break;
                            Vector3 from = prev.Value, d = q - from;
                            if (d.sqrMagnitude < 1e-4f) continue;
                            MeshPart("Seedling Root", group, limb, bark, group.InverseTransformPoint(from + qn * rr * 0.6f), new Vector3(rr, d.magnitude + 0.04f, rr),
                                Quaternion.FromToRotation(Vector3.up, d));
                            prev = q;
                            rr *= 0.8f;
                        }
                        // The last stretch: from the flank straight down into the ground beside the log.
                        Vector3 outFlat = Vector3.Cross(Vector3.up, pc.dir) * -sgn;
                        Vector3 foot = TerrainUtil.Ground(prev.Value + outFlat * 0.2f) - Vector3.up * 0.03f;
                        Vector3 down = foot - prev.Value;
                        if (down.y < -0.05f && down.magnitude < 1.2f)
                            MeshPart("Seedling Root", group, limb, bark, group.InverseTransformPoint(prev.Value), new Vector3(rr, down.magnitude, rr),
                                Quaternion.FromToRotation(Vector3.up, down));
                    }
                }
            }
            // Ferns and moss cushions between the seedlings (ferns from the bundled scans or the Environment Kit; cushions always).
            for (int i = 0; i < 9; i++)
            {
                var pc = pieces[i % pieces.Count];
                if (!Surface(pc, R(0.6f, pc.horiz - 0.6f), 90f + R(-28f, 28f), out Vector3 top, out Vector3 nrm)) continue;
                if (i % 3 != 2 && _artFerns.Count > 0) PlaceArt(_artFerns, group, top, R(0.35f, 0.6f), 0.05f, 10f);
                else MeshPart("Moss Cushion", group, Pick(_rocks), moss, group.InverseTransformPoint(top - nrm * 0.03f),
                    new Vector3(R(0.25f, 0.45f), R(0.08f, 0.14f), R(0.22f, 0.4f)), Quaternion.FromToRotation(Vector3.up, nrm) * Quaternion.Euler(0f, R(0f, 360f), 0f));
            }
            if (_artFerns.Count > 0)
            {
                // One on the root plate's top edge.
                var ray = new Ray(new Vector3(plateAt.x, plateY + pl.plateR * 1.5f, plateAt.z), Vector3.down);
                if (plate.GetComponent<MeshCollider>().Raycast(ray, out RaycastHit ph, pl.plateR * 3f)) PlaceArt(_artFerns, group, ph.point, R(0.4f, 0.55f), 0.05f, 6f);
            }

            // ---- the smaller log, the stumps, the boulders, ferns at the trunk's foot
            if (cross != null)
            {
                var lg = new GameObject("Smaller Log").transform;
                lg.SetParent(group, false);
                float L3 = cross.Length3;
                Quaternion rot = Quaternion.LookRotation(cross.Along, Vector3.up);
                for (int s = 0; s < 2; s++)
                {
                    float from = L3 * s / 2f, to = L3 * (s + 1) / 2f;
                    var mesh = GeneratedAssets.Save(ProceduralMeshes.FallenTrunk(pl.meshSeed + 97, L3, cross.rStart, cross.rEnd, 0f, cross.raggedStart, cross.raggedEnd, from, to),
                        $"Mesh_NurseLogSmall_{s}");
                    var sec = new GameObject("Fallen Log");
                    sec.transform.SetParent(lg, false);
                    sec.transform.SetPositionAndRotation(cross.Axis(0f) + cross.Along * ((from + to) * 0.5f), rot);
                    sec.AddComponent<MeshFilter>().sharedMesh = mesh;
                    sec.AddComponent<MeshRenderer>().sharedMaterials = mats;
                    sec.AddComponent<MeshCollider>().sharedMesh = mesh;
                    AddFeature(sec, FeatureKind.Log, (to - from) * 0.5f, cross.rStart * 2f);
                    MakeStatic(sec);
                    deadWood++;
                }
            }
            foreach (var q in stumpSpots)
            {
                GameObject stump;
                if (_artStumps.Count > 0) stump = PlaceArt(_artStumps, group, q, R(0.9f, 1.25f), 0.05f, 4f);
                else
                {
                    float rad = R(0.3f, 0.45f), h = R(0.35f, 0.8f);
                    float low = q.y;
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f;
                        low = Mathf.Min(low, TerrainUtil.SampleHeight(q + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad));
                    }
                    float extra = q.y - low + 0.05f; // reaches the lowest ground under its rim: no gap on a slope
                    stump = new GameObject("Stump");
                    stump.transform.SetParent(group, false);
                    stump.transform.position = new Vector3(q.x, low - 0.05f, q.z);
                    MeshPart("Trunk", stump.transform, _cylinder, bark, new Vector3(0f, (h + extra) * 0.5f, 0f), new Vector3(rad * 2f, (h + extra) * 0.5f, rad * 2f), Quaternion.identity);
                    MeshPart("Cut", stump.transform, _cylinder, heart, new Vector3(0f, h + extra, 0f), new Vector3(rad * 1.9f, 0.01f, rad * 1.9f), Quaternion.identity);
                    var col = stump.AddComponent<CapsuleCollider>();
                    col.center = new Vector3(0f, (h + extra) * 0.5f, 0f); col.height = h + extra; col.radius = rad;
                    AddFeature(stump, FeatureKind.Log, rad + 0.2f, h);
                    MakeStatic(stump);
                }
                stump.name = "Stump"; // MacroBuilder.FindDeadWood finds it by this name (an art stump keeps its prefab's name otherwise)
                deadWood++;
            }
            // The boulders carry no EnvironmentFeature: MacroBuilder.FindRocks lists every Rock feature for the moss and lichen of every older
            // subject, and a new entry would move them (its dead-wood list skips the Nurse Log; its rock list does not). Colliders stay.
            foreach (var q in stoneSpots)
            {
                if (_artBoulders.Count > 0)
                {
                    var art = PlaceArt(_artBoulders, group, q, R(0.45f, 0.75f), 0.3f, 8f);
                    foreach (var f in art.GetComponentsInChildren<EnvironmentFeature>()) Object.DestroyImmediate(f);
                    continue;
                }
                float size = R(0.6f, 1.1f);
                var rock = new GameObject("Boulder");
                rock.transform.SetParent(group, false);
                var mesh = Pick(_rocks);
                Vector3 scale = new Vector3(size * R(0.9f, 1.3f), size * R(0.55f, 0.9f), size * R(0.9f, 1.3f));
                rock.transform.position = q - Vector3.up * scale.y * R(0.2f, 0.3f);
                rock.transform.rotation = Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f));
                rock.transform.localScale = scale;
                rock.AddComponent<MeshFilter>().sharedMesh = mesh;
                rock.AddComponent<MeshRenderer>().sharedMaterial = Pick(_stone);
                var col = rock.AddComponent<MeshCollider>();
                col.sharedMesh = mesh;
                col.convex = true;
                MakeStatic(rock);
            }
            if (_artFerns.Count > 0)
                for (int i = 0; i < 12; i++)
                {
                    var pc = pieces[i % pieces.Count];
                    float h = R(0.4f, pc.horiz - 0.4f);
                    Vector3 q = TerrainUtil.Ground(TerrainUtil.Flat(pc.start + pc.dir * h) + Vector3.Cross(Vector3.up, pc.dir) * (i % 2 == 0 ? 1f : -1f) * (pc.RadiusAt(h) + R(0.3f, 1.4f)));
                    if (DistToTrunk(q) < maxR * 1.1f || DistToCross(q) < 0.5f || TerrainUtil.FlatDistance(q, eyeGround) < 1.5f) continue;
                    PlaceArt(_artFerns, group, q, R(0.8f, 1.25f), 0.02f, 8f);
                }

            // ---- no grass or scattered small life inside the wood (the painter and later passes respect keep-outs)
            foreach (var pc in pieces)
                for (float h = 0f; h <= pc.horiz + 0.01f; h += 1.5f) AddKeepOut(pc.Ground(h), pc.RadiusAt(h) + 0.3f);
            if (cross != null)
                for (float h = 0f; h <= cross.horiz + 0.01f; h += 1.5f) AddKeepOut(cross.Ground(h), cross.rStart + 0.3f);
            AddKeepOut(TerrainUtil.Ground(plateAt), 1.6f);
            foreach (var q in stumpSpots) AddKeepOut(q, 0.6f);

            // ---- residents (1.14 species only: numbered apart by the spawner, so no older animal moves), viewpoint, discovery
            Vector3 turtle = Vector3.zero;
            foreach (float f in new[] { 0.55f, 0.3f, 0.8f })
            {
                turtle = TerrainUtil.Ground(TerrainUtil.Flat(first.start + dir0 * first.horiz * f) + side0 * sunny * (first.RadiusAt(first.horiz * f) + 1.1f));
                bool free = DistToCross(turtle) > 1.3f;
                foreach (var q in stumpSpots) if (TerrainUtil.FlatDistance(turtle, q) < 1.3f) free = false;
                foreach (var q in stoneSpots) if (TerrainUtil.FlatDistance(turtle, q) < 1.5f) free = false;
                if (free) break;
            }
            Residence(group, "Nurse log box turtle", turtle, 0.9f, "eastern_box_turtle");
            Vector3 chip = Vector3.zero; // 2.2 m off the trunk (clear of the root plate), and clear of the smaller log, stumps and stones
            foreach (float al in new[] { 1.2f, 2.4f, 3.6f })
            {
                chip = TerrainUtil.Ground(TerrainUtil.Flat(first.start + dir0 * al) + side0 * uphill * (first.RadiusAt(al) * 1.1f + 2.2f));
                bool free = DistToCross(chip) > 1.4f;
                foreach (var q in stumpSpots) if (TerrainUtil.FlatDistance(chip, q) < 1.7f) free = false;
                foreach (var q in stoneSpots) if (TerrainUtil.FlatDistance(chip, q) < 1.7f) free = false;
                if (free) break;
            }
            Residence(group, "Nurse log chipmunk", chip, 0.8f, "eastern_chipmunk");
            AddViewpoint(group, "The Nurse Log", eyeGround + Vector3.up * 1.5f, lookAt);
            Discovery(hidden, TerrainUtil.Ground(pl.centre), "The Nurse Log", "An old giant, fallen long ago; a row of young trees now grows from its back.", pl.length * 0.5f + 3f);
            _r14Notes?.Add($"The Nurse Log {pl.length:0.0} m long and {pl.r0 * 2f:0.00} m thick in {pieces.Count} lengths ({sections.Count} mossy sections), " +
                           $"{seedlings} seedlings on its back, {deadWood} pieces of dead wood for small life, {cleared} trees and bushes cleared{(cross == null ? " (no room for the smaller log)" : "")}, " +
                           $"{pl.pathDistance:0} m from the nearest path");
        }

        /// <summary>
        /// Removes trees and bushes where <paramref name="inside"/> holds, and returns how many. Never a rock, log or stump: MacroBuilder lists those
        /// in hierarchy order, so deleting one would move older small life (the plan keeps the place 8 m from every one instead).
        /// </summary>
        private int R14Clear(System.Func<Vector3, bool> inside)
        {
            int before = _treeObjects.Count + _bushObjects.Count;
            RemoveWhere(_treeObjects, inside);
            RemoveWhere(_bushObjects, inside);
            return before - _treeObjects.Count - _bushObjects.Count;
        }

        /// <summary>Positions of every older rock, log and stump in the built reserve: Rock and Log features, dead wood by MacroBuilder's names, and the Logs group's children.</summary>
        private static List<Vector3> R14OlderWoodAndRock()
        {
            var list = new List<Vector3>();
            Transform root = null;
            foreach (var f in SceneQuery.FindAll<EnvironmentFeature>())
            {
                if (f == null || f.transform.root.name != WildLensSliceBuilder.RootName) continue;
                root = f.transform.root;
                if (f.kind == FeatureKind.Rock || f.kind == FeatureKind.Log) list.Add(f.transform.position);
            }
            if (root != null)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name;
                    if (n == "Mossy Log" || n == "Stump" || n == "Fallen Log" || (t.parent != null && t.parent.name == "Logs")) list.Add(t.position);
                }
            return list;
        }

        /// <summary>+1 or −1: which side of the trunk (along <paramref name="side0"/>) is uphill at <paramref name="centre"/>.</summary>
        private static float R14Uphill(Vector3 centre, Vector3 side0)
        {
            Vector3 grad = TerrainUtil.Flat(TerrainUtil.SampleNormal(centre)); // points downhill
            return Vector3.Dot(grad, side0) > 0f ? -1f : 1f;
        }

        /// <summary>The viewpoint: uphill, 5.5 m off the trunk's first length, looking down onto its back with the root plate in frame.</summary>
        private static void R14View(R14LogPiece first, float uphill, out Vector3 eyeGround, out Vector3 lookAt)
        {
            Vector3 side0 = Vector3.Cross(Vector3.up, first.dir);
            eyeGround = TerrainUtil.Ground(TerrainUtil.Flat(first.start + first.dir * first.horiz * 0.45f) + side0 * uphill * (first.rStart + 5.5f));
            lookAt = first.Axis(first.horiz * 0.4f) + Vector3.up * 0.4f;
        }

        /// <summary>At the viewpoint (within 1.2 m) or inside its 20° cone out to the look-at point.</summary>
        private static bool R14InView(Vector3 p, Vector3 eye, Vector3 look)
        {
            Vector3 to = TerrainUtil.Flat(p - eye);
            float d = to.magnitude;
            if (d < 1.2f) return true;
            return d < TerrainUtil.FlatDistance(eye, look) && Vector3.Angle(TerrainUtil.Flat(look - eye), to) < 20f;
        }

        /// <summary>Flat distance from a point to a segment.</summary>
        private static float R14SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 q = new Vector2(p.x, p.z), a2 = new Vector2(a.x, a.z), ab = new Vector2(b.x - a.x, b.z - a.z);
            float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(q - a2, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(q, a2 + ab * t);
        }

        /// <summary>Flat distance between two segments (zero when they cross).</summary>
        private static float R14SegSegDist(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            if (SegmentsIntersect(a, b, c, d, out _)) return 0f;
            return Mathf.Min(Mathf.Min(R14SegDist(a, c, d), R14SegDist(b, c, d)), Mathf.Min(R14SegDist(c, a, b), R14SegDist(d, a, b)));
        }

        /// <summary>Bare earth (0..1) in the pit the root plate tore out of the ground, in front of it (for the terrain painter).</summary>
        private float R14NurseLogBare(Vector3 p)
        {
            var pl = _r14NurseLog;
            if (pl == null || pl.pieces == null) return 0f;
            var first = pl.First;
            Vector3 b = first.start;
            if (TerrainUtil.FlatDistance(p, b) > pl.plateR + 2.5f) return 0f;
            Vector3 d = TerrainUtil.Flat(p - b);
            float along = -(d.x * first.dir.x + d.z * first.dir.z); // in front: away from the trunk
            float lat = Mathf.Abs(d.x * first.dir.z - d.z * first.dir.x);
            if (along < -0.3f || along > 2f || lat > pl.plateR) return 0f;
            return (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.1f, 1.9f, along))) *
                   (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pl.plateR * 0.55f, pl.plateR * 0.95f, lat)));
        }
    }
}
