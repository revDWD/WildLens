using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using WildLens.Core;
using WildLens.UI;

namespace WildLens.EditorTools
{
    public partial class VegetationBuilder
    {
        // 1.14: the hanging bridge is looked for once per build (this builder is made anew for every build).
        private PackFittings.P14Bridge _p14Bridge;
        private PackFittings.P14Report _p14Report;
        private bool _p14Sought, _p14Failed;

        /// <summary>
        /// 1.14: dresses one generated footbridge (its group, before any of its parts are made) with the director's hanging bridge when there is one and it
        /// suits this span. Returns true when the pack bridge now gives the look, so the caller leaves out the generated planks and rails (its colliders are
        /// made either way). False, with nothing changed, when the setting is off, no model is found, or anything goes wrong.
        /// </summary>
        private bool P14DressFootbridge(Transform bridge, float len, float width)
        {
            if (_p14Failed || _s == null || !_s.usePackFootbridge) return false;
            try
            {
                if (!_p14Sought)
                {
                    _p14Sought = true;
                    _p14Report = new PackFittings.P14Report();
                    _p14Bridge = PackFittings.FindHangingBridge(_p14Report);
                    var report = _p14Report;
                    EditorApplication.delayCall += () => report.Flush(); // ONE line, after the build (the ravine's bridges are made later in it)
                }
                if (_p14Bridge == null) return false;
                return PackFittings.Dress(_p14Bridge, bridge, len, width, _p14Report);
            }
            catch (System.Exception e)
            {
                _p14Failed = true;
                Debug.LogWarning("[WildLens] Footbridge: the pack bridge could not be fitted, generated bridges are used: " + e.Message);
                return false;
            }
        }
    }

    /// <summary>
    /// 1.14 "Pack fittings": two small uses of the director's packs, each found by name at build time and never required.
    ///   * The hanging footbridge (MaxiBrut BridgesPack's BridgeHanging): measured from its own vertices (bounds, and where the walking surface sits at the
    ///     ends and at mid-span, by vertical rays down the centre line), then scaled to a generated footbridge's span and width and placed so its END planks
    ///     sit at the generated deck's top. Only the look changes: the generated deck collider, rail colliders, clearing and keep-out stay exactly as they
    ///     were. A span that would stretch or squeeze it more than <see cref="MinScale"/>..<see cref="MaxScale"/>, or a sag over <see cref="MaxSag"/>, keeps
    ///     the generated bridge. One Console line says what was measured and used.
    ///   * The cog icon (Layer Lab's 2D Casual Icon Pack, "CogWheel"): a Sprite stored on a <see cref="PauseIcons"/> object in the scene, which the pause
    ///     card shows beside its Settings row. A texture with no Sprite sub-asset is skipped (its import settings are never changed).
    /// With no pack nothing in the scene changes.
    /// </summary>
    internal static class PackFittings
    {
        internal const float MinScale = 0.75f, MaxScale = 1.35f; // a rope bridge stretched or squeezed more than this looks wrong
        internal const float MaxSag = 0.25f;                       // feet may hover this much over the sagging planks at mid-span
        internal const float SagNote = 0.15f;
        internal const string BridgeChildName = "Pack Bridge";
        private const string MaterialFolder = GeneratedAssets.Folder + "/PackFittings";

        private static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ the hanging footbridge

        internal sealed class P14Bridge
        {
            public GameObject source;
            public string path;
            public Bounds bounds;           // in the model's authored frame (its root's own rotation and scale included)
            public bool alongX;             // long axis X instead of Z: turned a quarter so it runs along the bridge
            public float length, widthM, height;
            public float overallWidth, plankWidth; // 1.14 review: widthM is the PLANK width when it could be measured, else the overall width
            public string widthNote = "";
            public float deckA, deckB, deckEnd, deckMid, sag; // model units, measured; sag = ends minus middle (positive: the middle is lower)
            public int parts, tris;
            public Material[][] materials;  // converted once, reused for every bridge
            public string materialNote = "";
        }

