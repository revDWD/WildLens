using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using WildLens.Data;

namespace WildLens.EditorTools
{
    /// <summary>
    /// Macro Subjects From Packs (1.7): finds butterflies, moths, dragonflies, bees, beetles, mantises, frogs, newts, snails,
    /// fireflies, mushrooms and daisies among the models and prefabs the user has imported, and assigns the best match to the
    /// field notebook's subjects that have no model yet. The small-life counterpart of <see cref="WildlifePackSetup"/>, with
    /// two differences: static meshes are welcome (a mushroom is not animated), and nothing is sized here (the builder scales
    /// each model to the subject's size). Nothing from a pack is copied: the subject asset just points at the user's own prefab.
    /// A subject that already has a model is never touched.
    /// </summary>
    public static class MacroPackSetup
    {
        // <pure-begin>
        // ByFolder: only a folder above the file names the subject (lowest rank). Appended after the originals so the order is stable.
        private enum Kind { None, ByFolder, StandIn, Exact }

        /// <summary>Names that are the subject, then names of things that read like it at macro distance.</summary>
        public static readonly Dictionary<string, (string[] exact, string[] standIn)> Names = new Dictionary<string, (string[], string[])>
        {
            { "monarch_butterfly", (new[] { "monarch", "butterfly" }, new string[0]) },
            { "luna_moth", (new[] { "luna", "moth" }, new string[0]) },
            { "common_whitetail", (new[] { "dragonfly" }, new string[0]) },   // "damselfly" belongs to the jewelwing only
            { "bumble_bee", (new[] { "bumblebee", "bee" }, new[] { "wasp" }) },
            { "ladybird_beetle", (new[] { "ladybug", "ladybird", "ladybeetle" }, new[] { "beetle", "bug" }) },
            // 1.14: "grasshopper" and "toad" now belong to the grasshopper and the toad. A subject keeps whatever model it was given (assignments are never
            // revisited), so this changes nothing a project already has: only a mantis or leopard frog still without a model no longer takes one as a stand-in.
            { "praying_mantis", (new[] { "mantis" }, new[] { "cricket", "stickinsect" }) },
            { "northern_leopard_frog", (new[] { "frog" }, new string[0]) },
            { "red_spotted_newt", (new[] { "newt", "salamander", "eft" }, new[] { "lizard", "gecko" }) },
            { "woodland_snail", (new[] { "snail" }, new[] { "slug" }) },
            { "firefly", (new[] { "firefly", "lightningbug" }, new string[0]) },
            { "woodland_mushroom", (new[] { "mushroom", "toadstool", "fungus", "fungi", "shroom" }, new string[0]) },
            { "oxeye_daisy", (new[] { "daisy", "oxeye" }, new[] { "flower", "wildflower" }) },
            // 1.9: the specific subjects. A generic "butterfly", "bee" or "frog" stays with the monarch, the bumble bee and the leopard frog;
            // these match only when a model names the real thing, so a pack's one butterfly is not handed to four subjects.
            { "eastern_tiger_swallowtail", (new[] { "swallowtail", "papilio" }, new string[0]) },
            { "cabbage_white", (new[] { "cabbagewhite", "pieris" }, new string[0]) },
            { "ebony_jewelwing", (new[] { "jewelwing", "calopteryx", "damselfly" }, new string[0]) },
            // 1.11.2: a pack's plain "Bee" is the bumble bee's (exact) AND, as a stand-in, the honey bee's: both subjects take the same model.
            { "honey_bee", (new[] { "honeybee", "apis" }, new[] { "bee" }) },
            { "green_frog", (new[] { "greenfrog", "clamitans" }, new string[0]) },
            { "gray_treefrog", (new[] { "treefrog", "grayfrog" }, new string[0]) },
            // "redback" alone is a spider and "redbacked" any red-backed animal: the salamander needs its own word beside it (the squashed
            // name, so Red_Backed_Salamander and RedBack_Salamander both read). A pack's plain "Salamander" stays with the newt.
            { "red_backed_salamander", (new[] { "redbackedsalamander", "redbacksalamander", "plethodon" }, new string[0]) },
            { "yellow_fly_agaric", (new[] { "agaric", "amanita", "flyagaric" }, new string[0]) },
            { "turkey_tail", (new[] { "turkeytail", "trametes" }, new[] { "polypore" }) },
            { "common_milkweed", (new[] { "milkweed", "asclepias" }, new string[0]) },
            { "black_eyed_susan", (new[] { "rudbeckia", "blackeyedsusan", "susan" }, new string[0]) },
            { "common_blue_violet", (new[] { "violet" }, new string[0]) },
            { "haircap_moss", (new[] { "haircap", "polytrichum", "moss" }, new string[0]) },
            { "common_cattail", (new[] { "cattail", "typha" }, new string[0]) },
            // 1.11.2: the insect packs. "ant" is a short key (whole word only: never Plant, Elephant, Antler or Antenna); a spider is also a tarantula stand-in.
            { "black_carpenter_ant", (new[] { "carpenterant", "camponotus", "ant" }, new string[0]) },
            { "cabbage_white_caterpillar", (new[] { "caterpillar", "cabbageworm", "inchworm", "larva" }, new string[0]) },
            { "wolf_spider", (new[] { "wolfspider", "hogna", "lycosa", "spider" }, new[] { "tarantula" }) },
            // The yellow lady beetle: only a model that says yellow AND ladybug/ladybird (the squashed name too: "LadybugYellow"), never a recoloured red one.
            { "fourteen_spotted_lady_beetle", (new[] { "ladybugyellow", "ladybirdyellow", "yellowladybug", "yellowladybird", "yellowladybeetle", "ladybeetleyellow", "propylea", "fourteenspotted" }, new string[0]) },
            // 1.14: as strict as 1.9. A generic "butterfly" stays with the monarch, "beetle" with the lady beetle (a stand-in), "salamander" with the newt,
            // "dragonfly" with the whitetail, "spider" with the wolf spider, "mushroom" with the honey mushroom: these match only a model that names the real thing.
            { "six_spotted_tiger_beetle", (new[] { "tigerbeetle", "cicindela" }, new string[0]) },
            { "carolina_grasshopper", (new[] { "grasshopper", "dissosteira", "locust" }, new[] { "cricket" }) },
            { "american_toad", (new[] { "toad", "anaxyrus", "bufo" }, new string[0]) },
            { "spotted_salamander", (new[] { "spottedsalamander", "ambystoma" }, new string[0]) },
            { "dog_day_cicada", (new[] { "cicada", "tibicen", "neotibicen" }, new string[0]) },
            { "mourning_cloak", (new[] { "mourningcloak", "nymphalis", "antiopa" }, new string[0]) },
            { "spring_azure", (new[] { "springazure", "celastrina" }, new string[0]) },
            { "common_green_darner", (new[] { "greendarner", "darner", "anax" }, new string[0]) },
            { "white_trillium", (new[] { "trillium" }, new string[0]) },
            { "canada_goldenrod", (new[] { "goldenrod", "solidago" }, new string[0]) },
            { "artists_conk", (new[] { "artistsconk", "artistconk", "ganoderma", "conk" }, new[] { "bracketfungus", "shelffungus" }) },
            { "fairy_ring_mushroom", (new[] { "fairyring", "marasmius" }, new string[0]) },
            { "cardinal_flower", (new[] { "cardinalflower", "lobelia" }, new string[0]) },
            { "yellow_garden_spider", (new[] { "gardenspider", "argiope", "orbweaver" }, new string[0]) },
        };

