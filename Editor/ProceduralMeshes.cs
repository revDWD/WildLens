using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WildLens.Core;

namespace WildLens.EditorTools
{
    /// <summary>Simple procedural meshes for placeholder scenery.</summary>
    public static class ProceduralMeshes
    {
        /// <summary>Unit cone: base radius 1 at y=0, tip at y=1, optionally with a bottom cap.</summary>
        public static Mesh Cone(int segments = 12, bool cap = true)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f, a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                int b = verts.Count;
                verts.Add(p0); verts.Add(Vector3.up); verts.Add(p1);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                if (!cap) continue;
                int c = verts.Count;
                verts.Add(Vector3.zero); verts.Add(p0); verts.Add(p1);
                tris.Add(c); tris.Add(c + 1); tris.Add(c + 2);
            }
            var m = new Mesh { name = "Cone" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Noise-displaced sphere (radius ~0.5). Used for rocks (strong, flattened base) and foliage blobs (soft).
        /// Displacement depends only on vertex position so UV seams stay closed.
        /// </summary>
        public static Mesh Blob(int seed, float strength, float frequency, bool flattenBase)
        {
            var src = PrimitiveMeshes.Get(PrimitiveType.Sphere);
            var verts = src.vertices;
            float o = seed * 7.31f;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 n = verts[i].normalized;
                float noise = Noise3(n * frequency + Vector3.one * o);
                Vector3 v = n * (0.5f * (1f + (noise - 0.5f) * 2f * strength));
                if (flattenBase && v.y < -0.18f) v.y = Mathf.Lerp(v.y, -0.18f, 0.8f);
                verts[i] = v;
            }
            var m = new Mesh { name = "Blob" };
            m.vertices = verts;
            m.triangles = src.triangles;
            m.uv = src.uv;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static float Noise3(Vector3 p)
        {
            float xy = Mathf.PerlinNoise(p.x, p.y);
            float yz = Mathf.PerlinNoise(p.y + 31.4f, p.z);
            float zx = Mathf.PerlinNoise(p.z + 71.9f, p.x);
            return (xy + yz + zx) / 3f;
        }

        /// <summary>
        /// Tapered tube for trunks and limbs (0.9): base radius 1 at y = 0, <paramref name="topRatio"/> at y = 1, no caps,
        /// cylindrical UVs (bark wraps twice around, repeats along the length).
        /// </summary>
        public static Mesh Frustum(int segments, float topRatio)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int ring = 0; ring <= 1; ring++)
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f, r = ring == 0 ? 1f : topRatio;
                verts.Add(new Vector3(Mathf.Cos(a) * r, ring, Mathf.Sin(a) * r));
                uvs.Add(new Vector2(i / (float)segments * 2f, ring * 3f));
            }
            int row = segments + 1;
            for (int i = 0; i < segments; i++)
            {
                int a = i, b = i + 1, c = row + i, d = row + i + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            var m = new Mesh { name = "Frustum" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Flat unit disc (radius 1) in the XZ plane, facing up. Used for pond water.</summary>
        public static Mesh Disc(int segments)
        {
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                uvs.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
                if (i > 0) { tris.Add(0); tris.Add(i + 1); tris.Add(i); }
            }
            var m = new Mesh { name = "Disc" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// 1.9: a block of rock with an undercut alcove in its front: the Rock Shelter. Local frame: +Z out of the hill, the
        /// front face at z = 0, the back at z = -depth; y = 0 is the shelter floor, the block runs from <paramref name="bottom"/>
        /// (buried) to <paramref name="height"/>. Front-face vertices with |x| ≤ alcoveHalfWidth and y ≤ ceiling are pushed back
        /// to z = -alcoveDepth, so the face itself forms the alcove's back wall, sides and roof: the lowest point of the roof is
        /// exactly <paramref name="ceiling"/> (no noise there in y), which is what the clearance is designed from. Every face is a
        /// grid displaced by a noise function of the undisplaced position, so faces meet without cracks. Box-projected UVs at 2.5 m.
        /// </summary>
        public static Mesh Crag(int seed, float halfWidth, float depth, float height, float bottom,
            float alcoveHalfWidth, float alcoveDepth, float ceiling)
        {
            float o = seed * 3.77f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float[] xs = { -halfWidth, -halfWidth * 0.82f, alcoveHalfWidth * -1.16f, -alcoveHalfWidth, -alcoveHalfWidth * 0.5f, 0f,
                           alcoveHalfWidth * 0.5f, alcoveHalfWidth, alcoveHalfWidth * 1.16f, halfWidth * 0.82f, halfWidth };
            float[] ys = { bottom, 0f, ceiling * 0.35f, ceiling * 0.7f, ceiling, ceiling + 0.4f, (ceiling + 0.4f + height) * 0.5f, height };
            float[] zs = { -depth, -depth * 0.75f, -depth * 0.5f, -depth * 0.25f, 0f };

            Vector3 Displace(Vector3 p, bool alcove)
            {
                float nx = Mathf.PerlinNoise(o + p.y * 0.55f, o + p.z * 0.55f + 11f) - 0.5f;
                float ny = Mathf.PerlinNoise(o + p.x * 0.55f + 23f, o + p.z * 0.55f) - 0.5f;
                float nz = Mathf.PerlinNoise(o + p.x * 0.55f, o + p.y * 0.55f + 37f) - 0.5f;
                Vector3 d = new Vector3(nx, ny, nz) * 0.9f;
                // The top lumps more; the base and the alcove stay true (clearance and footing are designed, not noise).
                if (p.y >= height - 0.01f) d.y += (Mathf.PerlinNoise(o + p.x * 0.3f, o + p.z * 0.3f) - 0.5f) * 1.2f;
                if (alcove) d = new Vector3(d.x * 0.15f, 0f, d.z * 0.25f);
                if (p.y <= bottom + 0.01f) d.y = 0f;
                return p + d;
            }
            bool InAlcove(float x, float y) => Mathf.Abs(x) <= alcoveHalfWidth + 0.001f && y <= ceiling + 0.001f;

            // One face: a grid over (a, b) axes; position(i, j) gives the undisplaced point; uv from two world axes.
            void Face(int na, int nb, System.Func<int, int, Vector3> at, System.Func<int, int, bool> alcove, int uvA, int uvB, bool flip)
            {
                int start = verts.Count;
                for (int j = 0; j < nb; j++)
                for (int i = 0; i < na; i++)
                {
                    Vector3 p = at(i, j);
                    bool al = alcove != null && alcove(i, j);
                    Vector3 v = Displace(p, al);
                    verts.Add(v);
                    uvs.Add(new Vector2(v[uvA], v[uvB]) / 2.5f + new Vector2(seed * 0.13f, seed * 0.29f));
                }
                for (int j = 0; j < nb - 1; j++)
                for (int i = 0; i < na - 1; i++)
                {
                    int a = start + j * na + i, b = a + 1, c = a + na, d = c + 1;
                    if (flip) { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
                    else { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d); }
                }
            }

            // Front (faces +Z) with the alcove pushed back.
            Face(xs.Length, ys.Length, (i, j) =>
            {
                float x = xs[i], y = ys[j];
                return new Vector3(x, y, InAlcove(x, y) ? -alcoveDepth : 0f);
            }, (i, j) => InAlcove(xs[i], ys[j]), 0, 1, true);
            // Back (faces -Z).
            Face(xs.Length, ys.Length, (i, j) => new Vector3(xs[i], ys[j], -depth), null, 0, 1, false);
            // Left (-X) and right (+X).
            Face(zs.Length, ys.Length, (i, j) => new Vector3(-halfWidth, ys[j], zs[i]), null, 2, 1, true);
            Face(zs.Length, ys.Length, (i, j) => new Vector3(halfWidth, ys[j], zs[i]), null, 2, 1, false);
            // Top (+Y) and bottom (-Y).
            Face(xs.Length, zs.Length, (i, j) => new Vector3(xs[i], height, zs[j]), null, 0, 2, false);
            Face(xs.Length, zs.Length, (i, j) => new Vector3(xs[i], bottom, zs[j]), null, 0, 2, true);

            var m = new Mesh { name = "Crag" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        /// <summary>Terrain-hugging ribbon along a closed loop, or an open path when <paramref name="closed"/> is false.</summary>
        public static Mesh TrailRibbon(IReadOnlyList<Vector3> loop, float width, float sampleSpacing, bool closed = true)
        {
            // Resample the path at even spacing.
            var samples = new List<Vector3>();
            float carry = 0f;
            int segments = closed ? loop.Count : loop.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector3 a = loop[i], b = loop[(i + 1) % loop.Count];
                float len = Vector3.Distance(a, b);
                float d = carry;
                while (d < len)
                {
                    samples.Add(Vector3.Lerp(a, b, d / len));
                    d += sampleSpacing;
                }
                carry = d - len;
            }
            if (!closed && loop.Count > 0) samples.Add(loop[loop.Count - 1]);

            float[] offsets = { -0.5f, -0.25f, 0f, 0.25f, 0.5f };
            float[] lift = { 0.015f, 0.05f, 0.06f, 0.05f, 0.015f };
            int cols = offsets.Length;
            int n = samples.Count;
            var verts = new Vector3[(closed ? n + 1 : n) * cols];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(n * (cols - 1) * 6);
            float distance = 0f;

            int rows = closed ? n + 1 : n;
            for (int i = 0; i < rows; i++)
            {
                Vector3 p = samples[i % n];
                Vector3 prev = closed ? samples[(i - 1 + n) % n] : samples[Mathf.Max(0, i - 1)];
                Vector3 next = closed ? samples[(i + 1) % n] : samples[Mathf.Min(n - 1, i + 1)];
                Vector3 tangent = TerrainUtil.Flat(next - prev).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tangent);
                if (i > 0) distance += Vector3.Distance(samples[(i - 1) % n], p);
                for (int c = 0; c < cols; c++)
                {
                    Vector3 v = p + right * (offsets[c] * width);
                    v.y = TerrainUtil.SampleHeight(v) + lift[c];
                    verts[i * cols + c] = v;
                    uvs[i * cols + c] = new Vector2(offsets[c] + 0.5f, distance / 2f);
                }
            }
            for (int i = 0; i < rows - 1; i++)
            for (int c = 0; c < cols - 1; c++)
            {
                int a = i * cols + c, b = a + 1, d = a + cols, e = d + 1;
                tris.Add(a); tris.Add(d); tris.Add(b);
                tris.Add(b); tris.Add(d); tris.Add(e);
            }

            var m = new Mesh { name = "TrailRibbon" };
            if (verts.Length > 65000) m.indexFormat = IndexFormat.UInt32;
            m.vertices = verts;
            m.uv = uvs;
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ================================================================== 1.14: the Nurse Log

        private const int R14TrunkSides = 20;

        /// <summary>
        /// 1.14: one section of a fallen, broken trunk (the Nurse Log). The whole length runs along local +Z from 0 to
        /// <paramref name="length"/>; this mesh covers [<paramref name="from"/>, <paramref name="to"/>] of it, with its vertices
        /// relative to the section's middle ((from + to) / 2), so several sections of one length (same seed) meet without a crack
        /// or a seam in the normals (the surface and its normals are one function of angle and z). +Y is up. Radius tapers
        /// from <paramref name="radiusStart"/> to <paramref name="radiusEnd"/>, flares by <paramref name="flare"/> over the first
        /// 1.6 m (the root end), lumps by at most ±8.5%, and the underside is flattened to 0.9 (settled). A length's end is
        /// capped only in the section that holds it: a broken end (ragged &gt; 0) is torn back by up to <c>ragged</c> metres
        /// in splinters and hollowed with rotten heartwood; ragged = 0 is a flat cap. Submeshes: 0 bark, 1 moss (the upper side:
        /// up to about 65° either side of the top, patchy, standing 2.5 cm proud), 2 heartwood (the end caps).
        /// UVs: one texture repeat per ~1 m round and 1.6 m along (bark materials tile twice and three times on top of that).
        /// </summary>
        public static Mesh FallenTrunk(int seed, float length, float radiusStart, float radiusEnd, float flare,
            float raggedStart, float raggedEnd, float from, float to)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var bark = new List<int>();
            var moss = new List<int>();
            var heart = new List<int>();
            FallenTrunkData(seed, length, radiusStart, radiusEnd, flare, raggedStart, raggedEnd, from, to, v, n, uv, bark, moss, heart);
            var m = new Mesh { name = "FallenTrunk" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.subMeshCount = 3;
            m.SetTriangles(bark, 0);
            m.SetTriangles(moss, 1);
            m.SetTriangles(heart, 2);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        /// <summary>The pure geometry of <see cref="FallenTrunk"/> (no Unity objects: tested outside Unity).</summary>
        public static void FallenTrunkData(int seed, float length, float radiusStart, float radiusEnd, float flare,
            float raggedStart, float raggedEnd, float from, float to,
            List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> bark, List<int> moss, List<int> heart)
        {
            const int S = R14TrunkSides;
            // A fixed number of draws, whatever the section: every section of one length sees the same phases and splinters.
            var rng = new System.Random(seed);
            var ph = new float[8];
            for (int i = 0; i < ph.Length; i++) ph[i] = (float)rng.NextDouble() * Mathf.PI * 2f;
            var jagS = new float[S];
            var jagE = new float[S];
            for (int i = 0; i < S; i++) { jagS[i] = (float)rng.NextDouble(); jagE[i] = (float)rng.NextDouble(); }

            float Radius(float th, float z)
            {
                float r = Mathf.Lerp(radiusStart, radiusEnd, Mathf.Clamp01(z / Mathf.Max(0.01f, length)));
                float f = 1f - z / 1.6f;
                if (flare > 0f && f > 0f) r *= 1f + flare * f * f;
                float bump = 0.035f * Mathf.Sin(3f * th + ph[0] + 0.55f * z) + 0.02f * Mathf.Sin(5f * th + ph[1] - 1.1f * z)
                           + 0.015f * Mathf.Sin(2f * th + ph[2] + 1.9f * z) + 0.015f * Mathf.Sin(0.8f * z + ph[3]); // |bump| ≤ 0.085
                return r * (1f + bump);
            }
            float Moss(float th, float z) => Mathf.Sin(th) - 0.42f
                + 0.22f * (0.6f * Mathf.Sin(4f * th + ph[4] + 0.7f * z) + 0.4f * Mathf.Sin(7f * th + ph[5] - 1.3f * z));
            Vector3 Surface(float th, float z)
            {
                float r = Radius(th, z);
                float m = Moss(th, z);
                if (m > 0f) r += 0.025f * Mathf.Clamp01(m * 4f);
                float y = r * Mathf.Sin(th);
                if (y < 0f) y *= 0.9f;
                return new Vector3(r * Mathf.Cos(th), y, z);
            }
            Vector3 Normal(float th, float z)
            {
                const float e = 0.01f;
                Vector3 dth = Surface(th + e, z) - Surface(th - e, z), dz = Surface(th, z + e) - Surface(th, z - e);
                return Vector3.Cross(dth, dz).normalized; // outward (checked: θ = 0 gives +X)
            }
            float Jag(float[] jag, int i, float th) => 0.55f * jag[i % S] + 0.45f * (0.5f + 0.5f * Mathf.Sin(3f * th + ph[6]));

            bool capS = from <= 1e-4f, capE = to >= length - 1e-4f;
            float insS = capS && raggedStart > 0f ? raggedStart + 0.08f : 0f, insE = capE && raggedEnd > 0f ? raggedEnd + 0.08f : 0f;
            var zs = new List<float> { from };
            float a0 = from + insS, a1 = to - insE;
            if (a1 < a0 + 0.05f) { a0 = from + (to - from) * 0.33f; a1 = from + (to - from) * 0.67f; } // a short section: keep the order
            if (insS > 0f) zs.Add(a0);
            int steps = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 0.3f));
            for (int k = 1; k < steps; k++) zs.Add(Mathf.Lerp(a0, a1, k / (float)steps));
            if (insE > 0f || steps > 0) zs.Add(a1);
            zs.Add(to);
            // Remove duplicates (when no inset, a0 == from and a1 == to).
            for (int k = zs.Count - 1; k > 0; k--) if (zs[k] - zs[k - 1] < 1e-4f) zs.RemoveAt(k);

            float zc = (from + to) * 0.5f;
            float rMean = (radiusStart + radiusEnd) * 0.5f;
            float wraps = Mathf.Max(1f, Mathf.Round(2f * Mathf.PI * rMean / 1f));
            int rings = zs.Count;
            int start = v.Count;
            for (int k = 0; k < rings; k++)
            for (int i = 0; i <= S; i++)
            {
                float th = i / (float)S * Mathf.PI * 2f;
                float z = zs[k];
                if (k == 0 && capS && raggedStart > 0f) z = from + raggedStart * Jag(jagS, i, th);
                if (k == rings - 1 && capE && raggedEnd > 0f) z = to - raggedEnd * Jag(jagE, i, th);
                Vector3 p = Surface(th, z);
                v.Add(new Vector3(p.x, p.y, p.z - zc));
                n.Add(Normal(th, z));
                uv.Add(new Vector2(i / (float)S * wraps, z / 1.6f));
            }
            int row = S + 1;
            for (int k = 0; k < rings - 1; k++)
            for (int i = 0; i < S; i++)
            {
                int a = start + k * row + i, b = a + 1, c = a + row, d = c + 1;
                float th = (i + 0.5f) / S * Mathf.PI * 2f, z = (zs[k] + zs[k + 1]) * 0.5f;
                var list = Moss(th, z) > 0f ? moss : bark;
                list.Add(a); list.Add(b); list.Add(c);
                list.Add(b); list.Add(d); list.Add(c);
            }

            // End caps: a fan from a centre recessed into the wood (a broken end is hollowed by rot; a flat end is not).
            void Cap(int ringIndex, bool atEnd, float ragged)
            {
                float rec = ragged > 0f ? ragged * 0.5f + 0.12f : 0f;
                float zEdge = atEnd ? zs[rings - 1] : zs[0];
                float zCentre = atEnd ? zEdge - rec : zEdge + rec;
                Vector3 outward = atEnd ? Vector3.forward : Vector3.back;
                int c0 = v.Count;
                v.Add(new Vector3(0f, -0.05f * rMean, zCentre - zc));
                n.Add(outward);
                uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= S; i++)
                {
                    Vector3 p = v[start + ringIndex * row + i];
                    v.Add(p);
                    n.Add(outward);
                    uv.Add(new Vector2(p.x / 1f + 0.5f, p.y / 1f + 0.5f));
                }
                for (int i = 0; i < S; i++)
                {
                    if (atEnd) { heart.Add(c0); heart.Add(c0 + 1 + i); heart.Add(c0 + 2 + i); }
                    else { heart.Add(c0); heart.Add(c0 + 2 + i); heart.Add(c0 + 1 + i); }
                }
            }
            if (capS) Cap(0, false, raggedStart);
            if (capE) Cap(rings - 1, true, raggedEnd);
        }

        /// <summary>1.14: the rim radius of <see cref="RootPlate"/> at angle <paramref name="theta"/> (0.81 to 1.19 of <paramref name="radius"/>).</summary>
        public static float RootPlateRim(int seed, float radius, float theta)
        {
            var rng = new System.Random(seed);
            float p0 = (float)rng.NextDouble() * 6.2832f, p1 = (float)rng.NextDouble() * 6.2832f, p2 = (float)rng.NextDouble() * 6.2832f;
            return radius * (1f + 0.09f * Mathf.Sin(3f * theta + p0) + 0.06f * Mathf.Sin(5f * theta + p1) + 0.04f * Mathf.Sin(11f * theta + p2));
        }

        /// <summary>
        /// 1.14: the torn root plate of a windthrown tree: a ragged disc standing in the local XY plane (rim
        /// <see cref="RootPlateRim"/>), <paramref name="thickness"/> thick, its front (+Z, the torn underside of the roots) domed
        /// out by 0.2 × radius, its back (−Z, where the trunk was) by 0.08 × radius. One material (earth); separate vertices per
        /// face, so the rim edge stays sharp. Planar UVs at 1 m.
        /// </summary>
        public static Mesh RootPlate(int seed, float radius, float thickness)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            RootPlateData(seed, radius, thickness, v, uv, tris);
            var m = new Mesh { name = "RootPlate" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        /// <summary>The pure geometry of <see cref="RootPlate"/> (tested outside Unity).</summary>
        public static void RootPlateData(int seed, float radius, float thickness, List<Vector3> v, List<Vector2> uv, List<int> tris)
        {
            const int S = 28;
            float[] fr = { 0.35f, 0.7f, 1f };
            float half = thickness * 0.5f, domeF = 0.2f * radius, domeB = 0.08f * radius;
            var rng = new System.Random(seed + 101);
            float lump = (float)rng.NextDouble() * 6.2832f;
            var rim = new float[S + 1];
            for (int i = 0; i <= S; i++) rim[i] = RootPlateRim(seed, radius, i / (float)S * Mathf.PI * 2f);

            void Face(bool front)
            {
                float sgn = front ? 1f : -1f;
                int c0 = v.Count;
                v.Add(new Vector3(0f, 0f, sgn * (half + (front ? domeF : domeB))));
                uv.Add(new Vector2(0.5f, 0.5f));
                for (int j = 0; j < fr.Length; j++)
                for (int i = 0; i <= S; i++)
                {
                    float th = i / (float)S * Mathf.PI * 2f, f = fr[j];
                    float z = sgn * (half + (front ? domeF : domeB) * (1f - f * f));
                    if (front) z += 0.06f * radius * Mathf.Sin(5f * th + lump) * f * (1f - f) * 4f;
                    var p = new Vector3(Mathf.Cos(th) * rim[i] * f, Mathf.Sin(th) * rim[i] * f, z);
                    v.Add(p);
                    uv.Add(new Vector2(p.x + 0.5f, p.y + 0.5f));
                }
                int row = S + 1;
                for (int i = 0; i < S; i++)
                {
                    int a = c0 + 1 + i, b = a + 1;
                    if (front) { tris.Add(c0); tris.Add(a); tris.Add(b); }
                    else { tris.Add(c0); tris.Add(b); tris.Add(a); }
                }
                for (int j = 0; j < fr.Length - 1; j++)
                for (int i = 0; i < S; i++)
                {
                    int a = c0 + 1 + j * row + i, b = a + 1, c = a + row, d = c + 1;
                    if (front) { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(b); tris.Add(c); tris.Add(d); }
                    else { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c); }
                }
            }
            Face(true);
            Face(false);
            // The rim band, front edge to back edge, facing outward.
            float circ = Mathf.Max(1f, Mathf.Round(2f * Mathf.PI * radius));
            int r0 = v.Count;
            for (int i = 0; i <= S; i++)
            {
                float th = i / (float)S * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(th) * rim[i], Mathf.Sin(th) * rim[i], half));
                v.Add(new Vector3(Mathf.Cos(th) * rim[i], Mathf.Sin(th) * rim[i], -half));
                uv.Add(new Vector2(i / (float)S * circ, 0f));
                uv.Add(new Vector2(i / (float)S * circ, thickness));
            }
            for (int i = 0; i < S; i++)
            {
                int a = r0 + i * 2, c = a + 1, b = a + 2, d = a + 3; // a, b front edge; c, d back edge
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }
    }
}