        internal sealed class P14Report
        {
            public string head = "";
            public readonly List<string> rejected = new List<string>();
            public readonly List<string> used = new List<string>();
            public readonly List<string> kept = new List<string>();
            public P14Bridge model;

            public void Flush()
            {
                try
                {
                    var sb = new StringBuilder("[WildLens] Footbridge: ");
                    sb.Append(head);
                    if (model != null)
                    {
                        int total = used.Count + kept.Count;
                        sb.Append($" Used on {used.Count} of {total} footbridges");
                        if (used.Count > 0) sb.Append(" (").Append(Summary(used)).Append(')');
                        sb.Append('.');
                        if (kept.Count > 0) sb.Append(" Generated bridge kept for: ").Append(Summary(kept)).Append('.');
                        if (!string.IsNullOrEmpty(model.materialNote)) sb.Append(" Materials: ").Append(model.materialNote).Append('.');
                        sb.Append(" The walkable deck is the generated one everywhere. If it looks wrong, untick 'Use Pack Footbridge' in the builder settings and Rebuild.");
                    }
                    if (rejected.Count > 0) sb.Append(" Not used: ").Append(string.Join("; ", rejected)).Append('.');
                    Debug.Log(sb.ToString());
                }
                catch (System.Exception) { }
            }

            // Identical entries are counted, not repeated ("3 x 2.30 m wide, scale ...").
            private static string Summary(List<string> items)
            {
                var counts = new List<(string text, int n)>();
                foreach (var s in items)
                {
                    int i = counts.FindIndex(c => c.text == s);
                    if (i < 0) counts.Add((s, 1)); else counts[i] = (s, counts[i].n + 1);
                }
                var parts = new List<string>();
                foreach (var c in counts) parts.Add((c.n > 1 ? c.n + " x " : "") + c.text);
                return string.Join("; ", parts);
            }
        }

        /// <summary>Model or prefab names that are a hanging bridge ("BridgeHanging", "Hanging_Bridge_01"), letters only, any case.</summary>
        internal static bool IsHangingBridgeName(string stem)
        {
            string l = Letters(stem);
            if (l.Contains("lod") && System.Text.RegularExpressions.Regex.IsMatch(stem.ToLowerInvariant(), "lod[1-9]")) return false;
            if (l.Contains("collider") || l.Contains("collision")) return false;
            return l.Contains("bridgehanging") || l.Contains("hangingbridge");
        }

