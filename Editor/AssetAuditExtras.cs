using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WildLens.EditorTools
{
    /// <summary>
    /// 1.13: what the Asset Audit says about packs that are NOT animals, so one pasted report describes them all:
    ///   * a pack inventory by file kind (models, prefabs, images, audio, scripts, assembly definitions, scenes), which finds packs with no
    ///     models at all (a sprite pack, a script pack): the model tables never could;
    ///   * "Bridges and built structures": bridges, boardwalks, piers, fences, gates, cabins, benches, signs... with size, long axis, colliders,
    ///     parts, pipeline, and which could serve as a footbridge;
    ///   * "Icons and UI art": sprites and textures under icon, UI, HUD, menu or button folders, per folder, with file names, and the names
    ///     WildLens could use (camera, settings, sound...);
    ///   * "UI prefabs and scripts from packs": prefabs whose root is a Canvas or RectTransform (read from the prefab file's text, nothing loaded),
    ///     and per pack the scripts, assembly definitions, namespaces and UI libraries they use.
    /// Read-only. Every asset is wrapped in its own try/catch; no instance-ID APIs.
    /// </summary>
    internal static class AssetAuditExtras
    {
        private const int StructureLoadCap = 300;   // prefabs and models opened for the bridge table
        private const int IconLoadCap = 600;        // textures opened for pixel sizes (a name-only list covers the rest)
        private const int PrefabSniffCap = 6000;    // prefab files whose first bytes are read for a RectTransform
        private const int FilesPerFolder = 40;
        private const int PackRowCap = 150;

        private static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".tiff", ".bmp", ".gif", ".exr", ".hdr", ".svg", ".webp", ".psb" };
        private static readonly string[] ModelExt = { ".fbx", ".obj", ".blend", ".dae", ".3ds", ".gltf", ".glb", ".max", ".ma", ".mb" };
        private static readonly string[] AudioExt = { ".wav", ".mp3", ".ogg", ".aif", ".aiff", ".flac" };

        // Outdoor structures only. "bridge" words come first: they are the ones that could be a footbridge.
        private static readonly string[] BridgeWords = { "bridge", "footbridge", "boardwalk", "walkway", "pier", "dock", "jetty", "plank", "planks" };
        private static readonly string[] OtherStructureWords =
            { "stairs", "stair", "steps", "fence", "gate", "railing", "handrail", "cabin", "hut", "shed", "bench", "sign", "signpost", "post", "shelter", "platform", "picnic", "lookout", "tower" };

        // Folder words that mark UI art, and the icon names WildLens could use.
        private static readonly string[] IconFolderWords = { "icon", "icons", "ui", "gui", "hud", "button", "buttons", "menu", "casual" };
        private static readonly string[] UiPackWords = { "ui", "gui", "hud", "menu", "button", "buttons", "settings", "options", "canvas", "panel", "popup", "dialog", "window", "slider", "toggle", "dropdown", "icons", "icon", "casual" };
        private static readonly (string label, string[] words)[] UsefulIcons =
        {
            ("camera", new[] { "camera", "photo", "shutter", "lens" }), ("journal", new[] { "book", "journal", "notebook", "diary" }),
            ("binoculars", new[] { "binocular", "binoculars" }), ("leaf", new[] { "leaf", "tree" }), ("paw", new[] { "paw", "footprint" }),
            ("bird", new[] { "bird", "feather" }), ("bug", new[] { "bug", "insect", "butterfly", "bee" }), ("flower", new[] { "flower", "plant" }),
            ("mushroom", new[] { "mushroom" }), ("map", new[] { "map", "compass" }), ("settings", new[] { "settings", "setting", "gear", "cog", "options", "wrench" }),
            ("sound", new[] { "sound", "volume", "speaker", "music", "mute", "audio" }), ("mouse", new[] { "mouse" }), ("keyboard", new[] { "keyboard" }),
            ("key", new[] { "key" }), ("arrow", new[] { "arrow", "left", "right", "next", "back" }), ("check", new[] { "check", "tick", "ok", "yes", "confirm" }),
            ("close", new[] { "close", "cross", "x", "cancel", "exit" }), ("play", new[] { "play", "resume", "start" }), ("pause", new[] { "pause" }),
            ("home", new[] { "home", "house" }), ("info", new[] { "info", "information", "help" }), ("sun", new[] { "sun", "sunny" }), ("moon", new[] { "moon", "night" }),
            ("weather", new[] { "rain", "cloud", "weather", "storm", "snow" }), ("bike", new[] { "bike", "motorcycle", "motorbike", "scooter" }),
        };

        // ------------------------------------------------------------------ one pass over every path

        private class PackFiles
        {
            public int models, prefabs, images, audio, scripts, scenes, materials, other;
            public readonly List<string> asmdefs = new List<string>();
            public readonly List<string> scriptPaths = new List<string>();
            public readonly List<string> prefabPaths = new List<string>();
        }

        private static bool Skip(string path) =>
            string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", System.StringComparison.Ordinal) || path.StartsWith(GeneratedAssets.Root + "/", System.StringComparison.Ordinal) ||
            path.Contains("/Gizmos/");

        private static bool InList(string ext, string[] list) { foreach (var e in list) if (e == ext) return true; return false; }

        private static SortedDictionary<string, PackFiles> Inventory()
        {
            var packs = new SortedDictionary<string, PackFiles>(System.StringComparer.Ordinal);
            string[] all;
            try { all = AssetDatabase.GetAllAssetPaths(); } catch (System.Exception) { return packs; }
            foreach (string path in all)
            {
                try
                {
                    if (Skip(path)) continue;
                    string ext = Path.GetExtension(path).ToLowerInvariant();
                    if (ext.Length == 0 || ext == ".meta") continue; // a folder
                    string pack = AssetAudit.PackOf(path);
                    if (!packs.TryGetValue(pack, out var p)) packs[pack] = p = new PackFiles();
                    if (ext == ".prefab") { p.prefabs++; p.prefabPaths.Add(path); }
                    else if (InList(ext, ModelExt)) p.models++;
                    else if (InList(ext, ImageExt)) p.images++;
                    else if (InList(ext, AudioExt)) p.audio++;
                    else if (ext == ".cs") { p.scripts++; p.scriptPaths.Add(path); }
                    else if (ext == ".asmdef" || ext == ".asmref") p.asmdefs.Add(Path.GetFileName(path));
                    else if (ext == ".unity") p.scenes++;
                    else if (ext == ".mat") p.materials++;
                    else p.other++;
                }
                catch (System.Exception) { /* one odd path never stops the report */ }
            }
            return packs;
        }

        // ------------------------------------------------------------------ small text helpers

        private static string Esc(string s) => (s ?? "").Replace("|", "\\|").Replace("\n", " ");
        private static string Num(float f) => f.ToString("0.0#", CultureInfo.InvariantCulture);

        private static List<string> Words(string text)
        {
            var words = new List<string>();
            if (string.IsNullOrEmpty(text)) return words;
            string s = System.Text.RegularExpressions.Regex.Replace(text, "([a-z])([A-Z])", "$1 $2");
            foreach (var w in System.Text.RegularExpressions.Regex.Split(s.ToLowerInvariant(), "[^a-z]+")) if (w.Length > 0) words.Add(w);
            return words;
        }

        /// <summary>1.13: whether a name is a post-processing asset ("PostProcess", "PostProcessing", "Post_Processing_Profile"): its "post" is not a fence post.</summary>
        private static bool IsPostProcessName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var sb = new StringBuilder();
            foreach (char c in name) if (char.IsLetter(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString().Contains("postprocess");
        }

        /// <summary>
        /// 1.13: a texture's pixel size without loading it: the importer's GetSourceTextureWidthAndHeight (Unity 2021.2+, called by reflection so any version compiles), else false
        /// and the caller loads the texture.
        /// </summary>
        private static bool TryImporterSize(string path, out int w, out int h)
        {
            w = 0; h = 0;
            try
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) return false;
                var m = typeof(TextureImporter).GetMethod("GetSourceTextureWidthAndHeight", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance, null, new[] { typeof(int).MakeByRefType(), typeof(int).MakeByRefType() }, null);
                if (m == null) return false;
                var args = new object[] { 0, 0 };
                m.Invoke(importer, args);
                w = (int)args[0]; h = (int)args[1];
                return w > 0 && h > 0;
            }
            catch (System.Exception) { return false; }
        }

        private static bool HasWord(List<string> words, string[] keys)
        {
            foreach (var w in words)
                foreach (var k in keys)
                    if (w == k || w == k + "s" || w == k + "es") return true;
            return false;
        }

        // ------------------------------------------------------------------ the report

        /// <summary>The four sections, once as the full text and once in a short form for the clipboard.</summary>
        internal static void Build(bool hasRp, bool hdrp, out string full, out string brief)
        {
            var packs = Inventory();
            string inventory = InventorySection(packs);
            var structures = StructureRows(hasRp, hdrp, out int structureMatches, out bool structuresCapped);
            var icons = IconFolders(out int iconFilesTotal, out int iconsLoaded, out bool iconsCapped);
            var ui = UiPacks(packs, out int sniffed, out bool sniffCapped);

            var f = new StringBuilder();
            f.Append(inventory);
            f.Append(BridgesSection(structures, structureMatches, structuresCapped, false));
            f.Append(IconsSection(icons, iconFilesTotal, iconsLoaded, iconsCapped, false));
            f.Append(UiSection(ui, sniffed, sniffCapped, false));
            string fittings = PackFittings.AuditSection(); // 1.14: what the hanging footbridge and the cog icon fittings find, and what the open scene wears
            f.Append(fittings);
            full = f.ToString();

            var b = new StringBuilder();
            b.Append(InventorySectionBrief(packs));
            b.Append(BridgesSection(structures, structureMatches, structuresCapped, true));
            b.Append(IconsSection(icons, iconFilesTotal, iconsLoaded, iconsCapped, true));
            b.Append(UiSection(ui, sniffed, sniffCapped, true));
            b.Append(fittings);
            brief = b.ToString();
        }

        // ---- pack inventory

        private static string InventorySection(SortedDictionary<string, PackFiles> packs)
        {
            var sb = new StringBuilder();
            sb.Append("## Pack inventory (every kind of file)\n\nThe model tables above only see models and prefabs. This counts EVERYTHING under Assets/ by top-level folder, so a pack with no models at all " +
                      "(sprites, a menu kit, scripts) shows up. Generated WildLens files are left out.\n\n");
            if (packs.Count == 0) { sb.Append("Nothing found.\n\n"); return sb.ToString(); }
            sb.Append("| Pack | Models | Prefabs | Images | Audio | C# scripts | Assembly definitions | Scenes | Materials | Other |\n|---|---|---|---|---|---|---|---|---|---|\n");
            int n = 0;
            foreach (var kv in packs)
            {
                if (++n > PackRowCap) { sb.Append($"| +{packs.Count - PackRowCap} more packs | | | | | | | | | |\n"); break; }
                var p = kv.Value;
                sb.Append($"| {Esc(kv.Key)} | {p.models} | {p.prefabs} | {p.images} | {p.audio} | {p.scripts} | {(p.asmdefs.Count == 0 ? "-" : string.Join(", ", p.asmdefs.GetRange(0, Mathf.Min(4, p.asmdefs.Count))))} | {p.scenes} | {p.materials} | {p.other} |\n");
            }
            sb.Append('\n');
            return sb.ToString();
        }

        private static string InventorySectionBrief(SortedDictionary<string, PackFiles> packs)
        {
            var sb = new StringBuilder();
            sb.Append("## Pack inventory (every kind of file)\n\n");
            if (packs.Count == 0) { sb.Append("Nothing found.\n\n"); return sb.ToString(); }
            sb.Append("| Pack | Models | Prefabs | Images | Audio | Scripts | asmdef |\n|---|---|---|---|---|---|---|\n");
            int n = 0;
            foreach (var kv in packs)
            {
                if (++n > 40) { sb.Append($"| +{packs.Count - 40} more packs | | | | | | |\n"); break; }
                var p = kv.Value;
                sb.Append($"| {Esc(kv.Key)} | {p.models} | {p.prefabs} | {p.images} | {p.audio} | {p.scripts} | {p.asmdefs.Count} |\n");
            }
            sb.Append('\n');
            return sb.ToString();
        }

        // ---- bridges and built structures

        private class Structure
        {
            public string path, pack, word;
            public bool bridgeish;
            public int tris, colliders, parts;
            public Vector3 size;
            public bool measured;
            public string longAxis = "-", pipeline = "-", footbridge = "-";
        }

        private static List<Structure> StructureRows(bool hasRp, bool hdrp, out int matches, out bool capped)
        {
            var rows = new List<Structure>();
            matches = 0; capped = false;
            string[] guids;
            try { guids = AssetDatabase.FindAssets("t:GameObject", new[] { "Assets" }); } catch (System.Exception) { return rows; }
            var seen = new HashSet<string>();
            var candidates = new List<Structure>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Skip(path) || path.Contains("/Editor/") || path.Contains("@") || !seen.Add(path)) continue;
                var nameWords = Words(Path.GetFileNameWithoutExtension(path));
                var pathWords = Words(path);
                string word = null; bool bridgeish = false;
                foreach (var w in BridgeWords) if (HasWord(nameWords, new[] { w })) { word = w; bridgeish = true; break; }
                if (word == null) foreach (var w in BridgeWords) if (HasWord(pathWords, new[] { w })) { word = w; bridgeish = true; break; }
                if (word == null) foreach (var w in OtherStructureWords)
                {
                    if (w == "post" && IsPostProcessName(Path.GetFileNameWithoutExtension(path))) continue; // 1.13: "post" is a fence post, never "PostProcess" or "PostProcessing"
                    if (HasWord(nameWords, new[] { w })) { word = w; break; }
                }
                if (word == null) continue;
                if (System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(path).ToLowerInvariant(), "lod[1-9]")) continue; // a lower level of detail
                candidates.Add(new Structure { path = path, pack = AssetAudit.PackOf(path), word = word, bridgeish = bridgeish });
            }
            matches = candidates.Count;
            // Bridges first, then by path, so the cap keeps the ones that matter.
            candidates.Sort((a, b) => a.bridgeish != b.bridgeish ? (a.bridgeish ? -1 : 1) : string.CompareOrdinal(a.path, b.path));
            int loaded = 0;
            foreach (var c in candidates)
            {
                if (loaded >= StructureLoadCap) { capped = true; break; }
                loaded++;
                try { Measure(c, hasRp, hdrp); }
                catch (System.Exception e) { c.pipeline = "unreadable (" + e.Message + ")"; }
                rows.Add(c);
                if (loaded % 100 == 0) EditorUtility.UnloadUnusedAssetsImmediate();
            }
            if (loaded > 0) EditorUtility.UnloadUnusedAssetsImmediate();
            return rows;
        }

        private static void Measure(Structure s, bool hasRp, bool hdrp)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(s.path);
            if (go == null) { s.pipeline = "not loadable"; return; }
            bool any = false; Bounds bounds = new Bounds();
            var shaders = new SortedSet<string>();
            var mats = new HashSet<Material>();
            int parts = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                parts++;
                Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : (r is MeshRenderer ? r.GetComponent<MeshFilter>()?.sharedMesh : null);
                if (mesh != null)
                {
                    for (int k = 0; k < mesh.subMeshCount; k++)
                        if (mesh.GetTopology(k) == MeshTopology.Triangles) s.tris += (int)(mesh.GetIndexCount(k) / 3);
                    var b = MeshBounds(mesh, r.transform, go.transform);
                    if (!any) { bounds = b; any = true; } else bounds.Encapsulate(b);
                }
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) { shaders.Add("(no material)"); continue; }
                    mats.Add(m);
                    shaders.Add(m.shader != null ? m.shader.name : "(missing shader)");
                }
            }
            s.parts = parts;
            s.colliders = go.GetComponentsInChildren<Collider>(true).Length;
            if (any)
            {
                s.measured = true;
                s.size = bounds.size;
                float x = s.size.x, y = s.size.y, z = s.size.z;
                s.longAxis = x >= y && x >= z ? "X" : y >= x && y >= z ? "Y" : "Z";
                s.footbridge = FootbridgeVerdict(s);
            }
            var issues = new SortedSet<string>();
            foreach (var sn in shaders) { string issue = AnimalPrefabFactory.PipelineIssue(sn, hasRp, hdrp); if (issue != null) issues.Add(issue); }
            if (hasRp && !hdrp && AnimalPrefabFactory.UrpActive())
                foreach (var m in mats)
                {
                    string issue = AnimalPrefabFactory.UrpDrawIssue(m);
                    if (issue != null && !issue.StartsWith("built-in", System.StringComparison.Ordinal)) issues.Add((m.shader != null ? m.shader.name : "?") + ": " + issue);
                }
            s.pipeline = issues.Count == 0 ? "yes" : "NO: " + string.Join(", ", issues);
        }

        /// <summary>The mesh's bounds in the model root's own space (so a prefab's rotation or scale at the root does not confuse the size).</summary>
        private static Bounds MeshBounds(Mesh mesh, Transform t, Transform root)
        {
            var m = root.worldToLocalMatrix * t.localToWorldMatrix;
            var b = mesh.bounds;
            Bounds result = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + new Vector3((i & 1) == 0 ? -b.extents.x : b.extents.x, (i & 2) == 0 ? -b.extents.y : b.extents.y, (i & 4) == 0 ? -b.extents.z : b.extents.z);
                result.Encapsulate(m.MultiplyPoint3x4(corner));
            }
            return result;
        }

        /// <summary>
        /// A footbridge for the reserve is 3 to 14 m long, 1 to 3 m wide and roughly flat. Judged by the sorted sizes, so a model stored on its side still counts:
        /// longest 3-14 m, middle 1-3 m, thinnest at most a third of the length (a deck with railings, not a tower).
        /// </summary>
        private static string FootbridgeVerdict(Structure s)
        {
            if (!s.bridgeish) return "-";
            var a = new[] { s.size.x, s.size.y, s.size.z };
            System.Array.Sort(a);
            float len = a[2], width = a[1], thick = a[0];
            if (len < 3f) return $"no (only {Num(len)} m long)";
            if (len > 14f) return $"no ({Num(len)} m long)";
            if (width < 1f) return $"no ({Num(width)} m wide)";
            if (width > 3f) return $"no ({Num(width)} m wide)";
            if (thick > len / 3f) return "no (not flat)";
            return "YES";
        }

        private static string BridgesSection(List<Structure> rows, int matches, bool capped, bool brief)
        {
            var sb = new StringBuilder();
            sb.Append("## Bridges and built structures\n\n");
            if (rows.Count == 0)
            {
                sb.Append("No model or prefab has a bridge, boardwalk, walkway, pier, dock, jetty, stairs, fence, gate, railing, cabin, hut, shed, bench, sign or post word in its name (or, for bridges, its folders).\n\n");
                return sb.ToString();
            }
            int footbridges = rows.FindAll(r => r.footbridge == "YES").Count;
            sb.Append($"{matches} models and prefabs named like outdoor structures; {rows.Count} measured{(capped ? $" (capped at {StructureLoadCap}: bridges first)" : "")}; **{footbridges} could serve as a footbridge** (3-14 m long, 1-3 m wide, roughly flat). Size is length x height x depth in the asset's own space; the LONG axis is named.\n\n");
            sb.Append("| Asset | Word | Tris | Size (m) x/y/z | Long axis | Colliders | Parts | Pipeline OK | Footbridge? |\n|---|---|---|---|---|---|---|---|---|\n");
            int limit = brief ? 14 : int.MaxValue, n = 0, skipped = 0;
            // Footbridge candidates and other bridges first, in the short form too.
            var ordered = new List<Structure>(rows);
            ordered.Sort((a, b) => (a.footbridge == "YES" ? 0 : a.bridgeish ? 1 : 2).CompareTo(b.footbridge == "YES" ? 0 : b.bridgeish ? 1 : 2));
            foreach (var r in ordered)
            {
                if (n >= limit) { skipped++; continue; }
                n++;
                string size = r.measured ? $"{Num(r.size.x)} x {Num(r.size.y)} x {Num(r.size.z)}" : "-";
                sb.Append($"| {Esc(r.path)} | {r.word} | {(r.measured ? r.tris.ToString() : "-")} | {size} | {r.longAxis} | {r.colliders} | {r.parts} | {Esc(r.pipeline)} | {Esc(r.footbridge)} |\n");
            }
            if (skipped > 0) sb.Append($"| +{skipped} more in the file | | | | | | | | |\n");
            sb.Append('\n');
            return sb.ToString();
        }

        // ---- icons and UI art

        private class IconFolder
        {
            public string folder;
            public int count;
            public int minW = int.MaxValue, minH = int.MaxValue, maxW, maxH, measured;
            public readonly List<string> names = new List<string>();   // up to FilesPerFolder, in path order
            public readonly List<string> allStems = new List<string>(); // every file name, for the "useful" matching
        }

        private static List<IconFolder> IconFolders(out int total, out int loaded, out bool capped)
        {
            var folders = new SortedDictionary<string, IconFolder>(System.StringComparer.Ordinal);
            total = 0; loaded = 0; capped = false;
            int fullLoads = 0;
            var paths = new SortedSet<string>(System.StringComparer.Ordinal);
            try
            {
                foreach (string g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" })) paths.Add(AssetDatabase.GUIDToAssetPath(g));
                foreach (string g in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets" })) paths.Add(AssetDatabase.GUIDToAssetPath(g));
            }
            catch (System.Exception) { }
            foreach (string path in paths)
            {
                try
                {
                    if (Skip(path) || !InList(Path.GetExtension(path).ToLowerInvariant(), ImageExt)) continue;
                    string dir = Path.GetDirectoryName(path).Replace('\\', '/');
                    if (!HasWord(Words(dir), IconFolderWords)) continue;
                    total++;
                    if (!folders.TryGetValue(dir, out var f)) folders[dir] = f = new IconFolder { folder = dir };
                    f.count++;
                    string stem = Path.GetFileNameWithoutExtension(path);
                    f.allStems.Add(stem);
                    if (f.names.Count < FilesPerFolder) f.names.Add(stem);
                    if (loaded >= IconLoadCap) { capped = true; continue; }
                    loaded++;
                    int tw, th;
                    if (!TryImporterSize(path, out tw, out th))
                    {
                        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path); // fallback: the cap above bounds how many full textures are ever loaded
                        if (tex == null) continue;
                        tw = tex.width; th = tex.height;
                        if (++fullLoads % 100 == 0) EditorUtility.UnloadUnusedAssetsImmediate();
                    }
                    f.measured++;
                    f.minW = Mathf.Min(f.minW, tw); f.minH = Mathf.Min(f.minH, th);
                    f.maxW = Mathf.Max(f.maxW, tw); f.maxH = Mathf.Max(f.maxH, th);
                }
                catch (System.Exception) { /* a texture that will not load is still counted by name */ }
            }
            if (fullLoads > 0) EditorUtility.UnloadUnusedAssetsImmediate();
            return new List<IconFolder>(folders.Values);
        }

        private static string IconsSection(List<IconFolder> folders, int total, int loaded, bool capped, bool brief)
        {
            var sb = new StringBuilder();
            sb.Append("## Icons and UI art\n\n");
            if (folders.Count == 0)
            {
                sb.Append("No sprites or textures sit under a folder named icon, icons, ui, gui, hud, button(s), menu or casual (any ancestor folder counts).\n\n");
                return sb.ToString();
            }
            sb.Append($"{total} images in {folders.Count} folders whose path has icon, ui, gui, hud, button, menu or casual. Pixel sizes were read from {loaded} of them" +
                      (capped ? $" (capped at {IconLoadCap}; the rest are counted and named only)" : "") + $". File names are listed up to {(brief ? 15 : FilesPerFolder)} per folder.\n\n");

            // What WildLens could use, over every name in these folders.
            var hits = new List<string>();
            foreach (var (label, words) in UsefulIcons)
            {
                var found = new List<string>();
                foreach (var f in folders)
                    foreach (var stem in f.allStems)
                    {
                        if (found.Count >= 6) break;
                        if (HasWord(Words(stem), words) && !found.Contains(stem)) found.Add(stem);
                    }
                if (found.Count > 0) hits.Add($"**{label}**: {string.Join(", ", found)}");
            }
            sb.Append("Names WildLens could use: " + (hits.Count == 0 ? "none of camera, photo, book, binocular, leaf, paw, bird, bug, flower, mushroom, map, settings, sound, mouse, keyboard, key, arrow, check, close, play, pause, home, info, sun, moon, weather, bike appear in the file names." : string.Join("; ", hits) + ".") + "\n\n");

            sb.Append("| Folder | Images | Pixel size (min - max) | File names |\n|---|---|---|---|\n");
            int rowLimit = brief ? 12 : int.MaxValue, rows = 0, skipped = 0, nameLimit = brief ? 15 : FilesPerFolder;
            foreach (var f in folders)
            {
                if (rows >= rowLimit) { skipped++; continue; }
                rows++;
                string size = f.measured == 0 ? "-" : (f.minW == f.maxW && f.minH == f.maxH ? $"{f.minW}x{f.minH}" : $"{f.minW}x{f.minH} - {f.maxW}x{f.maxH}");
                var names = f.names.Count > nameLimit ? f.names.GetRange(0, nameLimit) : f.names;
                sb.Append($"| {Esc(f.folder)} | {f.count} | {size} | {Esc(string.Join(", ", names))}{(f.count > names.Count ? $" (+{f.count - names.Count} more)" : "")} |\n");
            }
            if (skipped > 0) sb.Append($"| +{skipped} more folders in the file | | | |\n");
            sb.Append('\n');
            return sb.ToString();
        }

        // ---- UI prefabs and scripts

        private class UiPack
        {
            public string pack;
            public int uiPrefabs, scripts;
            public readonly List<string> prefabNames = new List<string>();
            public readonly List<string> asmdefs = new List<string>();
            public readonly SortedSet<string> namespaces = new SortedSet<string>(System.StringComparer.Ordinal);
            public readonly SortedSet<string> uses = new SortedSet<string>(System.StringComparer.Ordinal);
            public bool packNameLooksUi;
        }

        private static readonly (string needle, string label)[] LibraryNeedles =
        {
            ("TMPro", "TextMeshPro"), ("UnityEngine.UI", "uGUI"), ("UnityEngine.UIElements", "UI Toolkit"), ("UnityEngine.InputSystem", "Input System"),
            ("DG.Tweening", "DOTween"), ("UnityEngine.Audio", "Audio mixer"), ("Unity.Localization", "Localization"), ("UnityEngine.Rendering", "SRP/URP"),
        };

        private static List<UiPack> UiPacks(SortedDictionary<string, PackFiles> packs, out int sniffed, out bool capped)
        {
            var result = new List<UiPack>();
            sniffed = 0; capped = false;
            foreach (var kv in packs)
            {
                try
                {
                    var up = new UiPack { pack = kv.Key, scripts = kv.Value.scripts, packNameLooksUi = HasWord(Words(kv.Key), UiPackWords) };
                    up.asmdefs.AddRange(kv.Value.asmdefs);
                    foreach (string pp in kv.Value.prefabPaths)
                    {
                        if (sniffed >= PrefabSniffCap) { capped = true; break; }
                        sniffed++;
                        if (!PrefabRootIsRect(pp)) continue;
                        up.uiPrefabs++;
                        if (up.prefabNames.Count < 20) up.prefabNames.Add(Path.GetFileNameWithoutExtension(pp));
                    }
                    if (up.uiPrefabs == 0 && !(up.packNameLooksUi && (up.scripts > 0 || kv.Value.prefabs > 0))) continue;
                    ReadScriptHeads(kv.Value.scriptPaths, up);
                    result.Add(up);
                }
                catch (System.Exception) { /* one pack never stops the section */ }
            }
            return result;
        }

        /// <summary>
        /// Whether a prefab's root is a RectTransform or carries a Canvas, read from the prefab file's text (nothing is loaded): the first Transform (!u!4) or
        /// RectTransform (!u!224) in the file belongs to the root object, and a Canvas (!u!223) among the first 64 KB marks a canvas prefab. A binary-serialised
        /// prefab cannot be read this way and is skipped (it is not listed).
        /// </summary>
        internal static bool PrefabRootIsRect(string assetPath)
        {
            try
            {
                string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
                using (var fs = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var buf = new byte[65536];
                    int n = fs.Read(buf, 0, buf.Length);
                    string head = Encoding.UTF8.GetString(buf, 0, n);
                    if (!head.StartsWith("%YAML", System.StringComparison.Ordinal)) return false;
                    int rect = head.IndexOf("--- !u!224 &", System.StringComparison.Ordinal);
                    int plain = head.IndexOf("--- !u!4 &", System.StringComparison.Ordinal);
                    int canvas = head.IndexOf("--- !u!223 &", System.StringComparison.Ordinal);
                    if (canvas >= 0) return true;
                    return rect >= 0 && (plain < 0 || rect < plain);
                }
            }
            catch (System.Exception) { return false; }
        }

        private static void ReadScriptHeads(List<string> scriptPaths, UiPack up)
        {
            int read = 0;
            foreach (string sp in scriptPaths)
            {
                if (read >= 30) break;
                read++;
                try
                {
                    string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, sp);
                    using (var fs = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        var buf = new byte[4096];
                        int n = fs.Read(buf, 0, buf.Length);
                        string head = Encoding.UTF8.GetString(buf, 0, n);
                        foreach (var (needle, label) in LibraryNeedles) if (head.Contains("using " + needle)) up.uses.Add(label);
                        int ns = head.IndexOf("namespace ", System.StringComparison.Ordinal);
                        if (ns >= 0)
                        {
                            int end = ns + 10;
                            while (end < head.Length && (char.IsLetterOrDigit(head[end]) || head[end] == '.' || head[end] == '_')) end++;
                            string name = head.Substring(ns + 10, end - ns - 10);
                            if (name.Length > 0 && up.namespaces.Count < 4) up.namespaces.Add(name);
                        }
                    }
                }
                catch (System.Exception) { }
            }
        }

        private static string UiSection(List<UiPack> packs, int sniffed, bool capped, bool brief)
        {
            var sb = new StringBuilder();
            sb.Append("## UI prefabs and scripts from packs\n\n");
            if (packs.Count == 0)
            {
                sb.Append($"No prefab with a Canvas or RectTransform root was found ({sniffed} prefab files read), and no pack has a UI-like name (ui, gui, hud, menu, settings, options, button...) with scripts or prefabs.\n\n");
                return sb.ToString();
            }
            sb.Append($"Prefabs whose root is a RectTransform or carries a Canvas (read from the prefab text: {sniffed} files{(capped ? $", capped at {PrefabSniffCap}" : "")}), and for each pack its scripts, assembly definitions, namespaces and UI libraries " +
                      "(read from the first 4 KB of up to 30 scripts; nothing is compiled or loaded). Whether a menu pack could be referenced safely: an assembly definition means its scripts compile apart from ours and are reachable only by naming that assembly; none means they sit in Assembly-CSharp, which a package cannot reference.\n\n");
            sb.Append("| Pack | UI prefabs | Prefab names (up to 20) | C# scripts | Assembly definitions | Namespaces | Uses |\n|---|---|---|---|---|---|---|\n");
            int limit = brief ? 10 : int.MaxValue, n = 0, skipped = 0;
            foreach (var p in packs)
            {
                if (n >= limit) { skipped++; continue; }
                n++;
                int names = brief ? Mathf.Min(8, p.prefabNames.Count) : p.prefabNames.Count;
                sb.Append($"| {Esc(p.pack)} | {p.uiPrefabs} | {Esc(string.Join(", ", p.prefabNames.GetRange(0, names)))}{(p.uiPrefabs > names ? $" (+{p.uiPrefabs - names})" : "")} | {p.scripts} | " +
                          $"{(p.asmdefs.Count == 0 ? "none" : Esc(string.Join(", ", p.asmdefs.GetRange(0, Mathf.Min(4, p.asmdefs.Count)))))} | {(p.namespaces.Count == 0 ? "-" : Esc(string.Join(", ", p.namespaces)))} | {(p.uses.Count == 0 ? "-" : string.Join(", ", p.uses))} |\n");
            }
            if (skipped > 0) sb.Append($"| +{skipped} more packs in the file | | | | | | |\n");
            sb.Append('\n');
            return sb.ToString();
        }
    }
}