        /// <summary>
        /// 1.11.2: words that rule a model out for ONE subject only (a spider web is not a wolf spider, an elephant is no ant, a yellow ladybug is not the pink-red
        /// spotted lady beetle: it is the fourteen-spotted one). Same matching as the name keys: a short word or one ending in "=" is a whole word, a longer one may sit inside a word.
        /// </summary>
        public static readonly Dictionary<string, string[]> SubjectNever = new Dictionary<string, string[]>
        {
            { "ladybird_beetle", new[] { "yellow", "tigerbeetle", "cicindela" } },   // 1.14: a tiger beetle is its own subject
            { "wolf_spider", new[] { "web=", "spiderweb", "cobweb", "spiderman", "spiderlily", "lily=", "plant=", "robot=", "bite=", "gardenspider", "argiope", "orbweaver" } },
            { "black_carpenter_ant", new[] { "antler", "antenna", "hill=", "hole=", "farm=", "elephant", "plant=" } },
            { "cabbage_white_caterpillar", new[] { "cocoon=", "chrysalis", "tractor=", "track=", "tracks=", "treads=" } },
            // 1.14: a "Toad_Stool" is a mushroom, never the toad; a garden spider's web alone is not the spider; a fairy ring that is jewellery is not a fungus.
            { "american_toad", new[] { "stool=", "toadstool", "mushroom", "shroom", "fungus", "fungi" } },
            { "yellow_garden_spider", new[] { "web=", "spiderweb", "cobweb", "spiderman", "spiderlily", "lily=", "plant=", "robot=" } },
            { "fairy_ring_mushroom", new[] { "jewel=", "jewelry", "jewellery", "gold=", "silver=", "diamond" } },
        };