        private static string Letters(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "") if (char.IsLetter(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        /// <summary>The first hanging-bridge model in the project that measures like a footbridge (a prefab before the raw model), or null; reasons go to the report.</summary>
        internal static P14Bridge FindHangingBridge(P14Report report)
        {
            var paths = new List<string>();
            try
            {
                foreach (string g in AssetDatabase.FindAssets("t:GameObject", new[] { "Assets" }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    if (string.IsNullOrEmpty(p) || p.StartsWith(GeneratedAssets.Root + "/", System.StringComparison.Ordinal) || p.Contains("@") || paths.Contains(p)) continue;
                    if (IsHangingBridgeName(Path.GetFileNameWithoutExtension(p))) paths.Add(p);
                }
            }
            catch (System.Exception e) { report.head = "the project could not be searched (" + e.Message + "); the generated bridges are used."; return null; }
            paths.Sort((a, b) =>
            {
                bool pa = a.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase), pb = b.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase);
                if (pa != pb) return pa ? -1 : 1;
                int la = Path.GetFileNameWithoutExtension(a).Length, lb = Path.GetFileNameWithoutExtension(b).Length;
                return la != lb ? la.CompareTo(lb) : string.CompareOrdinal(a, b);
            });
            if (paths.Count == 0)
            {
                report.head = "no hanging-bridge model in the project (looked for a model or prefab named like 'BridgeHanging' or 'HangingBridge'); the generated bridges are used.";
                return null;
            }
            int tried = 0;
            foreach (string p in paths)
            {
                if (++tried > 12) break;
                try
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    if (go == null) { report.rejected.Add($"'{p}' does not load"); continue; }
                    var m = Measure(go, p, out string why);
                    if (m == null) { report.rejected.Add($"'{p}': {why}"); continue; }
                    report.model = m;
                    float sagM = m.sag;
                    report.head = $"pack model '{p}': {F(m.bounds.size.x)} x {F(m.bounds.size.y)} x {F(m.bounds.size.z)} m (x/y/z, long axis {(m.alongX ? "X, turned a quarter" : "Z")}, " +
                                  $"{m.parts} parts, {m.tris} triangles); walking surface {F(m.deckA - m.bounds.min.y)} / {F(m.deckB - m.bounds.min.y)} m above its bottom at the two ends, " +
                                  $"{F(m.deckMid - m.bounds.min.y)} m at mid-span (sag {F(sagM)} m{(Mathf.Abs(sagM) > SagNote ? ": feet hover a little over the middle planks, the walk surface is the flat generated deck" : "")}); " +
                                  $"width overall {F(m.overallWidth)} m, planks {(m.plankWidth > 0f ? F(m.plankWidth) + " m (the width scale uses the planks)" : "not measured: " + m.widthNote + ", the width scale uses the overall width")}; " +
                                  $"placed with its end planks at the generated deck's top, height kept x1.00.";
                    return m;
                }
                catch (System.Exception e) { report.rejected.Add($"'{p}': {e.Message}"); }
            }
            report.head = "no hanging-bridge model measured like a footbridge; the generated bridges are used.";
            return null;
        }

        /// <summary>Measures a model from its vertices in its authored frame; null (with the reason) when it is not a footbridge or its surface cannot be found.</summary>
        private static P14Bridge Measure(GameObject go, string path, out string why)
        {
            why = null;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int parts = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                var mesh = mf.sharedMesh;
                Vector3[] v; int[] t;
                try { v = mesh.vertices; t = mesh.triangles; } catch (System.Exception) { continue; }
                if (v == null || v.Length == 0 || t == null || t.Length < 3) continue;
                parts++;
                var m = mf.transform.localToWorldMatrix; // a model asset has no parent: this is its authored frame, root rotation and scale included
                int baseIndex = verts.Count;
                for (int i = 0; i < v.Length; i++) verts.Add(m.MultiplyPoint3x4(v[i]));
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    if (t[i] >= v.Length || t[i + 1] >= v.Length || t[i + 2] >= v.Length) continue;
                    tris.Add(baseIndex + t[i]); tris.Add(baseIndex + t[i + 1]); tris.Add(baseIndex + t[i + 2]);
                }
            }
            if (go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) { why = "it is a skinned (animated) model"; return null; }
            if (verts.Count == 0 || tris.Count == 0) { why = "its meshes could not be read"; return null; }
            Vector3 min = verts[0], max = verts[0];
            foreach (var p in verts) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            var b = new Bounds((min + max) * 0.5f, max - min);
            bool alongX = b.size.x > b.size.z;
            float length = alongX ? b.size.x : b.size.z, width = alongX ? b.size.z : b.size.x, height = b.size.y;
            string size = $"{F(b.size.x)} x {F(b.size.y)} x {F(b.size.z)} m";
            if (length < 6f || length > 12f) { why = $"{size}: {F(length)} m long, a footbridge model must be 6 to 12 m"; return null; }
            if (width < 1f || width > 4f) { why = $"{size}: {F(width)} m wide, a footbridge model must be 1 to 4 m"; return null; }
            if (height > length * 0.5f) { why = $"{size}: not flat enough to be a bridge"; return null; }

            float lMin = alongX ? b.min.x : b.min.z, cW = alongX ? b.center.z : b.center.x;
            float dA = SurfaceAt(verts, tris, alongX, cW, width, lMin + length * 0.1f, b.min.y, height);
            float dB = SurfaceAt(verts, tris, alongX, cW, width, lMin + length * 0.9f, b.min.y, height);
            float dM = SurfaceAt(verts, tris, alongX, cW, width, lMin + length * 0.5f, b.min.y, height);
            if (float.IsNaN(dA) || float.IsNaN(dB) || float.IsNaN(dM)) { why = $"{size}: no walking surface found along its centre line (at {(float.IsNaN(dA) ? "one end" : float.IsNaN(dB) ? "the other end" : "mid-span")})"; return null; }
            float end = (dA + dB) * 0.5f, sag = end - dM;
            if (end - b.min.y > height * 0.6f) { why = $"{size}: the walking surface measured {F(end - b.min.y)} m up its {F(height)} m height, not where a deck should be"; return null; }
            if (Mathf.Abs(dA - dB) > 0.2f) { why = $"{size}: its two ends are at different heights ({F(dA - b.min.y)} and {F(dB - b.min.y)} m)"; return null; }
            if (Mathf.Abs(sag) > MaxSag) { why = $"{size}: mid-span sags {F(sag)} m below the ends (more than {F(MaxSag)} m: feet would float over the planks)"; return null; }

            // 1.14 review: the width scale must fit the PLANKS (not posts and rope anchors) to the generated deck, so its invisible colliders sit on what is seen.
            float pA = PlankWidth(verts, tris, alongX, cW, width, lMin + length * 0.1f, dA);
            float pB = PlankWidth(verts, tris, alongX, cW, width, lMin + length * 0.9f, dB);
            float pM = PlankWidth(verts, tris, alongX, cW, width, lMin + length * 0.5f, dM);
            float plank = Mathf.Min(pA, Mathf.Min(pB, pM)); // the narrowest place decides
            string widthNote = "";
            if (float.IsNaN(plank) || plank < 0.5f || plank > width + 0.01f)
            {
                widthNote = float.IsNaN(plank) ? "no plank edge found" : $"implausible {F(plank)} m";
                plank = 0f;
            }