        /// <summary>
        /// 1.11.2: among models that tie on kind, animation and prefab-ness, a name with one of these words comes first, in this order (the pink-red lady beetle
        /// prefers a "Ladybug Red", then a "Ladybug Pink"; a model with none of them is later but still allowed).
        /// </summary>
        public static readonly Dictionary<string, string[]> SubjectPrefer = new Dictionary<string, string[]>
        {
            { "ladybird_beetle", new[] { "red", "pink" } },
        };

        /// <summary>Lower is preferred: the index of the first <see cref="SubjectPrefer"/> word that is a whole word of the stem; 1000 when none (0 for a subject with no preference).</summary>
        internal static int PreferScore(string subjectId, string stem)
        {
            if (subjectId == null || !SubjectPrefer.TryGetValue(subjectId, out var words)) return 0;
            var w = Words(stem ?? "");
            for (int i = 0; i < words.Length; i++) if (w.Contains(words[i])) return i;
            return 1000;
        }

        private static readonly string[] OtherPipelineWords = { "hdrp", "builtin", "birp", "legacy", "standard" };

        /// <summary>
        /// 2 for a model under a URP folder ("Prefabs/URP"), 0 under another pipeline's folder (HDRP, Built-in, Standard, Legacy), 1 otherwise. Used only to
        /// break ties: the same Bee under Prefabs/URP and Prefabs/HDRP gives the URP one.
        /// </summary>
        internal static int PipelineScore(string[] ancestors)
        {
            bool urp = false;
            if (ancestors != null)
                foreach (var a in ancestors)
                {
                    var w = Words(a);
                    foreach (var x in w)
                    {
                        if (x == "urp" || x == "universal") urp = true;
                        foreach (var o in OtherPipelineWords) if (x == o) return 0;
                    }
                }
            return urp ? 2 : 1;
        }

        /// <summary>A name's letters only, lower case ("Caterpillar 1" and "caterpillar" are the same stem).</summary>
        internal static string Letters(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in name ?? "") if (char.IsLetter(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        /// <summary>
        /// 1.11.2: whether a candidate is only another copy of a model the same pack already offers, so it must not be a "variant": a raw mesh (not a prefab) whose
        /// stem is inside a prefab's stem in the same pack folder ("Meshes/Bee.fbx" beside "Prefabs/URP/Bee.prefab", "Meshes/Ladybug.fbx" beside "Ladybug Red.prefab"), or a
        /// prefab of the same name under a lower-ranked pipeline folder (HDRP beside URP). Two prefabs of different names ("Caterpillar 1", "Ladybug Pink") are real variants.
        /// </summary>
        internal static bool IsDuplicateCopy(string pack, string stem, bool isPrefab, int pipeline, IList<string> packs, IList<string> stems, IList<bool> prefabs, IList<int> pipelines)
        {
            string l = Letters(stem);
            for (int i = 0; i < stems.Count; i++)
            {
                if (packs[i] != pack) continue;
                string o = Letters(stems[i]);
                if (!isPrefab && prefabs[i] && o.Contains(l)) return true;
                if (isPrefab && prefabs[i] && stems[i].ToLowerInvariant() == stem.ToLowerInvariant() && pipelines[i] > pipeline) return true;
            }
            return false;
        }

        /// <summary>
        /// Words that rule a model out for EVERY subject (a bee hive, a potted daisy, a lamp, a toy, a particle effect, and, since
        /// 1.7.1, the ground, rocks and demo scenes that sit beside a pack's models). Compared with whole words only (and the
        /// plural), so "Spotted_Daisy" is fine and "Flower_Pot" is not. "cluster" is deliberately allowed.
        /// </summary>
        private static readonly string[] NeverSmallLife =
        {
            "hive", "house", "hut", "home", "box", "nest", "lamp", "light", "lantern", "statue", "toy", "pot", "vase", "bouquet",
            "bed", "bush", "net", "fish", "soup", "sign", "icon", "swarm", "particle", "particles", "vfx", "fx", "ui", "sprite",
            "decal", "card", "tile", "pattern", "print", "cloud", "tree", "costume", "hat", "mask",
            "ground", "terrain", "demo", "scene", "plane", "floor", "rock", "stump", "log", "grass", "material",
            // 1.8: primitives, backdrops and bits of plant that sit beside a pack's models.
            "sphere", "cube", "sky", "camera", "water", "background", "leaf", "leaves", "branch", "twig", "pebble", "stone",
        };

        // A mushroom growing on a stump or log ("Mushroom_On_Stump") is still a mushroom: stump and log do not exclude it.
        private static readonly string[] MushroomWords = { "mushroom", "shroom", "fungus", "fungi", "toadstool" };
        private static readonly string[] WoodWords = { "stump", "log" };

        private static bool IsWoodWord(string w)
        {
            foreach (var x in WoodWords) if (w == x || w == x + "s") return true;
            return false;
        }

        private static bool HasMushroomWord(List<string> words)
        {
            foreach (var w in words)
                foreach (var m in MushroomWords)
                    if (w.Contains(m)) return true;
            return false;
        }

        /// <summary>Whole-word match of a name against the shared exclusion list.</summary>
        private static bool IsExcluded(List<string> words)
        {
            bool mushroom = HasMushroomWord(words);
            bool treefrog = words.Contains("treefrog"); // "Tree_Frog" is an animal, not a tree (1.9)
            foreach (var bad in NeverSmallLife)
                foreach (var w in words)
                    if (w == bad || w == bad + "s")
                    {
                        if (mushroom && IsWoodWord(w)) continue;
                        if (treefrog && w == "tree") continue;
                        return true;
                    }
            return false;
        }

        /// <summary>
        /// The folders above an asset, nearest first, below Assets: "Assets/SinuousShrooms/Models/Cap.fbx" → Models, SinuousShrooms.
        /// </summary>
        internal static string[] Ancestors(string assetPath)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(assetPath)) return list.ToArray();
            var parts = assetPath.Replace('\\', '/').Split('/');
            for (int i = parts.Length - 2; i >= 1; i--) if (parts[i].Length > 0) list.Add(parts[i]);
            return list.ToArray();
        }