            int triCount = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf != null && mf.sharedMesh != null)
                    for (int k = 0; k < mf.sharedMesh.subMeshCount; k++)
                        if (mf.sharedMesh.GetTopology(k) == MeshTopology.Triangles) triCount += (int)(mf.sharedMesh.GetIndexCount(k) / 3);
            return new P14Bridge
            {
                source = go, path = path, bounds = b, alongX = alongX, length = length, widthM = plank > 0f ? plank : width, height = height, overallWidth = width, plankWidth = plank, widthNote = widthNote,
                deckA = dA, deckB = dB, deckEnd = end, deckMid = dM, sag = sag, parts = parts, tris = triCount,
            };
        }

        /// <summary>
        /// Where the walking surface is at one point along the bridge (model units, absolute y): vertical rays at 27 spots near the centre line (9 along, 5 cm
        /// apart, so a gap between planks cannot hide the deck; 3 across, 10% of the width apart) are cut against every triangle; each ray's answer is the top of
        /// the LOWEST slab it passes through (hits less than 12 cm apart are one slab: a plank and the beam under it), which ignores rails and ropes above. The
        /// median of the rays that hit is the answer; NaN when fewer than five hit.
        /// </summary>
        private static float SurfaceAt(List<Vector3> v, List<int> t, bool alongX, float cW, float width, float l, float yMin, float height)
        {
            var answers = new List<float>();
            var hits = new List<float>();
            for (int a = -4; a <= 4; a++)
                for (int c = -1; c <= 1; c++)
                {
                    float lw = l + a * 0.05f, ww = cW + c * width * 0.1f;
                    float x = alongX ? lw : ww, z = alongX ? ww : lw;
                    hits.Clear();
                    for (int i = 0; i + 2 < t.Count; i += 3)
                        if (VerticalHit(v[t[i]], v[t[i + 1]], v[t[i + 2]], x, z, out float y)) hits.Add(y);
                    if (hits.Count == 0) continue;
                    hits.Sort();
                    float top = hits[0];
                    for (int h = 1; h < hits.Count && hits[h] - top < 0.12f; h++) top = hits[h];
                    if (top - yMin <= height * 0.8f) answers.Add(top);
                }
            if (answers.Count < 5) return float.NaN;
            answers.Sort();
            return answers[answers.Count / 2];
        }

        /// <summary>
        /// 1.14 review: how wide the walking surface is at one point along the bridge (model units): vertical rays every 2.5 cm across the whole width, each at
        /// three spots 5 cm apart along (a gap between planks cannot break the run), count as plank when the top of their lowest slab is within 8 cm of the
        /// measured surface <paramref name="deck"/>. The answer is the unbroken run (one missed ray allowed) through the centre line; NaN when the centre misses.
        /// </summary>
        private static float PlankWidth(List<Vector3> v, List<int> t, bool alongX, float cW, float width, float l, float deck)
        {
            const float step = 0.025f;
            int n = Mathf.CeilToInt(width / step);
            int centre = n / 2;
            var on = new bool[n + 1];
            var hits = new List<float>();
            for (int k = 0; k <= n; k++)
            {
                float ww = cW - width * 0.5f + k * step;
                for (int a = -1; a <= 1 && !on[k]; a++)
                {
                    float lw = l + a * 0.05f;
                    float x = alongX ? lw : ww, z = alongX ? ww : lw;
                    hits.Clear();
                    for (int i = 0; i + 2 < t.Count; i += 3)
                        if (VerticalHit(v[t[i]], v[t[i + 1]], v[t[i + 2]], x, z, out float y)) hits.Add(y);
                    if (hits.Count == 0) continue;
                    hits.Sort();
                    float top = hits[0];
                    for (int h = 1; h < hits.Count && hits[h] - top < 0.12f; h++) top = hits[h];
                    if (Mathf.Abs(top - deck) <= 0.08f) on[k] = true;
                }
            }
            int c0 = -1;
            for (int d = 0; d <= 2 && c0 < 0; d++) { if (centre - d >= 0 && on[centre - d]) c0 = centre - d; else if (centre + d <= n && on[centre + d]) c0 = centre + d; }
            if (c0 < 0) return float.NaN;
            int lo = c0, hi = c0;
            while (lo - 1 >= 0 && (on[lo - 1] || (lo - 2 >= 0 && on[lo - 2]))) lo -= on[lo - 1] ? 1 : 2;
            while (hi + 1 <= n && (on[hi + 1] || (hi + 2 <= n && on[hi + 2]))) hi += on[hi + 1] ? 1 : 2;
            return (hi - lo) * step + step; // each ray stands for one step of width
        }

        /// <summary>Where a vertical line at (x, z) meets a triangle (false when it misses or the triangle stands on edge).</summary>
        private static bool VerticalHit(Vector3 p0, Vector3 p1, Vector3 p2, float x, float z, out float y)
        {
            y = 0f;
            float d = (p1.z - p2.z) * (p0.x - p2.x) + (p2.x - p1.x) * (p0.z - p2.z);
            if (Mathf.Abs(d) < 1e-9f) return false;
            float w0 = ((p1.z - p2.z) * (x - p2.x) + (p2.x - p1.x) * (z - p2.z)) / d;
            float w1 = ((p2.z - p0.z) * (x - p2.x) + (p0.x - p2.x) * (z - p2.z)) / d;
            float w2 = 1f - w0 - w1;
            if (w0 < 0f || w1 < 0f || w2 < 0f) return false;
            y = w0 * p0.y + w1 * p1.y + w2 * p2.y;
            return true;
        }

        /// <summary>
        /// Puts one scaled copy of the measured bridge under a generated footbridge's group (local +Z along the crossing, deck top at local y = 0) when the
        /// span and width can be met within the scale limits. Returns false, with nothing left behind, otherwise.
        /// </summary>
        internal static bool Dress(P14Bridge m, Transform bridge, float len, float width, P14Report report)
        {
            float sL = len / m.length, sW = width / m.widthM;
            string what = $"{F(width)} m wide";
            if (sL < MinScale || sL > MaxScale || sW < MinScale || sW > MaxScale)
            {
                report.kept.Add($"{what} (needs length x{F(sL)}, width x{F(sW)}; allowed {F(MinScale)} to {F(MaxScale)})");
                return false;
            }
            GameObject holder = null;
            try
            {
                holder = new GameObject(BridgeChildName);
                holder.transform.SetParent(bridge, false);
                var go = PrefabUtility.InstantiatePrefab(m.source, holder.transform) as GameObject;
                if (go == null) go = Object.Instantiate(m.source, holder.transform);
                if (go == null) { Object.DestroyImmediate(holder); return false; }
                if (PrefabUtility.IsPartOfPrefabInstance(go))
                    PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(go), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                // The frame it was measured in: its root exactly as authored, inside the holder.
                go.transform.localPosition = m.source.transform.localPosition;
                go.transform.localRotation = m.source.transform.localRotation;
                go.transform.localScale = m.source.transform.localScale;
                AnimalPrefabFactory.StripPackComponents(go); // the pack's own colliders, scripts and audio: the generated colliders are the bridge's
                P14Materials(m, go);
                foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);

                // All scales positive (no mirroring, so no flipped normals); a quarter turn, never a mirror, when the long axis is X.
                Quaternion rot = m.alongX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                Vector3 scale = m.alongX ? new Vector3(sL, 1f, sW) : new Vector3(sW, 1f, sL);
                Vector3 anchor = new Vector3(m.bounds.center.x, m.deckEnd, m.bounds.center.z); // the centre of the deck at end-plank height
                holder.transform.localRotation = rot;
                holder.transform.localScale = scale;
                holder.transform.localPosition = -(rot * Vector3.Scale(scale, anchor));
                report.used.Add($"{what}, length x{F(sL)}, width x{F(sW)}");
                return true;
            }
            catch (System.Exception e)
            {
                if (holder != null) Object.DestroyImmediate(holder);
                report.kept.Add($"{what} (could not be placed: {e.Message})");
                return false;
            }
        }

        /// <summary>Under URP, the pack's built-in materials are swapped for converted copies (the existing helper), once; later bridges reuse them.</summary>
        private static void P14Materials(P14Bridge m, GameObject go)
        {
            try
            {
                var renderers = go.GetComponentsInChildren<Renderer>(true);
                if (m.materials != null)
                {
                    if (m.materials.Length == renderers.Length)
                        for (int i = 0; i < renderers.Length; i++)
                            if (renderers[i] != null && m.materials[i] != null) renderers[i].sharedMaterials = m.materials[i];
                    return;
                }
                if (AnimalPrefabFactory.UrpActive())
                {
                    int made = AnimalPrefabFactory.ConvertMaterialsForPipeline(go, "Footbridge", MaterialFolder, out string note);
                    m.materialNote = (made > 0 ? $"{made} converted for URP" : "") + (string.IsNullOrEmpty(note) ? "" : (made > 0 ? " (" : "") + note + (made > 0 ? ")" : ""));
                }
                var record = new Material[renderers.Length][];
                for (int i = 0; i < renderers.Length; i++) record[i] = renderers[i] != null ? renderers[i].sharedMaterials : null;
                m.materials = record;
            }
            catch (System.Exception e) { m.materialNote = "could not be converted (" + e.Message + ")"; }
        }

        // ------------------------------------------------------------------ the cog icon

        /// <summary>
        /// 1.14: puts a <see cref="PauseIcons"/> object under <paramref name="root"/> carrying the pack's cog sprite for the pause card's Settings row, and says
        /// so in one Console line. With no such sprite nothing is added (the pause card then looks exactly as before). Never throws.
        /// </summary>
        internal static void FitPauseIcons(Transform root)
        {
            try
            {
                var cog = FindCogSprite(out string note);
                if (cog == null) { Debug.Log("[WildLens] Pause icons: " + note); return; }
                var go = new GameObject("Pause Icons");
                go.transform.SetParent(root, false);
                go.AddComponent<PauseIcons>().settings = cog;
                Debug.Log("[WildLens] Pause icons: " + note);
            }
            catch (System.Exception e) { Debug.LogWarning("[WildLens] Pause icons: skipped (" + e.Message + ")"); }
        }

        private static readonly string[] CogNames = { "cogwheel", "cog", "gear" }; // 1.14 review: a bare "settings" could be any pack's art
        // Words that mean the image is not the plain icon (a button frame, a slot), or not about settings at all (no currency or reward art, ever).
        private static readonly string[] NotCogWords = { "coin", "gem", "gold", "cash", "money", "reward", "shop", "chest", "prize", "price", "star", "frame", "slot", "bg", "background", "button", "btn", "gearbox" };

        private static int CogRank(string stem)
        {
            var words = Words(stem);
            foreach (var w in words) foreach (var n in NotCogWords) if (w == n) return -1;
            string l = Letters(stem);
            for (int i = 0; i < CogNames.Length; i++)
            {
                if (i == 1 || i == 2) { foreach (var w in words) if (w == CogNames[i] || w == CogNames[i] + "s") return i; continue; }
                if (l.Contains(CogNames[i])) return i;
            }
            return -1;
        }

        private static List<string> Words(string text)
        {
            var words = new List<string>();
            if (string.IsNullOrEmpty(text)) return words;
            string s = System.Text.RegularExpressions.Regex.Replace(text, "([a-z])([A-Z])", "$1 $2");
            foreach (var w in System.Text.RegularExpressions.Regex.Split(s.ToLowerInvariant(), "[^a-z0-9]+")) if (w.Length > 0) words.Add(w);
            return words;
        }

        private static int SizeRank(int px) => px == 128 ? 0 : px == 256 ? 1 : px == 512 ? 2 : px >= 64 && px <= 1024 ? 3 : 4;

        /// <summary>The best cog/gear sprite in the project (square, at most 1024 px) (Layer Lab's first, then the plainest name, then 128 or 256 px), or null with the reason.</summary>
        internal static Sprite FindCogSprite(out string note)
        {
            var found = new List<(string path, int layer, int rank, int size, int px)>();
            var seen = new HashSet<string>();
            try
            {
                foreach (string g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    if (string.IsNullOrEmpty(p) || !seen.Add(p) || p.StartsWith(GeneratedAssets.Root + "/", System.StringComparison.Ordinal)) continue;
                    string stem = Path.GetFileNameWithoutExtension(p), ls = Letters(stem);
                    if (!ls.Contains("cog") && !ls.Contains("gear")) continue; // cheap test first: a project has thousands of textures
                    int rank = CogRank(stem);
                    if (rank < 0) continue;
                    string lp = Letters(p);
                    int layer = lp.Contains("layerlab") ? 0 : lp.Contains("casual") || lp.Contains("icon") ? 1 : 2;
                    found.Add((p, layer, rank, 0, 0));
                }
            }
            catch (System.Exception e) { note = "the project could not be searched (" + e.Message + "); no icon."; return null; }
            if (found.Count == 0) { note = "no cog or gear image in the project; the Settings row has no icon."; return null; }
            // Pixel sizes only for the few candidates (each texture is loaded once).
            // 1.14 review: only roughly square images of at most 1024 px are icons; unmeasured ones are dropped too.
            if (found.Count > 60) found.RemoveRange(60, found.Count - 60);
            var shapes = new List<string>();
            for (int i = found.Count - 1; i >= 0; i--)
            {
                int w = 0, h = 0;
                try { var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(found[i].path); if (tex != null) { w = tex.width; h = tex.height; } } catch (System.Exception) { }
                int px = Mathf.Max(w, h);
                if (w <= 0 || h <= 0 || px > 1024 || Mathf.Abs(w - h) > px * 0.1f)
                {
                    if (shapes.Count < 4) shapes.Add($"'{Path.GetFileName(found[i].path)}' {w}x{h}");
                    found.RemoveAt(i);
                    continue;
                }
                var f = found[i]; f.px = px; f.size = SizeRank(px); found[i] = f;
            }
            if (found.Count == 0) { note = $"cog images found but none is a square icon of at most 1024 px ({string.Join(", ", shapes)}); the Settings row has no icon."; return null; }
            found.Sort((a, b) =>
                a.layer != b.layer ? a.layer.CompareTo(b.layer) :
                a.rank != b.rank ? a.rank.CompareTo(b.rank) :
                a.size != b.size ? a.size.CompareTo(b.size) :
                Path.GetFileNameWithoutExtension(a.path).Length != Path.GetFileNameWithoutExtension(b.path).Length ? Path.GetFileNameWithoutExtension(a.path).Length.CompareTo(Path.GetFileNameWithoutExtension(b.path).Length) :
                string.CompareOrdinal(a.path, b.path));
            var noSprite = new List<string>();
            foreach (var f in found)
            {
                Sprite sprite = null;
                try
                {
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(f.path))
                        if (o is Sprite s) { sprite = s; break; }
                }
                catch (System.Exception) { }
                if (sprite != null)
                {
                    note = $"Settings row icon '{sprite.name}' from '{f.path}' ({(f.px > 0 ? f.px + " px" : "size unknown")})" +
                           (noSprite.Count > 0 ? $"; skipped {noSprite.Count} image(s) not imported as Sprite: {string.Join(", ", noSprite)}" : "") + ".";
                    return sprite;
                }
                if (noSprite.Count < 4) noSprite.Add("'" + f.path + "'");
            }
            note = $"cog images found but none is imported as a Sprite ({string.Join(", ", noSprite)}); their import settings are left alone, so the Settings row has no icon. " +
                   "To use one: select it, set Texture Type to 'Sprite (2D and UI)', Apply, then Rebuild.";
            return null;
        }

        // ------------------------------------------------------------------ the Asset Audit's line

        /// <summary>1.14: one short section for the Asset Audit: what the fittings find in the project and what the open scene actually wears.</summary>
        internal static string AuditSection()
        {
            var sb = new StringBuilder("## Pack fittings (1.14)\n\n");
            try
            {
                var report = new P14Report();
                var model = FindHangingBridge(report);
                sb.Append("- Hanging footbridge: ").Append(model != null ? report.head : report.head + (report.rejected.Count > 0 ? " Not used: " + string.Join("; ", report.rejected) + "." : "")).Append('\n');
                int bridges = 0, dressed = 0;
                bool icons = false; string iconName = "";
                var scene = SceneManager.GetActiveScene();
                if (scene.IsValid() && scene.isLoaded)
                    foreach (var r in scene.GetRootGameObjects())
                    {
                        foreach (var t in r.GetComponentsInChildren<Transform>(true))
                            if (t.name == "Footbridge") { bridges++; if (t.Find(BridgeChildName) != null) dressed++; }
                        foreach (var pi in r.GetComponentsInChildren<PauseIcons>(true))
                        { icons = true; if (pi.settings != null) iconName = pi.settings.name; }
                    }
                sb.Append($"- In the open scene: {bridges} footbridges, {dressed} wearing the pack bridge.\n");
                FindCogSprite(out string note);
                sb.Append("- Cog icon: ").Append(note).Append(icons ? $" In the open scene the pause card has '{(iconName.Length > 0 ? iconName : "(none)")}'." : " The open scene has no pause icons (Rebuild with 1.14 or later).").Append("\n\n");
            }
            catch (System.Exception e) { sb.Append("Could not be read: ").Append(e.Message).Append("\n\n"); }
            return sb.ToString();
        }
    }
}