        /// <summary>
        /// What a model's file name (and, as a last resort, ANY folder above it) says about a subject. A folder can name a stand-in at
        /// most, never the real thing, and ranks below a name-based stand-in. A folder whose own name is an excluded thing
        /// ("Mushroom_Houses") says nothing.
        /// </summary>
        private static Kind MatchName(string stem, string[] ancestors, string subjectId)
        {
            var folderWords = new List<List<string>>();
            if (ancestors != null) foreach (var a in ancestors) folderWords.Add(Words(a));
            return MatchWords(Words(stem), folderWords, subjectId);
        }

        private static Kind MatchWords(List<string> words, List<List<string>> ancestorWords, string subjectId)
        {
            if (!Names.TryGetValue(subjectId, out var n)) return Kind.None;
            if (IsExcluded(words)) return Kind.None;
            if (SubjectNever.TryGetValue(subjectId, out var never) && Has(words, never)) return Kind.None;
            // A tree frog is the gray treefrog's and nobody else's: "Tree_Frog" must not become the leopard or green frog.
            if (subjectId != "gray_treefrog" && IsTreeFrog(words)) return Kind.None;
            if (Has(words, n.exact)) return Kind.Exact;
            if (Has(words, n.standIn)) return Kind.StandIn;
            if (ancestorWords != null)
                foreach (var dirWords in ancestorWords)
                {
                    if (IsExcluded(dirWords)) continue;
                    if (SubjectNever.TryGetValue(subjectId, out var folderNever) && Has(dirWords, folderNever)) continue;
                    if (subjectId != "gray_treefrog" && IsTreeFrog(dirWords)) continue;
                    if (Has(dirWords, n.exact) || Has(dirWords, n.standIn)) return Kind.ByFolder;
                }
            return Kind.None;
        }

        /// <summary>"TreeFrog", "Tree_Frog" and "Treefrog" (the words tree and frog together, or the one word treefrog).</summary>
        private static bool IsTreeFrog(List<string> words)
        {
            if (words.Contains("treefrog") || words.Contains("treefrogs")) return true;
            bool tree = false, frog = false;
            foreach (var w in words) { if (w == "tree" || w == "trees") tree = true; if (w == "frog" || w == "frogs") frog = true; }
            return tree && frog;
        }

        private static readonly string[] TerrainDetailWords = { "terrain", "detail", "details", "texture", "textures", "layer", "layers" };

        /// <summary>
        /// A moss model must be a real 3-D thing: more than 2 cm tall, and not a terrain-detail or texture asset (a pack's "Moss"
        /// plane or paint layer is ground, not a subject). Checked against the file name and every folder above it.
        /// </summary>
        internal static bool MossModelOk(string[] ancestors, string stem, float height)
        {
            if (height <= 0.02f) return false;
            var all = new List<List<string>> { Words(stem) };
            if (ancestors != null) foreach (var a in ancestors) all.Add(Words(a));
            foreach (var ws in all)
                foreach (var w in ws)
                    foreach (var bad in TerrainDetailWords)
                        if (w == bad) return false;
            return true;
        }

        // Words in a name that say "not the ordinary one": a broken, giant or tiny variant is a poorer pick than a plain "Mushroom_03".
        private static readonly string[] OddNameWords =
            { "big", "large", "huge", "giant", "small", "tiny", "mini", "broken", "dead", "damaged", "old", "lod", "collider", "base", "stem" };

        /// <summary>Lower is simpler: the number of words, and a big penalty for each odd word.</summary>
        internal static int NameScore(string stem)
        {
            var words = Words(stem);
            int score = 0;
            foreach (var w in words) { if (w.Length == 0) continue; score++; }
            if (words.Count > 1) score--; // the squashed whole is not a word
            foreach (var w in words)
                foreach (var odd in OddNameWords)
                    if (w == odd || w == odd + "s") score += 10;
            return score;
        }

        /// <summary>
        /// Among models that tie on kind, animation and prefab-ness: the simplest names (see <see cref="NameScore"/>), then the
        /// one in the MIDDLE of their sizes (not the smallest scrap or the biggest), ties by path. Returns an index into the lists.
        /// </summary>
        internal static int PickMid(IList<float> extents, IList<int> scores, IList<string> paths)
        {
            int count = paths.Count;
            if (count == 0) return -1;
            int best = int.MaxValue;
            for (int i = 0; i < count; i++) if (scores[i] < best) best = scores[i];
            var keep = new List<int>();
            for (int i = 0; i < count; i++) if (scores[i] == best) keep.Add(i);
            keep.Sort((a, b) =>
            {
                int c = extents[a].CompareTo(extents[b]);
                return c != 0 ? c : string.CompareOrdinal(paths[a], paths[b]);
            });
            return keep[(keep.Count - 1) / 2];
        }

        // Copied from WildlifePackSetup (that file is not shared on purpose).

        private static List<string> Words(string name)
        {
            var words = new List<string>();
            var cur = new StringBuilder();
            char prev = ' ';
            foreach (char c in name)
            {
                bool letter = char.IsLetter(c);
                bool boundary = !letter || (char.IsUpper(c) && char.IsLower(prev));
                if (boundary && cur.Length > 0) { words.Add(cur.ToString().ToLowerInvariant()); cur.Clear(); }
                if (letter) cur.Append(c);
                prev = c;
            }
            if (cur.Length > 0) words.Add(cur.ToString().ToLowerInvariant());
            string all = string.Concat(words);
            if (words.Count > 1) words.Add(all); // the squashed name, so "Dragon_Fly" also reads as "dragonfly"
            return words;
        }

        private static bool Has(List<string> words, string[] names)
        {
            foreach (var key in names)
            {
                bool whole = key.EndsWith("=");   // 1.11.2: "web=" is always a whole word
                string k = whole ? key.Substring(0, key.Length - 1) : key;
                foreach (var w in words)
                    if (whole || k.Length <= 4 ? (w == k || w == k + "s") : w.Contains(k)) return true;
            }
            return false;
        }
        /// <summary>Whether a folder-matched model may be a variant of the pick: the same rank, and 0.25 to 4 times its extent.</summary>
        internal static bool SimilarFolderVariant(int rank, float extent, int bestRank, float bestExtent)
        {
            if (rank != bestRank) return false;
            if (bestExtent <= 0.0001f) return extent <= 0.0001f;
            float ratio = extent / bestExtent;
            return ratio >= 0.25f && ratio <= 4f;
        }
        // <pure-end>

        private const float MaxExtent = 3f;

        private class Candidate
        {
            public GameObject asset;
            public string path;
            public bool isPrefab, animated;
            public string stem;
            public string[] dirs;
            public float extent, height;
        }

        [MenuItem("WildLens/Macro Subjects From Packs", priority = 13)]
        public static void Menu()
        {
            if (Application.isPlaying) { Debug.Log("[WildLens] Leave Play mode first."); return; }
            int n = Run(true);
            if (n == 0) Debug.Log("[WildLens] Small life: nothing new to set up. Subjects that already have a model are left alone; clear a subject's Prefab to let it pick again.");
            var folder = AssetDatabase.LoadAssetAtPath<Object>(VegetationBuilder.SubjectsFolder);
            if (folder != null) { Selection.activeObject = folder; EditorGUIUtility.PingObject(folder); }
        }

        /// <summary>
        /// The hands-off route, run by every rebuild: each subject without a model gets its best match (never overwriting a
        /// choice already made). Returns how many were set up.
        /// </summary>
        public static int AutoSetUp() => Application.isPlaying ? 0 : Run(false);

        private static int Run(bool menu)
        {
            // The automatic path creates nothing until there is something to assign: with no packs, a project gets exactly
            // the behaviour it had before 1.7 (no Subjects folder from here; the build creates it only if it places plants).
            List<string> paths;
            Dictionary<string, NaturalistSubject> subjects;
            if (!menu && !AssetDatabase.IsValidFolder(VegetationBuilder.SubjectsFolder))
            {
                paths = NamedPaths(new List<string>(Names.Keys));
                if (paths.Count == 0) return 0;
                subjects = VegetationBuilder.EnsureSubjectAssets();
            }
            else
            {
                subjects = VegetationBuilder.EnsureSubjectAssets();
                paths = null;
            }
            var wanted = new List<NaturalistSubject>();
            foreach (var kv in subjects)
                if (kv.Value != null && kv.Value.prefab == null && Names.ContainsKey(kv.Key)) wanted.Add(kv.Value);
            if (wanted.Count == 0) return 0;
            wanted.Sort((a, b) => string.CompareOrdinal(a.subjectId, b.subjectId));

            if (paths == null)
            {
                var ids = new List<string>();
                foreach (var w in wanted) ids.Add(w.subjectId);
                paths = NamedPaths(ids);
            }
            if (paths.Count == 0) return 0;
            var candidates = LoadCandidates(paths);
            if (candidates.Count == 0) return 0;
            var sb = new StringBuilder();
            int done = 0;
            foreach (var subject in wanted)
            {
                // Exact before name stand-in before folder-only; then animated before static; then prefab before raw model.
                // Among the models that tie at the top, the simplest names, then the one of middle size (a pack of eleven
                // different mushrooms gives one that is neither the scrap nor the giant).
                int bestRank = -1;
                var top = new List<Candidate>();
                var kinds = new Dictionary<Candidate, Kind>();
                var ranks = new Dictionary<Candidate, int>();
                foreach (var c in candidates)
                {
                    var kind = MatchName(c.stem, c.dirs, subject.subjectId);
                    if (kind == Kind.None) continue;
                    // 1.11.2: a model matched only by its FOLDER ("BugPack") is nobody's stand-in when its own name is another subject's exact match (BugPack/Ant is the ant, not a lady beetle).
                    if (kind == Kind.ByFolder && ExactForAnotherSubject(c, subject.subjectId)) continue;
                    if (subject.subjectId == "haircap_moss" && !MossModelOk(c.dirs, c.stem, c.height)) continue;
                    // Exact before stand-in before folder-only; animated before static; prefab before raw model; then (1.11.2) a URP folder over another pipeline's.
                    int rank = ((int)kind * 4 + (c.animated ? 2 : 0) + (c.isPrefab ? 1 : 0)) * 3 + PipelineScore(c.dirs);
                    kinds[c] = kind;
                    ranks[c] = rank;
                    if (rank > bestRank) { bestRank = rank; top.Clear(); }
                    if (rank == bestRank) top.Add(c);
                }
                // 1.11.2: a subject's preferred names (the lady beetle: Red, then Pink) decide among equally ranked models before size does.
                if (top.Count > 1)
                {
                    int bestPrefer = int.MaxValue;
                    foreach (var c in top) bestPrefer = Mathf.Min(bestPrefer, PreferScore(subject.subjectId, c.stem));
                    top.RemoveAll(c => PreferScore(subject.subjectId, c.stem) != bestPrefer);
                }
                if (top.Count == 0) { sb.Append("\n  • ").Append(subject.displayName).Append(": no model found: stays out of the reserve"); continue; }
                var extents = new List<float>(); var scores = new List<int>(); var tops = new List<string>();
                foreach (var c in top) { extents.Add(c.extent); scores.Add(NameScore(c.stem)); tops.Add(c.path); }
                var best = top[PickMid(extents, scores, tops)];
                var bestKind = kinds[best];
                subject.prefab = best.asset;
                EditorUtility.SetDirty(subject);
                sb.Append("\n  • ").Append(subject.displayName).Append(": ").Append(best.asset.name)
                  .Append(bestKind == Kind.Exact ? "" : bestKind == Kind.ByFolder ? " (stand-in, from its folder name)" : " (stand-in)").Append("  ").Append(best.path);
                // Variants (never over a user's choice: the prefab was empty, and so must the list be): up to 5 more models of the SAME
                // kind (exact / stand-in / by-folder), the equally good ones first, then the rest of that kind, each in path order.
                // A folder-only match stays inside the chosen model's own pack (its top-level folder under Assets).
                var used = new List<Candidate>();
                if (subject.variants == null || subject.variants.Length == 0)
                {
                    string bestPack = PackFolder(best.path);
                    var pool = new List<Candidate>();
                    foreach (var c in candidates)
                    {
                        if (c == best || !kinds.TryGetValue(c, out var ck) || ck != bestKind) continue;
                        if (bestKind == Kind.ByFolder && PackFolder(c.path) != bestPack) continue;
                        // 1.8: a folder-only match is weak evidence, so a variant must be as good as the pick (same rank) and of
                        // a similar size (a pack's "Models" folder also holds its leaves, stones and scenery).
                        if (bestKind == Kind.ByFolder && !SimilarFolderVariant(ranks[c], c.extent, bestRank, best.extent)) continue;
                        if (c.asset == best.asset) continue;
                        if (IsCopyOfAnother(c, candidates, kinds)) continue; // a raw mesh or an HDRP copy of a model the pack already offers as a prefab
                        pool.Add(c);
                    }
                    pool.Sort((a, b) =>
                    {
                        int ta = ranks[a] == bestRank ? 0 : 1, tb = ranks[b] == bestRank ? 0 : 1;
                        if (ta != tb) return ta.CompareTo(tb);
                        int pa = PreferScore(subject.subjectId, a.stem), pb = PreferScore(subject.subjectId, b.stem);
                        return pa != pb ? pa.CompareTo(pb) : string.CompareOrdinal(a.path, b.path);
                    });
                    for (int k = 0; k < pool.Count && used.Count < 5; k++) used.Add(pool[k]);
                    if (used.Count > 0)
                    {
                        var arr = new GameObject[used.Count];
                        for (int k = 0; k < arr.Length; k++) arr[k] = used[k].asset;
                        subject.variants = arr;
                    }
                }
                if (used.Count > 0) sb.Append(" +").Append(used.Count).Append(used.Count == 1 ? " variant" : " variants");
                if (top.Count > 1)
                {
                    // Models that were as good and are not in use (the subject takes the first few): listed so one can be dragged in by hand.
                    var others = new List<string>();
                    int notUsed = 0;
                    foreach (var c in top)
                    {
                        if (c == best || used.Contains(c)) continue;
                        notUsed++;
                        if (others.Count < 6) others.Add(c.asset.name);
                    }
                    if (notUsed > 0)
                        sb.Append("\n      equally good, not used: ").Append(string.Join(", ", others)).Append(notUsed > others.Count ? ", …" : "");
                }
                done++;
            }
            if (done > 0) AssetDatabase.SaveAssets();
            if (done > 0 || menu)
                Debug.Log($"[WildLens] Small life: {done} field-notebook subjects now use models from your packs." + sb +
                          (done > 0 ? "\nRebuild the slice to place them. Clear a subject's Prefab (Assets/WildLens/Data/Subjects) to take one out." : ""));
            return done;
        }

        /// <summary>Whether the candidate's own file name is an EXACT match for some subject other than <paramref name="subjectId"/>.</summary>
        private static bool ExactForAnotherSubject(Candidate c, string subjectId)
        {
            var words = Words(c.stem);
            foreach (var id in Names.Keys)
                if (id != subjectId && MatchWords(words, null, id) == Kind.Exact) return true;
            return false;
        }

        /// <summary>See <see cref="IsDuplicateCopy"/>: only models that matched the same subject at the same kind are compared.</summary>
        private static bool IsCopyOfAnother(Candidate c, List<Candidate> all, Dictionary<Candidate, Kind> kinds)
        {
            var packs = new List<string>(); var stems = new List<string>(); var prefabs = new List<bool>(); var pipes = new List<int>();
            foreach (var o in all)
            {
                if (o == c || !kinds.ContainsKey(o)) continue;
                packs.Add(PackFolder(o.path)); stems.Add(o.stem); prefabs.Add(o.isPrefab); pipes.Add(PipelineScore(o.dirs));
            }
            return IsDuplicateCopy(PackFolder(c.path), c.stem, c.isPrefab, PipelineScore(c.dirs), packs, stems, prefabs, pipes);
        }

        /// <summary>
        /// Paths (outside WildLens's own folder, in path order) whose file or folder NAME could match one of the given
        /// subjects. Nothing is loaded here: a project with thousands of models costs one listing, not thousands of loads.
        /// </summary>
        private static List<string> NamedPaths(List<string> subjectIds)
        {
            var result = new List<string>();
            if (subjectIds == null || subjectIds.Count == 0) return result;
            var seen = new HashSet<string>();
            var paths = new List<string>();
            var folderWords = new Dictionary<string, List<string>>(); // a folder's words, worked out once however many models sit in it
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { "Assets" }))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(string.CompareOrdinal); // deterministic whatever order the database answers in
            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || path.StartsWith(GeneratedAssets.Root + "/") || path.Contains("/Editor/") || path.Contains("@")) continue;
                if (!seen.Add(path)) continue;
                string stem = System.IO.Path.GetFileNameWithoutExtension(path);
                if (IsLodOrCollider(stem)) continue;
                var words = Words(stem);
                var ancestors = new List<List<string>>();
                foreach (var folder in Ancestors(path))
                {
                    if (!folderWords.TryGetValue(folder, out var fw)) folderWords[folder] = fw = Words(folder);
                    ancestors.Add(fw);
                }
                foreach (var id in subjectIds)
                    if (MatchWords(words, ancestors, id) != Kind.None) { result.Add(path); break; }
            }
            return result;
        }

        /// <summary>The top-level folder under Assets that a path sits in ("Assets/SinuousShrooms/Models/A.fbx" → "SinuousShrooms"); "" for a file directly in Assets.</summary>
        private static string PackFolder(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return "";
            var parts = assetPath.Replace('\\', '/').Split('/');
            return parts.Length > 2 ? parts[1] : "";
        }

        /// <summary>Loads only the name-matched paths and keeps those that are small and really have a mesh.</summary>
        private static List<Candidate> LoadCandidates(List<string> paths)
        {
            var list = new List<Candidate>();
            foreach (string path in paths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                if (!HasMesh(go)) continue; // an empty prefab, a rig with no body: nothing to look at
                float size = Extent(go);
                // A tree, a building: not small life. 1.11.2: a rigged model's renderer bounds can be inflated by its armature's scale (a 1 cm ant authored with a 100x rig), so a
                // model is rejected as too big only when the prefab's OWN scale agrees: its largest mesh, scaled by the transform it sits on, is also over the limit.
                if (size > MaxExtent)
                {
                    float own = OwnScaleExtent(go);
                    if (own < 0f || own > MaxExtent) continue;
                }
                string stem = System.IO.Path.GetFileNameWithoutExtension(path);
                list.Add(new Candidate { asset = go, path = path, isPrefab = path.EndsWith(".prefab"), animated = IsAnimated(go), stem = stem, dirs = Ancestors(path), extent = size, height = Height(go) });
            }
            return list;
        }

        private static bool HasMesh(GameObject go)
        {
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr != null && smr.sharedMesh != null) return true;
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr == null) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) return true;
            }
            return false;
        }

        private static bool IsAnimated(GameObject go)
        {
            if (go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) return true;
            var animator = go.GetComponentInChildren<Animator>(true);
            if (animator != null && animator.runtimeAnimatorController != null && animator.runtimeAnimatorController.animationClips.Length > 0) return true;
            var legacy = go.GetComponentInChildren<Animation>(true);
            return legacy != null && legacy.GetClipCount() > 0;
        }

        private static bool IsLodOrCollider(string stem)
        {
            string s = stem.ToLowerInvariant();
            if (s.Contains("collider") || s.Contains("collision")) return true;
            for (int i = 1; i <= 9; i++) if (s.EndsWith("lod" + i) || s.Contains("lod" + i + "_") || s.Contains("_lod" + i)) return true;
            return false;
        }

        /// <summary>Height (Y size) of the asset's renderers (0 when it has none).</summary>
        private static float Height(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return 0f;
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.size.y;
        }

        /// <summary>The largest mesh dimension of the asset, each mesh's own bounds times its renderer's lossy scale (the prefab's own scale, not the rig's); -1 when no mesh can say.</summary>
        private static float OwnScaleExtent(GameObject go)
        {
            float best = -1f;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (mesh == null) continue;
                Vector3 sz = mesh.bounds.size, sc = r.transform.lossyScale;
                best = Mathf.Max(best, Mathf.Max(Mathf.Abs(sz.x * sc.x), Mathf.Max(Mathf.Abs(sz.y * sc.y), Mathf.Abs(sz.z * sc.z))));
            }
            return best;
        }

        /// <summary>Largest dimension of the asset's renderers (0 when it has none).</summary>
        private static float Extent(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return 0f;
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        }
    }
}
