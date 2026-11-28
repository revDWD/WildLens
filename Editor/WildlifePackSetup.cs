using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using WildLens.Data;

namespace WildLens.EditorTools
{
    /// <summary>
    /// Wildlife Pack Setup (1.6): one window that puts free animal packs to work across the whole reserve. It scans the
    /// project for animated animal models (any pack, any style, several packs at once), matches each to the species it
    /// is (a deer for the deer) or can stand in for (a wolf for the coyote, an eagle for the hawk, one songbird for the
    /// cardinal, the blue jay and the blackbird, tinted to each), and runs <see cref="AnimalPrefabFactory"/> on every
    /// ticked row. Species with no match keep their placeholder bodies. Nothing from a pack is copied into the
    /// package: the prefabs it makes live in the user's own Assets/WildLens/Animals.
    /// </summary>
    public class WildlifePackSetup : EditorWindow
    {
        /// <summary>How a model's name matches a species.</summary>
        public enum MatchKind { None, StandIn, Exact }

        // <pure-begin> (name logic only: no Unity types; the throwaway test extracts everything between these markers)

        /// <summary>
        /// Names that are the species, then names of animals that read like it at photographing distance. Order matters:
        /// among stand-ins, a name earlier in the list ranks higher ("wolf" before "dog" for the coyote, "bluebird" before
        /// "bird" for the blue jay).
        /// </summary>
        public static readonly Dictionary<string, (string[] exact, string[] standIn)> Names = new Dictionary<string, (string[], string[])>
        {
            { "white_tailed_deer", (new[] { "whitetail", "deer", "doe", "stag", "buck", "fawn" }, new[] { "roe", "elk", "reindeer", "caribou", "moose", "antelope", "gazelle", "impala" }) },
            { "red_fox", (new[] { "fox" }, new[] { "shiba", "fennec", "jackal", "dog" }) }, // a dog is the last resort: the coyote takes a wolf first
            { "coyote", (new[] { "coyote" }, new[] { "wolf", "dingo", "dhole", "jackal", "husky", "shepherd", "dog" }) },
            { "eastern_cottontail", (new[] { "cottontail", "rabbit", "bunny", "hare" }, new string[0]) },
            { "eastern_gray_squirrel", (new[] { "squirrel", "squirel" }, new string[0]) }, // 1.14: "chipmunk" moved to the chipmunk (it was this species' only stand-in word)
            { "raccoon", (new[] { "raccoon", "racoon" }, new[] { "badger", "redpanda", "coati" }) },
            { "virginia_opossum", (new[] { "opossum", "possum" }, new[] { "rat", "mouse" }) },
            { "groundhog", (new[] { "groundhog", "woodchuck", "marmot" }, new[] { "beaver", "gopher", "prairiedog", "capybara", "hamster", "guineapig", "muskrat" }) }, // 1.13: the muskrat is the muskrat's own (exact below) and only a last-choice stand-in here
            { "wild_turkey", (new[] { "turkey" }, new[] { "pheasant", "grouse", "partridge", "quail", "guineafowl", "chicken", "rooster", "hen", "peacock" }) },
            { "red_tailed_hawk", (new[] { "hawk", "buteo" }, new[] { "eagle", "falcon", "buzzard", "harrier", "osprey", "kite", "vulture", "raptor" }) },
            { "barred_owl", (new[] { "owl" }, new string[0]) },
            { "great_blue_heron", (new[] { "heron" }, new[] { "egret", "bittern", "ibis", "spoonbill", "pelican", "crane", "stork", "flamingo" }) },
            { "spotted_sandpiper", (new[] { "sandpiper" }, new[] { "killdeer", "plover", "dunlin", "snipe", "shorebird", "wader", "tern", "seagull", "gull" }) },
            { "northern_cardinal", (new[] { "cardinal", "redbird" }, new[] { "songbird", "finch", "sparrow", "robin", "oriole", "canary", "chickadee", "wren", "tit", "thrush", "warbler", "swallow", "bird" }) },
            { "blue_jay", (new[] { "bluejay", "jay" }, new[] { "songbird", "finch", "sparrow", "robin", "chickadee", "tit", "wren", "thrush", "warbler", "swallow", "bird" }) }, // 1.9: "bluebird" moved to the bluebird
            // The crow and the sparrow are species of their own now and both are "owned elsewhere"; a small sparrow tinted black reads as a
            // blackbird better than a crow shrunk to blackbird size, so sparrow ranks ahead of crow here.
            { "red_winged_blackbird", (new[] { "blackbird" }, new[] { "grackle", "starling", "sparrow", "songbird", "crow", "raven", "thrush", "bird" }) },
            { "belted_kingfisher", (new[] { "kingfisher" }, new[] { "songbird", "sparrow", "bird" }) },
            { "eastern_phoebe", (new[] { "phoebe", "flycatcher" }, new[] { "sparrow", "songbird", "finch", "wren", "chickadee", "bird" }) },
            // 1.7.1: species of their own (the bird and bear packs were found in the field audit).
            { "american_crow", (new[] { "crow", "raven" }, new string[0]) },
            { "american_robin", (new[] { "robin" }, new string[0]) },
            { "black_capped_chickadee", (new[] { "chickadee", "tit=" }, new string[0]) },
            { "american_goldfinch", (new[] { "goldfinch", "finch", "canary" }, new string[0]) },
            { "song_sparrow", (new[] { "sparrow" }, new[] { "wren" }) },
            { "american_black_bear", (new[] { "blackbear", "bear" }, new string[0]) }, // "bear" is a whole word: never "beard" or "bearing"
            // 1.9: three more songbirds with no model of their own in the packs seen so far: a tinted Living Birds model stands in
            // (the chickadee for the titmouse, the sparrow for the other two; "bluebird" used to be the blue jay's stand-in word).
            { "eastern_bluebird", (new[] { "bluebird" }, new[] { "sparrow", "finch", "songbird", "bird" }) },
            { "tufted_titmouse", (new[] { "titmouse" }, new[] { "chickadee", "tit=", "sparrow", "songbird", "bird" }) },
            { "louisiana_waterthrush", (new[] { "waterthrush", "thrush" }, new[] { "sparrow", "wren", "songbird", "bird" }) },
            // 1.10: four species with models of their own (Art~/Animals: Duck, Turtle, Skunk, Snake are exact matches and keep their own colours).
            // The longer words that could sit inside another ("snake" in "snakeplant", "skunk" in "skunkcabbage", "turtle" in "turtleneck") are whole-word keys.
            { "mallard", (new[] { "mallard", "duck" }, new string[0]) }, // "duck" is a short key: whole word only ("duckling", "ducky" are not it)
            { "painted_turtle", (new[] { "turtle=", "terrapin" }, new[] { "tortoise" }) },
            { "striped_skunk", (new[] { "skunk=" }, new string[0]) },
            { "common_garter_snake", (new[] { "gartersnake", "garter=", "snake=" }, new[] { "serpent", "viper", "taipan" }) }, // 1.13: a taipan is a stand-in at most, and never over the shipped Snake (kind first)
            // 1.13: the boar (feral swine in North America). "hog=" is whole-word, so "Groundhog" and "Hedgehog" are not it; a pig, a warthog or a peccary
            // stands in. "Piggy_Bank", "Guinea_Pig" and the meat words are ruled out in SpeciesNever.
            // 1.13: the muskrat of Cattail Pond. Exact on its own word only; a "Muskrat" model is also a (last, "owned") stand-in for the groundhog.
            { "common_muskrat", (new[] { "muskrat" }, new string[0]) },
            { "wild_boar", (new[] { "wildboar", "boar", "feralhog", "hog=", "razorback" }, new[] { "pig", "swine", "warthog", "peccary", "javelina" }) },
            // 1.14: five telephoto species with no model of their own in the packs seen so far; each takes a tinted stand-in that is another species' model (its
            // own prefab and tint files, so the owner is untouched). The stand-in lists are deliberately short and have no generic "bird": an unowned model
            // ranks ahead of an owned one, so a vague word would let some unrelated model beat the intended stand-in.
            // The chipmunk: the gray squirrel's model, smaller and russet. A "Rat" (unowned) must not beat it, so only squirrel words stand in.
            { "eastern_chipmunk", (new[] { "chipmunk", "tamias" }, new[] { "squirrel", "squirel" }) },
            // The turkey vulture: the hawk's stand-in (the shipped Eagle, which no species owns) before a model that is the hawk's own. "buzzard" is the American
            // word for it, but in a pack it is as likely the Eurasian buzzard (a hawk), so it is the closest stand-in here, never an exact match.
            { "turkey_vulture", (new[] { "turkeyvulture", "vulture", "condor", "cathartes" }, new[] { "buzzard", "eagle", "hawk", "buteo", "kite", "harrier", "raptor" }) },
            // The Baltimore oriole: the Living Birds robin (its dark head and back and orange breast take an orange tint well).
            { "baltimore_oriole", (new[] { "oriole", "icterus" }, new[] { "robin", "thrush" }) },
            // The indigo bunting: the Living Birds sparrow (a brown-grey texture takes a blue tint; the goldfinch's yellow would turn olive under blue).
            { "indigo_bunting", (new[] { "bunting", "passerina" }, new[] { "sparrow", "finch", "goldfinch" }) },
            // The eastern box turtle: the painted turtle's model (the shipped Turtle), tinted brown. "boxturtle" is the squashed "Box_Turtle".
            { "eastern_box_turtle", (new[] { "boxturtle", "terrapene" }, new[] { "turtle=", "tortoise", "terrapin" }) },
        };

        /// <summary>Words that rule a model out for ONE species only ("polar" is not a black bear, "red panda" is still a raccoon stand-in). "=" means whole word.</summary>
        public static readonly Dictionary<string, string[]> SpeciesNever = new Dictionary<string, string[]>
        {
            { "american_black_bear", new[] { "polar=", "panda=", "teddy=", "koala=" } },
            { "painted_turtle", new[] { "sea=", "marine=", "ninja=", "leatherback", "box=" } }, // a sea turtle's flippers are not a pond turtle's legs; 1.14: a "Box_Turtle" is the box turtle's
            // 1.10: things named after a new species that are not the animal. These were global NeverAnimals words, which would also have ruled out a real
            // "Deer_Skin" or a "Skins" folder of animals in some other pack; here they apply to these four species only. ("toy" is global already.)
            { "mallard", new[] { "rubber=", "plush=" } },                     // "Rubber_Duck", "Plush_Duck"
            { "striped_skunk", new[] { "plush=", "cabbage=" } },              // "Plush_Skunk", "Skunk_Cabbage"
            { "common_garter_snake", new[] { "plush=", "plant=", "skin=" } }, // "Snake_Plant", "Snake_Skin"
            { "common_muskrat", new[] { "plush=", "ball=" } }, // "Plush_Muskrat"
            { "virginia_opossum", new[] { "muskrat" } }, // 1.13: "Musk_Rat" / "MuskRat" must never become the opossum through its "rat" stand-in word (the squashed name has "muskrat")
            { "wild_boar", new[] { "pork=", "bacon=", "ham=", "roast=", "piggybank", "bank=", "guinea=", "plush=", "piggy=" } }, // food, toys and "Guinea_Pig" are not boars
            // 1.14: names that carry another species' word. A "Turkey_Vulture" is not a turkey; a "Box_Turtle" or "Sea_Turtle" is not a box turtle stand-in it should not be.
            { "wild_turkey", new[] { "vulture" } },
            { "eastern_box_turtle", new[] { "sea=", "marine=", "ninja=", "leatherback", "plush=" } },
            { "eastern_chipmunk", new[] { "plush=", "flying=" } }, // "Flying_Squirrel" is not a chipmunk stand-in
            { "indigo_bunting", new[] { "snow=", "plush=" } },     // a "Snow_Bunting" is white and black, not blue
        };

        /// <summary>
        /// Species where, among equally ranked candidates, a model whose name (or folder) has one of these words comes first, in
        /// this order: a pack's "Bear_1..Bear_4" are colour variants, and a black bear should be the black or dark one.
        /// </summary>
        public static readonly Dictionary<string, string[]> Prefer = new Dictionary<string, string[]>
        {
            { "american_black_bear", new[] { "black", "dark" } },
        };

        /// <summary>
        /// Species tinted to their own colours even when the model is the real thing (an Exact match): a pack's bears are usually
        /// brown grizzlies, and the black bear is black.
        /// </summary>
        public static readonly HashSet<string> TintExact = new HashSet<string>
        {
            "american_black_bear",
            // 1.11.1: the shipped CC0 models come through the importer with colours that are wrong in real Unity (screenshots): the cottontail white, the fox fire-engine red,
            // the turtle white, the squirrel a flat pale grey. They take their species colours.
            "red_fox", "eastern_cottontail", "eastern_gray_squirrel", "painted_turtle",
        };

        /// <summary>Whether a match is tinted by default: every stand-in, and the species in <see cref="TintExact"/>.</summary>
        internal static bool TintByDefault(string speciesId, MatchKind kind) =>
            kind == MatchKind.StandIn || (kind == MatchKind.Exact && speciesId != null && TintExact.Contains(speciesId));


        /// <summary>Lower is preferred: the index of the first <see cref="Prefer"/> word in the model's name (then, further back, in its folder); a large number when none.</summary>
        internal static int PreferScore(string speciesId, string name, string folder)
        {
            if (speciesId == null || !Prefer.TryGetValue(speciesId, out var words)) return 0;
            for (int i = 0; i < words.Length; i++) if (HasWord(name, words[i])) return i;
            for (int i = 0; i < words.Length; i++) if (HasWord(folder, words[i])) return 100 + i;
            return 1000;
        }

        /// <summary>Words that make a folder or file name look like an animal pack, beyond the species keywords themselves.</summary>
        internal static readonly string[] AnimalContainerWords = { "animal", "animals", "creature", "creatures", "wildlife", "bird", "birds", "fauna" };

        private static List<string> _importKeys;

        /// <summary>
        /// Whether an imported model or prefab could be an animal: its file name or its folder has a species keyword, a reserved
        /// animal word or an animal container word. The import watcher uses this so importing a tree or a rock pack does nothing.
        /// </summary>
        internal static bool LooksLikeAnimalImport(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return false;
            if (_importKeys == null)
            {
                var keys = new List<string>(AnimalContainerWords);
                keys.AddRange(Reserved);
                foreach (var kv in Names) { keys.AddRange(kv.Value.exact); keys.AddRange(kv.Value.standIn); }
                _importKeys = keys;
            }
            string p = assetPath.Replace('\\', '/');
            string stem = System.IO.Path.GetFileNameWithoutExtension(p);
            string folder = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(p) ?? "");
            var keyArray = _importKeys.ToArray();
            return Has(Words(stem), keyArray) || Has(Words(folder), keyArray);
        }

        /// <summary>
        /// Animals that are future species of their own: never used as a stand-in, not even through a generic folder name
        /// ("Birds/Woodpecker" must not become the cardinal).
        /// </summary>
        public static readonly string[] Reserved = { "woodpecker", "hummingbird", "duck", "mallard", "goose", "swan" }; // 1.10: the duck is the mallard's, and only the mallard's (see Match)

        /// <summary>
        /// A model whose own name has one of these words is not an animal here (a beetle is not a stag, a skull is not a deer, a
        /// hat is not a fox). "fly" is deliberately absent ("Eagle_Fly.fbx" is a model with a clip in its name); the insect
        /// compounds are listed whole instead.
        /// </summary>
        public static readonly string[] NeverAnimals =
        {
            "beetle", "moth", "bee", "spider", "bug", "ant", "butterfly", "dragonfly", "damselfly", "firefly", "horsefly", "mantis",
            "snail", "fish", "net", "statue", "toy", "hat", "mask", "costume", "skeleton", "bone", "bones", "skull", "meat", "trophy",
            "rug", "pelt",
            // 1.13: animals that are not Willow Creek's (a "Quirky Series" pack has colobus, gecko, herring, squid and pudu; none is a stand-in for anything here).
            "colobus", "gecko", "herring", "squid", "pudu", "monkey", "lion", "tiger", "elephant", "giraffe", "zebra", "penguin", "octopus", "shark", "whale",
            "dolphin", "kangaroo", "koala", "crocodile", "iguana", "chameleon",
            // Rigs, spawners and demo scenes that sit next to a pack's animals ("_livingBirdsController" is not a bird).
            "controller", "manager", "spawner", "system", "demo",
        };

        /// <summary>Lower-case words of a name: split on non-letters and camel case ("RedFox_Idle01" → red, fox, idle).</summary>
        public static List<string> Words(string name)
        {
            var words = AnimalPrefabFactory.Tokens(name);
            // Also the whole name squashed, so "WhiteTailDeer" and "blue_jay" match "whitetail" and "bluejay".
            if (words.Count > 1) words.Add(string.Concat(words));
            return words;
        }

        /// <summary>
        /// One keyword against one name word. A short key ("fox", "owl", "jay", "cat", "ant") must be a whole word (or its
        /// plural), so "Foxglove", "Bowl", "Cattail" and "Plant" don't count; longer ones may sit inside a word
        /// ("RedSquirrel01"). A key ending in "=" is always whole-word ("aster=" is not "Disaster").
        /// </summary>
        internal static bool KeyHit(string key, string word)
        {
            bool whole = key.EndsWith("=");
            string k = whole ? key.Substring(0, key.Length - 1) : key;
            return whole || k.Length <= 4 ? (word == k || word == k + "s") : word.Contains(k);
        }

        /// <summary>Index in <paramref name="names"/> of the first keyword some word hits, or -1.</summary>
        internal static int HasIndex(List<string> words, string[] names)
        {
            for (int i = 0; i < names.Length; i++)
                foreach (var w in words)
                    if (KeyHit(names[i], w)) return i;
            return -1;
        }

        internal static bool Has(List<string> words, string[] names) => HasIndex(words, names) >= 0;

        /// <summary>
        /// How well a name matches: a short name word ("fox", "owl", "jay") must be a whole word, so "Foxglove" and
        /// "Bowl" don't count; longer ones may sit inside a word ("RedSquirrel01").
        /// </summary>
        public static MatchKind Match(string name, string speciesId) => Match(name, speciesId, out _);

        /// <summary>As above; <paramref name="rank"/> is the position of the keyword hit (lower = closer to the species).</summary>
        internal static MatchKind Match(string name, string speciesId, out int rank)
        {
            rank = int.MaxValue;
            if (!Names.TryGetValue(speciesId, out var n)) return MatchKind.None;
            var words = Words(name);
            // A reserved animal is nobody's stand-in. The one exception is the species that owns the word: "Duck" is reserved, and is the mallard's own exact
            // keyword, so it matches the mallard (and a "Birds/Duck" model can never be a cardinal). Nothing else changes: no other species lists a reserved word.
            if (ReservedHit(words, n.exact)) return MatchKind.None;
            foreach (var w in words)
                foreach (var bad in NeverAnimals)
                    if (w == bad || w == bad + "s") return MatchKind.None;
            if (SpeciesNever.TryGetValue(speciesId, out var never) && Has(words, never)) return MatchKind.None;
            int i = HasIndex(words, n.exact);
            if (i >= 0) { rank = i; return MatchKind.Exact; }
            i = HasIndex(words, n.standIn);
            if (i >= 0) { rank = i; return MatchKind.StandIn; }
            return MatchKind.None;
        }

        /// <summary>Whether a name has a <see cref="Reserved"/> word that is not one of the species' own exact keywords.</summary>
        internal static bool ReservedHit(List<string> words, string[] ownExact)
        {
            foreach (var reserved in Reserved)
            {
                if (System.Array.IndexOf(ownExact, reserved) >= 0) continue;
                foreach (var w in words) if (KeyHit(reserved, w)) return true;
            }
            return false;
        }

        /// <summary>
        /// The model's own name first; only when that says nothing, the folder it sits in ("Deer/Model01"). A folder can name
        /// a stand-in at most, never the real thing, and its rank is pushed behind every name-based stand-in.
        /// </summary>
        internal static MatchKind MatchAsset(string assetName, string folderName, string speciesId, out int rank)
        {
            var kind = Match(assetName, speciesId, out rank);
            // A species' own never-words also count in the folder: a "Bear" in a "PolarBears" folder is no black bear.
            if (kind != MatchKind.None && !string.IsNullOrEmpty(folderName) && SpeciesNever.TryGetValue(speciesId, out var never) && Has(Words(folderName), never))
            { rank = int.MaxValue; return MatchKind.None; }
            if (kind != MatchKind.None || string.IsNullOrEmpty(folderName)) return kind;
            var nameWords = Words(assetName);
            if (Has(nameWords, Reserved)) return MatchKind.None;
            foreach (var w in nameWords)
                foreach (var bad in NeverAnimals)
                    if (w == bad || w == bad + "s") return MatchKind.None;
            var fromFolder = Match(folderName, speciesId, out int folderRank);
            if (fromFolder == MatchKind.None) return MatchKind.None;
            rank = 1000 + folderRank; // after every keyword hit in a model's own name
            return MatchKind.StandIn;
        }

        /// <summary>One model as the ranking sees it (no Unity types, so the ranking can be tested without Unity).</summary>
        internal struct ModelRef { public string path, name, folder; public int clips; public bool prefab; public bool shipped; public int tris; }

        /// <summary>A model that matched a species, in rank order.</summary>
        internal struct Ranked { public int model; public MatchKind kind; public int rank; public bool owned, hq, demoted, pinnedDown, heavy; public int pipeline; }

        /// <summary>Whether a model path is one of WildLens's own shipped stopgap animals (Assets/WildLens/Art/Animals): a pack model of the same kind outranks it (1.13).</summary>
        internal static bool IsShippedArt(string path) =>
            !string.IsNullOrEmpty(path) && path.Replace('\\', '/').Contains("/WildLens/Art/Animals/");

        /// <summary>Models over this many triangles lose to a same-kind model under it (a pack's "HD" fur-shell body is 344,000).</summary>
        internal const int HeavyTriangles = 60000;

        /// <summary>
        /// 0: the path names the ACTIVE pipeline ("URP" folder under URP); 1: no pipeline word at all; 2: it names another one ("Built-in", "BIRP", "HDRP"
        /// under URP). Words: urp / universal; builtin / "built in" / birp; hdrp. <paramref name="pipeline"/> is "URP", "Built-in" or anything else (all 1).
        /// </summary>
        internal static int PipelineTokenRank(string path, string pipeline)
        {
            var t = AnimalPrefabFactory.Tokens(path ?? "");
            bool urp = false, builtin = false, hdrp = false;
            for (int i = 0; i < t.Count; i++)
            {
                if (t[i] == "urp" || t[i] == "universal") urp = true;
                else if (t[i] == "birp" || t[i] == "builtin" || (t[i] == "built" && i + 1 < t.Count && t[i + 1] == "in")) builtin = true;
                else if (t[i] == "hdrp") hdrp = true;
            }
            if (pipeline == "URP") return urp ? 0 : (builtin || hdrp) ? 2 : 1;
            if (pipeline == "Built-in") return builtin ? 0 : (urp || hdrp) ? 2 : 1;
            return 1;
        }

        /// <summary>Songbird species: the proven Living Birds models are pinned for them (see <see cref="IsCartoonPackPath"/>).</summary>
        internal static readonly HashSet<string> SongbirdSpecies = new HashSet<string>
        {
            "northern_cardinal", "blue_jay", "red_winged_blackbird", "belted_kingfisher", "eastern_phoebe", "american_crow", "american_robin",
            "black_capped_chickadee", "american_goldfinch", "song_sparrow", "eastern_bluebird", "tufted_titmouse", "louisiana_waterthrush",
            "baltimore_oriole", "indigo_bunting", // 1.14: so the cartoon Quirky Sparrow never outranks the Living Birds sparrow for the bunting
        };

        /// <summary>A path in a cartoon pack ("Quirky Series Ultimate"): fine for animals nothing else covers, never over the realistic songbirds that are proven.</summary>
        internal static bool IsCartoonPackPath(string path)
        {
            foreach (var t in AnimalPrefabFactory.Tokens(path ?? "")) if (t == "quirky") return true;
            return false;
        }

        /// <summary>A clip source ("Animations/Sparrow_Animations.fbx"): its file name has "animations" and a folder of the path is named so. Never a model.</summary>
        internal static bool IsClipSourcePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string p = path.Replace('\\', '/');
            int slash = p.LastIndexOf('/');
            string file = slash >= 0 ? p.Substring(slash + 1) : p;
            string dir = slash >= 0 ? p.Substring(0, slash) : "";
            return AnimalPrefabFactory.Tokens(file).Contains("animations") && AnimalPrefabFactory.Tokens(dir).Contains("animations");
        }

        /// <summary>The lower levels of detail of a pack's model ("Owl_LOD1", "Owl_lod2"): only the LOD0 or unmarked one is the animal.</summary>
        internal static bool IsLowLod(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            for (int d = 1; d <= 9; d++) if (n.Contains("lod" + d) || n.Contains("lod_" + d)) return true;
            return false;
        }

        internal static bool HasWord(string name, string word)
        {
            foreach (var t in AnimalPrefabFactory.Tokens(name)) if (t == word) return true;
            return false;
        }

        /// <summary>For each model path, the species it is the real thing for (so it is not also the first choice as someone's stand-in).</summary>
        internal static Dictionary<string, List<string>> ExactOwners(IList<ModelRef> models, IList<string> speciesIds)
        {
            var owners = new Dictionary<string, List<string>>();
            foreach (var m in models)
                foreach (var id in speciesIds)
                    if (MatchAsset(m.name, m.folder, id, out _) == MatchKind.Exact)
                    {
                        if (!owners.TryGetValue(m.path, out var list)) owners[m.path] = list = new List<string>();
                        list.Add(id);
                    }
            return owners;
        }

        /// <summary>
        /// The models that match a species, best first: the species itself over a stand-in; a model that is not another species'
        /// own over one that is; the keyword closest to the species ("wolf" before "dog"); the most recognised clip roles; the
        /// preferred name for the species (<see cref="Prefer"/>: the black bear over the brown ones); the
        /// high-quality variant ("lb_crowHQ" over "lb_crow"); a prefab over a raw model; then by path, so the pick is the same
        /// on every machine.
        /// </summary>
        internal static List<Ranked> RankFor(string speciesId, IList<ModelRef> models, Dictionary<string, List<string>> owners, string pipeline = "URP")
        {
            bool songbird = SongbirdSpecies.Contains(speciesId);
            var list = new List<Ranked>();
            for (int i = 0; i < models.Count; i++)
            {
                var m = models[i];
                if (IsClipSourcePath(m.path)) continue;
                var kind = MatchAsset(m.name, m.folder, speciesId, out int rank);
                if (kind == MatchKind.None) continue;
                bool owned = kind == MatchKind.StandIn && owners != null && owners.TryGetValue(m.path, out var o) && o.Count > 0;
                list.Add(new Ranked { model = i, kind = kind, rank = rank, owned = owned, hq = HasWord(m.name, "hq"),
                    pinnedDown = songbird && IsCartoonPackPath(m.path), heavy = m.tris > HeavyTriangles, pipeline = PipelineTokenRank(m.path, pipeline) });
            }
            // 1.13: the shipped stopgap animals rank below a pack model of the same kind that is at least as animated. Worked out once per
            // candidate (so the sort stays a plain lexicographic order): a shipped Exact is demoted when ANY pack Exact has as many clip roles; a
            // shipped stand-in when a pack stand-in of the same ownership and an equal or closer keyword has as many.
            for (int x = 0; x < list.Count; x++)
            {
                var sx = list[x]; var mx = models[sx.model];
                if (!mx.shipped) continue;
                for (int y = 0; y < list.Count; y++)
                {
                    var sy = list[y]; var my = models[sy.model];
                    if (my.shipped || sy.kind != sx.kind || my.clips < mx.clips || IsLowLod(my.name)) continue;
                    if (sx.kind == MatchKind.StandIn && (sy.owned != sx.owned || sy.rank > sx.rank)) continue;
                    sx.demoted = true; break;
                }
                list[x] = sx;
            }
            list.Sort((a, b) =>
            {
                if (a.pinnedDown != b.pinnedDown) return a.pinnedDown ? 1 : -1; // 1.13: a cartoon pack never outranks a realistic model for a songbird
                if (a.kind != b.kind) return b.kind.CompareTo(a.kind);
                if (a.owned != b.owned) return a.owned ? 1 : -1;
                if (a.kind == MatchKind.Exact && a.demoted != b.demoted) return a.demoted ? 1 : -1;
                if (a.rank != b.rank) return a.rank.CompareTo(b.rank);
                if (a.demoted != b.demoted) return a.demoted ? 1 : -1;
                var ma = models[a.model]; var mb = models[b.model];
                bool la = IsLowLod(ma.name), lb = IsLowLod(mb.name);
                if (la != lb) return la ? 1 : -1;
                if (a.heavy != b.heavy) return a.heavy ? 1 : -1;            // 1.13: over 60,000 triangles loses to a lighter model of the same kind
                if (a.pipeline != b.pipeline) return a.pipeline.CompareTo(b.pipeline); // the active pipeline's folder, then no pipeline word, then another pipeline's
                if (ma.clips != mb.clips) return mb.clips.CompareTo(ma.clips);
                int pa = PreferScore(speciesId, ma.name, ma.folder), pb = PreferScore(speciesId, mb.name, mb.folder);
                if (pa != pb) return pa.CompareTo(pb);
                if (a.hq != b.hq) return a.hq ? -1 : 1;
                if (ma.prefab != mb.prefab) return ma.prefab ? -1 : 1;
                return string.CompareOrdinal(ma.path, mb.path);
            });
            return list;
        }

        /// <summary>
        /// 1.9, the upgrade rule: is a candidate strictly better than the model a species was automatically built from? Compared on
        /// (kind, not "owned" by another species, keyword rank) and nothing finer, so equal candidates never swap and a species only ever moves
        /// up: the real animal over any stand-in; among stand-ins one that is nobody else's real animal over one that is; then the
        /// closer keyword ("shiba" before "dog"). A current model that no longer matches by name is left alone (it cannot be judged).
        /// </summary>
        internal static bool IsStrictUpgrade(MatchKind curKind, bool curOwned, int curRank, MatchKind newKind, bool newOwned, int newRank,
            bool curShipped = false, bool newShipped = false, int curClips = 0, int newClips = 0)
        {
            if (curKind == MatchKind.None || newKind == MatchKind.None) return false;
            if (newKind != curKind) return newKind > curKind;
            // 1.13: the one exception to "equal never swaps": WildLens's own shipped stopgap model gives way to a pack model of the same kind that has at
            // least as many clip roles. The pack model is not shipped, so the next run finds nothing better: no flip-flop.
            bool packOverShipped = curShipped && !newShipped && newClips >= curClips;
            if (newKind == MatchKind.Exact) return packOverShipped; // two models that are both the animal itself: keep what is there (unless the old one is shipped)
            if (newOwned != curOwned) return !newOwned;
            if (newRank != curRank) return newRank < curRank;
            return packOverShipped;
        }

        /// <summary>1.13: a model's stem for finding its animation files: the name without a trailing "_LOD0".."_LOD9" ("Muskrat_LOD0" -> "Muskrat").</summary>
        internal static string ClipStem(string modelName)
        {
            if (string.IsNullOrEmpty(modelName)) return "";
            string n = modelName;
            int i = n.LastIndexOf("_LOD", System.StringComparison.OrdinalIgnoreCase);
            if (i > 0 && i + 4 < n.Length)
            {
                bool digits = true;
                for (int k = i + 4; k < n.Length; k++) if (!char.IsDigit(n[k])) { digits = false; break; }
                if (digits) n = n.Substring(0, i);
            }
            return n;
        }

        /// <summary>
        /// 1.13: the folders (exact, never recursive) searched for a model's separate animation files when the model carries no clips of its own: the model's folder, its parent,
        /// and the sibling folders named Animations / Animation / Anims inside the model's folder, its parent and its grandparent. So "FREE/Prefabs/Muskrat.prefab" and
        /// "FREE/Prefabs/Single LODs/Muskrat_LOD0.prefab" both reach "FREE/Animations/Muskrat_Animations.fbx".
        /// </summary>
        internal static List<string> ClipSearchFolders(string modelPath)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(modelPath)) return result;
            string p = modelPath.Replace('\\', '/');
            string dir = p.LastIndexOf('/') >= 0 ? p.Substring(0, p.LastIndexOf('/')) : "";
            if (dir.Length == 0) return result;
            var chain = new List<string> { dir };
            for (int i = 0; i < 2; i++)
            {
                string last = chain[chain.Count - 1];
                int s = last.LastIndexOf('/');
                if (s <= 0) break;
                chain.Add(last.Substring(0, s));
            }
            // The model's folder and its parent themselves.
            for (int i = 0; i < chain.Count && i < 2; i++) if (!result.Contains(chain[i])) result.Add(chain[i]);
            foreach (var f in chain)
                foreach (var name in new[] { "Animations", "Animation", "Anims" })
                {
                    string c = f + "/" + name;
                    if (!result.Contains(c)) result.Add(c);
                }
            return result;
        }

        /// <summary>1.13: whether a file name (no extension) is an animation file for a model stem: "Muskrat_Animations", "Muskrat@Walk", "Muskrat_Anim01". Case does not matter.</summary>
        internal static bool IsAnimationFileFor(string stem, string fileName)
        {
            if (string.IsNullOrEmpty(stem) || string.IsNullOrEmpty(fileName)) return false;
            return fileName.StartsWith(stem + "@", System.StringComparison.OrdinalIgnoreCase)
                || fileName.StartsWith(stem + "_Anim", System.StringComparison.OrdinalIgnoreCase);
        }

        // <pure-end>

        /// <summary>
        /// As above, plus (1.11.1) the general rule: an exact-match model that carries no colour information (every material has no texture and a near-white or
        /// neutral grey colour: the cottontail, turtle, snake, squirrel) is tinted by default, because the model alone would show a white animal.
        /// </summary>
        internal static bool TintByDefault(string speciesId, MatchKind kind, GameObject model) =>
            TintByDefault(speciesId, kind) || (kind == MatchKind.Exact && model != null && AnimalPrefabFactory.IsColourlessModel(model));

        private class Candidate
        {
            public GameObject asset;
            public string path;
            public MatchKind kind;
            public int clipCount, rank;
            public bool shipped; // one of WildLens's own stopgap animals (Art/Animals): a pack model of the same kind outranks it
            public bool ownedElsewhere; // exact match for another species: a poorer stand-in here
            public List<AnimationClip> clips;
            public string Label => $"{(kind == MatchKind.Exact ? "" : "stand-in: ")}{asset.name}  ({clipCount} clips)  {System.IO.Path.GetDirectoryName(path)}";
        }

        private class Row
        {
            public SpeciesDefinition species;
            public List<Candidate> candidates = new List<Candidate>();
            public int pick;
            public bool on, tint, kept;
            public float size, yaw;
            public Candidate Picked => pick >= 0 && pick < candidates.Count ? candidates[pick] : null;
        }

        private readonly List<Row> _rows = new List<Row>();
        private Vector2 _scroll;
        private string _log = "";
        private bool _scanned;

        [MenuItem("WildLens/Wildlife Pack Setup", priority = 11)]
        public static void Open() => GetWindow<WildlifePackSetup>("Wildlife Pack Setup");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Import any free animal packs into this project first (several are fine: styles may mix). Scan finds animated " +
                "models and matches them to the reserve's species, or to a stand-in (a wolf as the coyote, an eagle as the " +
                "hawk, one songbird for several birds, tinted to each). Check sizes, then Set Up. Species left unticked keep " +
                "their placeholder bodies. Animals spawn on Play: no rebuild needed.", MessageType.Info);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Scan project", GUILayout.Height(26))) Scan();
                using (new EditorGUI.DisabledScope(!_scanned))
                    if (GUILayout.Button("Set up ticked species", GUILayout.Height(26))) SetUpTicked();
                EditorGUILayout.EndHorizontal();
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var row in _rows)
            {
                EditorGUILayout.BeginHorizontal();
                using (new EditorGUI.DisabledScope(row.candidates.Count == 0))
                    row.on = EditorGUILayout.ToggleLeft(row.species.displayName + (row.species.prefab != null ? " ✓" : row.kept ? " (kept)" : ""), row.on, GUILayout.Width(190));
                if (row.candidates.Count == 0)
                    EditorGUILayout.LabelField(row.species.prefab != null ? "model assigned (no new match)" : "no match: placeholder body", EditorStyles.miniLabel);
                else
                {
                    var labels = new string[row.candidates.Count];
                    for (int i = 0; i < labels.Length; i++) labels[i] = row.candidates[i].Label;
                    int pick = EditorGUILayout.Popup(row.pick, labels);
                    if (pick != row.pick) { row.pick = pick; row.tint = TintByDefault(row.species.speciesId, row.Picked.kind, row.Picked.asset); }
                    row.size = EditorGUILayout.FloatField(row.size, GUILayout.Width(46));
                    EditorGUILayout.LabelField("m", GUILayout.Width(14));
                    row.yaw = EditorGUILayout.FloatField(row.yaw, GUILayout.Width(40));
                    EditorGUILayout.LabelField("°", GUILayout.Width(12));
                    row.tint = EditorGUILayout.ToggleLeft("tint", row.tint, GUILayout.Width(44));
                }
                if (row.species.prefab != null && GUILayout.Button("Placeholder", GUILayout.Width(84)))
                {
                    Undo.RecordObject(row.species, "Revert species prefab");
                    row.species.prefab = null;
                    EditorUtility.SetDirty(row.species);
                    SetKeepPlaceholder(row.species.speciesId, true); // sticks: automatic set-up skips it from now on
                    row.kept = true;
                    row.on = false;
                }
                EditorGUILayout.EndHorizontal();
            }
            if (_rows.Count > 0)
                EditorGUILayout.LabelField("Size: mammals nose-to-tail or height, whichever is larger; birds beak to tail. " +
                                           "Yaw: turn a model that doesn't face +Z (often 90, -90 or 180).", EditorStyles.wordWrappedMiniLabel);
            if (!string.IsNullOrEmpty(_log)) EditorGUILayout.HelpBox(_log, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        private void Scan()
        {
            _rows.Clear();
            var db = AssetDatabase.LoadAssetAtPath<SpeciesDatabase>(WildLensSliceBuilder.DatabasePath) ?? WildLensSliceBuilder.EnsureSpeciesAssets();
            var models = FindAnimatedModels();
            _rows.AddRange(BuildRows(db, models, AssetDatabase.LoadAssetAtPath<SliceBuildSettings>(WildLensSliceBuilder.SettingsPath)));
            int matched = 0;
            foreach (var row in _rows) if (row.candidates.Count > 0) matched++;
            _scanned = true;
            _log = $"Found {models.Count} animated models; {matched} of {_rows.Count} species have a match.";
        }

        /// <summary>
        /// 1.6: the hands-off route. Every species without a model gets its best match (the animal itself, else a stand-in,
        /// tinted) at its default size. Run by every rebuild and after animal packs are imported. A species that already has a
        /// model is never replaced by a hand-made choice (see manual builds); since 1.8 a prefab that this automatic route built
        /// with an older factory is rebuilt from the same model (see <see cref="RefreshOldBuilds"/>); since 1.9 a model the automatic
        /// route chose is moved to a strictly better one when it is imported (see <see cref="UpgradeBuilds"/>).
        /// Returns how many were set up, refreshed or upgraded.
        /// </summary>
        public static int AutoSetUp(SpeciesDatabase db)
        {
            if (db == null || Application.isPlaying) return 0;
            int n = 0;
            // 1.11.2, FIRST: a factory-built prefab with a missing or undrawable material is deleted and rebuilt fresh, whatever its record says
            // (manual or not, current version or old, source traceable or not). Nothing below may skip it (see RebuildDamagedModels).
            try { n += RebuildDamagedModels(db); }
            catch (System.Exception e) { Debug.LogWarning("[WildLens] Wildlife models: rebuilding damaged models failed: " + e); }
            n += AutoSetUpModels(db);
            // 1.9.1: whatever built them (this run, an older version, a setup window), species prefabs whose materials URP cannot draw are
            // repaired in place: only the undrawable material slots change, never the model, size, yaw or tint.
            try
            {
                var lines = AnimalPrefabFactory.RepairBuiltPrefabs(db);
                if (lines.Count > 0)
                    Debug.LogWarning("[WildLens] Wildlife models: materials URP could not draw (they would show magenta) were repaired:\n  • " + string.Join("\n  • ", lines));
            }
            catch (System.Exception e) { Debug.LogWarning("[WildLens] Wildlife models: checking wildlife materials failed: " + e); }
            // 1.11.2, LAST: anything still damaged is cleared, so the placeholder body is used (a placeholder is better than a magenta animal).
            try { n += ClearStillDamaged(db); }
            catch (System.Exception e) { Debug.LogWarning("[WildLens] Wildlife models: the final material check failed: " + e); }
            return n;
        }

        /// <summary>
        /// 1.11.2: the one rule that cannot be skipped. For every species whose prefab is one of the factory's own files (under
        /// <see cref="AnimalPrefabFactory.Folder"/>) and has a missing or undrawable material slot, whatever its build record says:
        /// rebuild it FRESH from the best candidate model a new set-up would pick (a manual record keeps its recorded size, yaw, tint and
        /// stays manual, and its recorded model if that still has clips). If the build throws or the result is still damaged, the damaged
        /// prefab is deleted, the species loses its prefab and record, and the normal "species without a prefab" step builds it in the same
        /// run. With no candidate at all nothing is touched here: RepairBuiltPrefabs fills the slots in place and <see cref="ClearStillDamaged"/>
        /// falls back to the placeholder body. Every step is logged with the species, what was wrong and what was done.
        /// </summary>
        private static int RebuildDamagedModels(SpeciesDatabase db)
        {
            if (db == null || db.species == null) return 0;
            var settings = AssetDatabase.LoadAssetAtPath<SliceBuildSettings>(WildLensSliceBuilder.SettingsPath);
            List<Row> rows = null;
            int count = 0;
            var lines = new List<string>();
            foreach (var sp in db.species)
            {
                if (sp == null || sp.prefab == null || string.IsNullOrEmpty(sp.speciesId)) continue;
                string path = AssetDatabase.GetAssetPath(sp.prefab);
                if (string.IsNullOrEmpty(path) || !path.StartsWith(AnimalPrefabFactory.Folder + "/", System.StringComparison.Ordinal)) continue; // not the factory's file: never touched
                var reasons = DamageReasons(sp.prefab, true);
                if (reasons.Count == 0) continue;
                string id = sp.speciesId;
                string why = string.Join("; ", reasons);
                var rec = AnimalPrefabFactory.FindRecord(settings, id);
                bool manual = rec != null && rec.manual;
                string recordText = rec == null ? "no record" : $"record: factory v{rec.factoryVersion}, {(manual ? "manual" : "automatic")}, source {(string.IsNullOrEmpty(rec.sourceGuid) ? "none" : AssetDatabase.GUIDToAssetPath(rec.sourceGuid))}";
                if (rows == null) { var models = FindAnimatedModels(); rows = models.Count == 0 ? new List<Row>() : BuildRows(db, models, settings); }
                Row row = null;
                foreach (var rr in rows) if (rr.species == sp) { row = rr; break; }

                // The model to build from: a manual record's own model when it still has clips, else the best match a fresh set-up would pick.
                GameObject src = null; List<AnimationClip> clips = null; string srcName = null; MatchKind kind = MatchKind.None;
                if (manual && rec != null && !string.IsNullOrEmpty(rec.sourceGuid))
                {
                    string rp = AssetDatabase.GUIDToAssetPath(rec.sourceGuid);
                    var recSrc = string.IsNullOrEmpty(rp) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(rp);
                    if (recSrc != null && recSrc.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
                    {
                        var c = CollectClips(rp, recSrc);
                        if (c.Count > 0) { src = recSrc; clips = c; srcName = recSrc.name + " (the recorded model)"; kind = MatchAsset(recSrc.name, System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(rp)), id, out _); }
                    }
                }
                if (src == null)
                {
                    var pick = row != null ? row.Picked : null;
                    if (pick != null) { src = pick.asset; clips = pick.clips; srcName = pick.asset.name + (pick.kind == MatchKind.StandIn ? " (stand-in)" : ""); kind = pick.kind; }
                }
                if (src == null)
                {
                    lines.Add($"{sp.displayName}: {why}. {recordText}. No model candidate was found in the project, so nothing was rebuilt here: the slots are filled in place next, and if that fails the placeholder body is used.");
                    continue;
                }
                float size = manual && rec != null && rec.size > 0f ? rec.size : AnimalPrefabFactory.DefaultSize(sp);
                float yaw = manual && rec != null ? rec.yaw : 0f;
                bool tint = manual && rec != null ? rec.tint : TintByDefault(id, kind, src);
                string result = null;
                try
                {
                    AnimalPrefabFactory.Create(sp, src, AnimalPrefabFactory.Classify(clips), size, yaw, tint, out string message, manual: manual);
                    var after = DamageReasons(sp.prefab, true);
                    if (after.Count == 0) { result = $"REBUILT FRESH from {srcName}: {message}"; count++; }
                    else result = "rebuilt from " + srcName + " but STILL DAMAGED (" + string.Join("; ", after) + ")";
                }
                catch (System.Exception e)
                {
                    result = "rebuilding from " + srcName + " THREW:\n" + e;
                }
                if (result.StartsWith("REBUILT FRESH"))
                {
                    lines.Add($"{sp.displayName}: was damaged ({why}); {recordText}. {result}");
                    continue;
                }
                // Fallback: the damaged prefab goes, the species has no prefab and no record, and the normal step builds it in this same run.
                string fb;
                try
                {
                    string old = AssetDatabase.GetAssetPath(sp.prefab);
                    Undo.RecordObject(sp, "Clear damaged species prefab");
                    sp.prefab = null;
                    EditorUtility.SetDirty(sp);
                    if (!string.IsNullOrEmpty(old) && old.StartsWith(AnimalPrefabFactory.Folder + "/", System.StringComparison.Ordinal))
                        fb = AssetDatabase.DeleteAsset(old) ? $"deleted {old}" : $"could not delete {old}";
                    else fb = "nothing to delete";
                    if (settings != null && settings.animalBuilds != null) { settings.animalBuilds.RemoveAll(x => x != null && x.speciesId == id); EditorUtility.SetDirty(settings); }
                    AssetDatabase.SaveAssets();
                    fb += "; the species has no prefab now and is built again below";
                }
                catch (System.Exception e) { fb = "the fallback itself failed:\n" + e; }
                lines.Add($"{sp.displayName}: was damaged ({why}); {recordText}. {result}. Fallback: {fb}.");
            }
            if (lines.Count > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.LogWarning("[WildLens] Wildlife models: damaged animal models (a missing or undrawable material would show magenta or nothing):\n  • " + string.Join("\n  • ", lines));
            }
            return count;
        }

        /// <summary>
        /// 1.11.2, the last word: a factory-built prefab that is STILL damaged after every step above loses its prefab (and its file and
        /// record), so the species shows its placeholder body. Returns how many were cleared.
        /// </summary>
        private static int ClearStillDamaged(SpeciesDatabase db)
        {
            if (db == null || db.species == null) return 0;
            var settings = AssetDatabase.LoadAssetAtPath<SliceBuildSettings>(WildLensSliceBuilder.SettingsPath);
            var lines = new List<string>();
            foreach (var sp in db.species)
            {
                if (sp == null || sp.prefab == null) continue;
                string path = AssetDatabase.GetAssetPath(sp.prefab);
                if (string.IsNullOrEmpty(path) || !path.StartsWith(AnimalPrefabFactory.Folder + "/", System.StringComparison.Ordinal)) continue;
                var reasons = DamageReasons(sp.prefab, true);
                if (reasons.Count == 0) continue;
                string id = sp.speciesId;
                Undo.RecordObject(sp, "Clear damaged species prefab");
                sp.prefab = null;
                EditorUtility.SetDirty(sp);
                bool deleted = AssetDatabase.DeleteAsset(path);
                if (settings != null && settings.animalBuilds != null) { settings.animalBuilds.RemoveAll(x => x != null && x.speciesId == id); EditorUtility.SetDirty(settings); }
                lines.Add($"{sp.displayName}: {path} was still damaged after every repair ({string.Join("; ", reasons)}); the file was {(deleted ? "deleted" : "NOT deleted")} and the placeholder body is used until a model builds cleanly.");
            }
            if (lines.Count > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.LogWarning("[WildLens] Wildlife models: placeholder bodies instead of damaged models:\n  • " + string.Join("\n  • ", lines));
            }
            return lines.Count;
        }

        private static int AutoSetUpModels(SpeciesDatabase db)
        {
            var settings = AssetDatabase.LoadAssetAtPath<SliceBuildSettings>(WildLensSliceBuilder.SettingsPath);
            int refreshed = 0;
            try { refreshed = RefreshOldBuilds(db, settings); }
            catch (System.Exception e) { Debug.LogWarning("[WildLens] Wildlife models: refreshing older wildlife models failed: " + e); }
            settings = AssetDatabase.LoadAssetAtPath<SliceBuildSettings>(WildLensSliceBuilder.SettingsPath); // a record may just have created it
            bool anyMissing = false, anyUpgradable = false;
            foreach (var sp in db.species)
            {
                if (sp == null || IsKeptPlaceholder(settings, sp.speciesId)) continue;
                if (sp.prefab == null) { anyMissing = true; break; }
                var rec = AnimalPrefabFactory.FindRecord(settings, sp.speciesId);
                if (rec != null && !rec.manual && !string.IsNullOrEmpty(rec.sourceGuid)) anyUpgradable = true;
            }
            if (!anyMissing && !anyUpgradable) return refreshed;
            var models = FindAnimatedModels();
            if (models.Count == 0) return refreshed;
            var rows = BuildRows(db, models, settings);
            int upgraded = 0;
            try { upgraded = UpgradeBuilds(rows, settings); }
            catch (System.Exception e) { Debug.LogWarning("[WildLens] Wildlife models: upgrading wildlife models failed: " + e); }
            refreshed += upgraded;
            if (!anyMissing) return refreshed;
            var sb = new StringBuilder();
            var unmatched = new List<string>();
            int done = 0;
            foreach (var row in rows)
            {
                if (row.species.prefab != null || row.kept) continue; // a model already assigned, or sent back to a placeholder by hand: never touched
                if (row.Picked == null) { unmatched.Add(row.species.displayName); continue; }
                try
                {
                    var c = row.Picked;
                    AnimalPrefabFactory.Create(row.species, c.asset, AnimalPrefabFactory.Classify(c.clips), row.size, row.yaw, row.tint, out string message, manual: false);
                    sb.Append("\n  • ").Append(message).Append(c.kind == MatchKind.StandIn ? $" (stand-in: {c.asset.name})" : "");
                    done++;
                }
                catch (System.Exception e)
                {
                    sb.Append("\n  • ").Append(row.species.displayName).Append(" failed: ").Append(e);
                }
            }
            if (done > 0 || sb.Length > 0 || unmatched.Count > 0)
                Debug.Log($"[WildLens] Wildlife models: {done} species now use animal models from your packs." + sb +
                          (unmatched.Count > 0 ? "\nNo match yet (placeholder bodies): " + string.Join(", ", unmatched) + "." : "") +
                          "\nPress Play to see them. To change one, open WildLens ▸ Wildlife Pack Setup." +
                          "\nRun WildLens ▸ Asset Audit Report for the full list of what was found.");
            return done + refreshed;
        }

        /// <summary>
        /// 1.9: a species whose model the automatic route chose is moved to a strictly better one when it appears (the real animal instead
        /// of a stand-in, or a closer stand-in; see <see cref="IsStrictUpgrade"/>): the fox that was a tinted dog becomes the Fox model once one
        /// is imported. Only when ALL hold: the species has a prefab and is not kept as a placeholder; its build record exists, is not
        /// <c>manual</c> (nothing a person chose in a setup window is ever touched) and names a model that still exists and still matches the
        /// species; and the best candidate beats it. The record then names the new model, so the next run finds nothing better and changes
        /// nothing. Size is the default size, yaw 0, tint as for any new match. Returns how many were rebuilt.
        /// </summary>
        private static int UpgradeBuilds(List<Row> rows, SliceBuildSettings settings)
        {
            int count = 0;
            var lines = new List<string>();
            foreach (var row in rows)
            {
                var sp = row.species;
                if (sp == null || sp.prefab == null || row.kept || row.candidates.Count == 0 || string.IsNullOrEmpty(sp.speciesId)) continue;
                var rec = AnimalPrefabFactory.FindRecord(settings, sp.speciesId);
                if (rec == null || rec.manual || string.IsNullOrEmpty(rec.sourceGuid)) continue;
                string curPath = AssetDatabase.GUIDToAssetPath(rec.sourceGuid);
                if (string.IsNullOrEmpty(curPath)) continue;
                Candidate cur = null;
                foreach (var c in row.candidates) if (c.path == curPath) { cur = c; break; }
                var best = row.candidates[0];
                if (cur == null || best == cur || best.path == curPath) continue;
                if (!IsStrictUpgrade(cur.kind, cur.ownedElsewhere, cur.rank, best.kind, best.ownedElsewhere, best.rank, cur.shipped, best.shipped, cur.clipCount, best.clipCount)) continue;
                try
                {
                    AnimalPrefabFactory.Create(sp, best.asset, AnimalPrefabFactory.Classify(best.clips), AnimalPrefabFactory.DefaultSize(sp), 0f,
                        TintByDefault(sp.speciesId, best.kind, best.asset), out string message, manual: false);
                    lines.Add($"{sp.displayName}: now uses {best.asset.name} (was {cur.asset.name}); {message}");
                    count++;
                }
                catch (System.Exception e)
                {
                    lines.Add($"{sp.displayName}: could not move to {best.asset.name} ({e.Message}); it keeps {cur.asset.name}");
                }
            }
            if (lines.Count > 0)
                Debug.Log("[WildLens] Wildlife models upgraded (a better match was imported):\n  • " + string.Join("\n  • ", lines) +
                          "\nOnly models WildLens chose itself are ever replaced; one you set by hand in a setup window stays.");
            return count;
        }

        /// <summary>
        /// 1.8: species prefabs the factory built before this version (wrong sizes, pack scripts left in, built-in materials, clips that
        /// play once) are rebuilt from the same model with today's defaults. A species is refreshed only when ALL of these hold:
        /// it has a prefab; it is not kept as a placeholder; its build record is missing or older than
        /// <see cref="AnimalPrefabFactory.FactoryVersion"/>; the record (if any) is not <c>manual</c> (set by a person in a setup
        /// window); and the prefab is the factory's own file (Assets/WildLens/Animals/{id}.prefab). The model is the recorded
        /// one, else traced back from the prefab's meshes; a prefab whose model cannot be found is left alone (and recorded as
        /// current, so it is not tried again). Recorded yaw and tint are kept, the size is the current default.
        /// </summary>
        internal static int RefreshOldBuilds(SpeciesDatabase db, SliceBuildSettings settings)
        {
            if (db == null || db.species == null) return 0;
            var refreshedNames = new List<string>();
            var refreshedLines = new List<string>(); // 1.9.1: each species' build message (scale, materials) reaches the Console
            var failed = new List<string>();
            bool touched = false;
            List<Row> rows = null; // the pack scan, made once and only when a damaged prefab needs a new source
            foreach (var sp in db.species)
            {
                if (sp == null || sp.prefab == null || string.IsNullOrEmpty(sp.speciesId) || IsKeptPlaceholder(settings, sp.speciesId)) continue;
                var rec = AnimalPrefabFactory.FindRecord(settings, sp.speciesId);
                if (rec != null && rec.manual) continue; // a manual build's slots are repaired in place by RepairBuiltPrefabs, never rebuilt
                bool ownFile = AssetDatabase.GetAssetPath(sp.prefab) == $"{AnimalPrefabFactory.Folder}/{sp.speciesId}.prefab";
                // 1.11.1: a record at the current version is no reason to skip a prefab with a missing or undrawable material (the old rule stamped such a
                // prefab "current" and never looked again: the magenta cardinal, jay, blackbird, kingfisher and phoebe).
                if (rec != null && rec.factoryVersion >= AnimalPrefabFactory.FactoryVersion && (!ownFile || !HasDamagedMaterials(sp.prefab))) continue;
                string id = sp.speciesId;
                try
                {
                    // A prefab somebody assigned by hand (not the factory's file) is theirs: record it so it is never looked at again.
                    if (AssetDatabase.GetAssetPath(sp.prefab) != $"{AnimalPrefabFactory.Folder}/{id}.prefab")
                    {
                        touched = true; AnimalPrefabFactory.WriteRecord(id, "", AnimalPrefabFactory.DefaultSize(sp), 0f, false, true);
                        continue;
                    }
                    string srcPath = null;
                    if (rec != null && !string.IsNullOrEmpty(rec.sourceGuid)) srcPath = AssetDatabase.GUIDToAssetPath(rec.sourceGuid);
                    if (string.IsNullOrEmpty(srcPath) || AssetDatabase.LoadAssetAtPath<GameObject>(srcPath) == null)
                    {
                        srcPath = null;
                        foreach (var candidate in AnimalPrefabFactory.SourceModelPaths(sp.prefab))
                            if (AssetDatabase.LoadAssetAtPath<GameObject>(candidate) != null) { srcPath = candidate; break; }
                    }
                    var src = string.IsNullOrEmpty(srcPath) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
                    bool damaged = HasDamagedMaterials(sp.prefab);
                    List<AnimationClip> srcClips = null;
                    bool srcUsable = src != null && src.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
                    if (srcUsable) { srcClips = CollectClips(srcPath, src); if (srcClips.Count == 0) srcUsable = false; }
                    if (!srcUsable && damaged)
                    {
                        // 1.11.1: the source is lost, or is a raw model without clips (the five magenta birds traced to Assets/living birds/models/*.FBX), AND a
                        // material is missing or undrawable: rebuild from the best candidate a fresh set-up would pick now (the pack's prefab with its clips).
                        if (rows == null) { var models = FindAnimatedModels(); rows = models.Count == 0 ? new List<Row>() : BuildRows(db, models, settings); }
                        Row row = null;
                        foreach (var rr in rows) if (rr.species == sp) { row = rr; break; }
                        var pick = row != null ? row.Picked : null;
                        if (pick != null)
                        {
                            AnimalPrefabFactory.Create(sp, pick.asset, AnimalPrefabFactory.Classify(pick.clips), AnimalPrefabFactory.DefaultSize(sp), 0f,
                                TintByDefault(id, pick.kind, pick.asset), out string rebuilt, manual: false);
                            refreshedNames.Add(sp.displayName);
                            refreshedLines.Add($"{rebuilt} (REBUILT: a material was missing or undrawable and the old source '{(string.IsNullOrEmpty(srcPath) ? "none" : srcPath)}' had no usable clips; now from {pick.asset.name})");
                            continue;
                        }
                        failed.Add(sp.displayName + " (a material was missing or undrawable and no model candidate was found: the slots are filled with plain colours instead)");
                        continue; // RepairBuiltPrefabs (next, in AutoSetUp) fills the slots; the record is NOT stamped, so a later import is still noticed
                    }
                    if (!srcUsable)
                    {
                        touched = true; AnimalPrefabFactory.WriteRecord(id, "", rec != null ? rec.size : AnimalPrefabFactory.DefaultSize(sp), rec != null ? rec.yaw : 0f, rec != null && rec.tint, false);
                        continue; // cannot be traced: left alone, not retried
                    }
                    var clips = srcClips;
                    var kind = MatchAsset(src.name, System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(srcPath)), id, out _);
                    bool tint = (rec != null ? rec.tint : kind == MatchKind.StandIn) || TintByDefault(id, kind, src);
                    float yaw = rec != null ? rec.yaw : 0f;
                    AnimalPrefabFactory.Create(sp, src, AnimalPrefabFactory.Classify(clips), AnimalPrefabFactory.DefaultSize(sp), yaw, tint, out string message, manual: false);
                    refreshedNames.Add(sp.displayName);
                    refreshedLines.Add(message + $" (from {src.name})");
                }
                catch (System.Exception e)
                {
                    failed.Add(sp.displayName + " (" + e + ")");
                    try { touched = true; AnimalPrefabFactory.WriteRecord(id, rec != null ? rec.sourceGuid : "", rec != null ? rec.size : AnimalPrefabFactory.DefaultSize(sp), rec != null ? rec.yaw : 0f, rec != null && rec.tint, false); }
                    catch (System.Exception e2) { Debug.LogWarning("[WildLens] Wildlife models: could not record the failed refresh of " + sp.displayName + ": " + e2); }
                }
            }
            if (touched) AssetDatabase.SaveAssets(); // records written without a build (foreign or untraceable prefabs)
            if (refreshedNames.Count > 0)
                Debug.Log($"[WildLens] Wildlife models refreshed for factory version {AnimalPrefabFactory.FactoryVersion} (colours, sizes, clips, materials): " + string.Join(", ", refreshedNames) + "." +
                          "\n  • " + string.Join("\n  • ", refreshedLines) +
                          (failed.Count > 0 ? "\nCould not refresh: " + string.Join("; ", failed) + "." : "") +
                          "\nRebuilt from the same models; a model you set by hand in a setup window is never rebuilt automatically.");
            else if (failed.Count > 0)
                Debug.LogWarning("[WildLens] Could not refresh older wildlife models: " + string.Join("; ", failed) + ".");
            return refreshedNames.Count;
        }

        /// <summary>Whether any material slot of a species prefab is missing (a deleted material) or, under URP, one URP cannot draw.</summary>
        internal static bool HasDamagedMaterials(GameObject prefab) => DamageReasons(prefab).Count > 0;

        /// <summary>
        /// Each damaged material slot of a prefab, as a short sentence: a null slot (a deleted material reads as null here; the null test comes
        /// first) or, under URP, a material URP cannot draw (with the reason). Empty when the prefab is sound or null. <paramref name="hardOnly"/>
        /// leaves out materials whose shader is URP's own (the structural test can doubt those; a rebuild cannot change them): the rule that
        /// deletes and rebuilds, and the last-resort placeholder, use it.
        /// </summary>
        internal static List<string> DamageReasons(GameObject prefab, bool hardOnly = false)
        {
            var list = new List<string>();
            if (prefab == null) return list;
            bool urp = AnimalPrefabFactory.UrpActive();
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) { list.Add($"slot {i} on '{r.name}' is MISSING (a deleted material)"); continue; }
                    if (!urp) continue;
                    string issue = AnimalPrefabFactory.UrpDrawIssue(m);
                    if (issue == null) continue;
                    // "Hard" damage only: a URP shader that the structural test doubts is not worth deleting a model for (rebuilding cannot change it).
                    string shaderName = m.shader != null ? m.shader.name : "";
                    if (hardOnly && shaderName.StartsWith("Universal Render Pipeline/", System.StringComparison.Ordinal)) continue;
                    list.Add($"slot {i} on '{r.name}' ('{m.name}') cannot be drawn by URP ({issue})");
                }
            }
            return list;
        }

        private static List<Row> BuildRows(SpeciesDatabase db, List<Model> models, SliceBuildSettings settings = null)
        {
            var rows = new List<Row>();
            var refs = new List<ModelRef>();
            foreach (var m in models)
                refs.Add(new ModelRef
                {
                    path = m.path, name = m.asset.name, clips = m.clipCount, prefab = m.path.EndsWith(".prefab"), shipped = IsShippedArt(m.path), tris = m.tris,
                    folder = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(m.path)),
                });
            var ids = new List<string>();
            foreach (var species in db.species) if (species != null) ids.Add(species.speciesId);
            var owners = ExactOwners(refs, ids);
            string pipeline = ActivePipelineName();
            foreach (var species in db.species)
            {
                if (species == null) continue;
                var row = new Row { species = species, size = AnimalPrefabFactory.DefaultSize(species) };
                foreach (var r in RankFor(species.speciesId, refs, owners, pipeline))
                {
                    var m = models[r.model];
                    row.candidates.Add(new Candidate { asset = m.asset, path = m.path, kind = r.kind, rank = r.rank, ownedElsewhere = r.owned, clips = m.clips, clipCount = m.clipCount, shipped = refs[r.model].shipped });
                }
                row.kept = IsKeptPlaceholder(settings, species.speciesId);
                row.on = row.candidates.Count > 0 && species.prefab == null && !row.kept;
                row.tint = row.Picked != null && TintByDefault(species.speciesId, row.Picked.kind, row.Picked.asset);
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>Whether the species was sent back to its placeholder body by hand (the Placeholder button); automatic set-up leaves it alone.</summary>
        internal static bool IsKeptPlaceholder(SliceBuildSettings settings, string speciesId) =>
            settings != null && settings.keepPlaceholder != null && !string.IsNullOrEmpty(speciesId) && settings.keepPlaceholder.Contains(speciesId);

        /// <summary>Adds the species to (or removes it from) the settings' keep-as-placeholder list. Null-safe for settings assets from before 1.7.1.</summary>
        internal static void SetKeepPlaceholder(string speciesId, bool keep)
        {
            if (string.IsNullOrEmpty(speciesId)) return;
            var settings = keep ? WildLensSliceBuilder.LoadOrCreateSettings() : AssetDatabase.LoadAssetAtPath<SliceBuildSettings>(WildLensSliceBuilder.SettingsPath);
            if (settings == null) return;
            if (settings.keepPlaceholder == null) settings.keepPlaceholder = new List<string>();
            bool has = settings.keepPlaceholder.Contains(speciesId);
            if (has == keep) return;
            Undo.RecordObject(settings, keep ? "Keep species as placeholder" : "Use a model for species");
            if (keep) settings.keepPlaceholder.Add(speciesId); else settings.keepPlaceholder.RemoveAll(x => x == speciesId);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets(); // SaveAssetIfDirty is not in the 2021.1 reference assemblies the compile check uses
        }

        private struct Model { public GameObject asset; public string path; public List<AnimationClip> clips; public int clipCount; public int tris; }

        /// <summary>"URP", "Built-in" or the pipeline asset's type name (HDRP...): what <see cref="PipelineTokenRank"/> compares a model's folder words with.</summary>
        internal static string ActivePipelineName()
        {
            try
            {
                if (AnimalPrefabFactory.UrpActive()) return "URP";
                return UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null ? "Built-in" : "Other";
            }
            catch (System.Exception) { return "Other"; }
        }

        /// <summary>Triangles of every mesh under a model, from index counts (works without a readable mesh). Never throws; 0 when unknown.</summary>
        internal static int CountTriangles(GameObject go)
        {
            long total = 0;
            try
            {
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) total += TrianglesOf(smr.sharedMesh);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) total += TrianglesOf(mf.sharedMesh);
            }
            catch (System.Exception) { }
            return (int)System.Math.Min(total, int.MaxValue);
        }

        private static long TrianglesOf(Mesh mesh)
        {
            if (mesh == null) return 0;
            long n = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) n += mesh.GetIndexCount(i) / 3;
            return n;
        }

        /// <summary>
        /// Every clip a model can use: its own, and the ones kept beside it ("Deer@Walk.fbx" files and loose clips named
        /// "Deer_..."). Shared with the Asset Audit. <paramref name="dirCache"/> (optional) remembers each folder's clip
        /// files, which makes a scan of thousands of models fast.
        /// </summary>
        internal static List<AnimationClip> CollectClips(string path, GameObject go, Dictionary<string, List<string>> dirCache = null)
        {
            var sources = new List<Object> { go };
            string dir = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string stem = System.IO.Path.GetFileNameWithoutExtension(path);
            List<string> clipFiles = null;
            if (dirCache == null || !dirCache.TryGetValue(dir, out clipFiles))
            {
                clipFiles = new List<string>();
                foreach (string cg in AssetDatabase.FindAssets("t:AnimationClip", new[] { dir }))
                    clipFiles.Add(AssetDatabase.GUIDToAssetPath(cg));
                if (dirCache != null) dirCache[dir] = clipFiles;
            }
            foreach (string cp in clipFiles)
            {
                string file = System.IO.Path.GetFileNameWithoutExtension(cp);
                if (cp != path && (file.StartsWith(stem + "@") || file.StartsWith(stem + "_"))) sources.Add(AssetDatabase.LoadAssetAtPath<Object>(cp));
            }
            var own = AnimalPrefabFactory.ClipsIn(sources);
            if (own.Count > 0) return own;
            // 1.13: a model with no clips of its own (a Quirky prefab whose animations live in "../Animations/Muskrat_Animations.fbx") borrows the clips of its separate animation files.
            // Only models that had none: what existing models get does not change.
            try
            {
                string modelStem = ClipStem(System.IO.Path.GetFileNameWithoutExtension(path));
                var extra = new List<Object>();
                foreach (string folder in ClipSearchFolders(path))
                {
                    if (!AssetDatabase.IsValidFolder(folder)) continue;
                    List<string> files = null;
                    string key = "exact:" + folder;
                    if (dirCache == null || !dirCache.TryGetValue(key, out files))
                    {
                        files = new List<string>();
                        foreach (string cg in AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }))
                        {
                            string cp = AssetDatabase.GUIDToAssetPath(cg);
                            if (System.IO.Path.GetDirectoryName(cp).Replace('\\', '/') == folder) files.Add(cp);
                        }
                        if (dirCache != null) dirCache[key] = files;
                    }
                    foreach (string cp in files)
                        if (cp != path && IsAnimationFileFor(modelStem, System.IO.Path.GetFileNameWithoutExtension(cp)))
                        {
                            var o = AssetDatabase.LoadAssetAtPath<Object>(cp);
                            if (o != null && !extra.Contains(o)) extra.Add(o);
                        }
                }
                if (extra.Count > 0) return AnimalPrefabFactory.ClipsIn(extra);
            }
            catch (System.Exception) { }
            return own;
        }

        /// <summary>Models and prefabs outside WildLens's own folder with a skinned body and at least one clip.</summary>
        private static List<Model> FindAnimatedModels()
        {
            var list = new List<Model>();
            var seen = new HashSet<string>();
            var dirCache = new Dictionary<string, List<string>>();
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if ((path.StartsWith(GeneratedAssets.Root + "/") && !path.StartsWith(ArtLibrary.AnimalsFolder + "/")) || !seen.Add(path)) continue;
                if (path.Contains("@")) continue; // "Deer@Walk.fbx": an animation file, used as a clip source below
                if (IsClipSourcePath(path) || IsLowLod(System.IO.Path.GetFileNameWithoutExtension(path))) continue; // 1.13: "Animations/X_Animations.fbx" and "X_LOD1..3" are not the animal
                try
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (go == null || go.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) continue;
                    var clips = CollectClips(path, go, dirCache);
                    if (clips.Count == 0) continue;
                    list.Add(new Model { asset = go, path = path, clips = clips, clipCount = AnimalPrefabFactory.Classify(clips).Count, tris = CountTriangles(go) });
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[WildLens] Skipped {path}: {e.Message}");
                }
            }
            return list;
        }

        private void SetUpTicked()
        {
            var sb = new StringBuilder();
            int done = 0;
            foreach (var row in _rows)
            {
                if (!row.on || row.Picked == null) continue;
                try
                {
                    var c = row.Picked;
                    var clips = AnimalPrefabFactory.Classify(c.clips);
                    AnimalPrefabFactory.Create(row.species, c.asset, clips, row.size, row.yaw, row.tint, out string message);
                    sb.Append("✓ ").Append(message).Append(c.kind == MatchKind.StandIn ? $" — stand-in: {c.asset.name}" : "").Append('\n');
                    row.on = false;
                    done++;
                }
                catch (System.Exception e)
                {
                    sb.Append("✗ ").Append(row.species.displayName).Append(": ").Append(e.Message).Append('\n');
                    Debug.LogException(e);
                }
            }
            AssetDatabase.SaveAssets();
            _log = $"Set up {done} species. Press Play and photograph them; adjust a size or yaw and set up again if one looks wrong.\n" + sb;
            Debug.Log("[WildLens] Wildlife Pack Setup: " + _log);
        }
    }

    /// <summary>
    /// 1.6: importing an animal pack is enough. When models or prefabs arrive outside Assets/WildLens, WildLens waits for
    /// the import to finish and runs <see cref="WildlifePackSetup.AutoSetUp"/> (if the builder setting is on).
    /// </summary>
    public class WildlifePackImportWatcher : AssetPostprocessor
    {
        // A pack that carries scripts triggers a domain reload right after it imports, which throws away a queued delayCall and
        // every static field. "An import is pending" therefore lives in SessionState (it survives the reload) and is picked up
        // again by an [InitializeOnLoadMethod] once the scripts have recompiled (1.7.1).
        private const string PendingKey = "WildLens.WildlifeImportPending";
        private static bool _queued;

        private static bool Pending
        {
            get { try { return SessionState.GetBool(PendingKey, false); } catch (System.Exception) { return false; } }
            set { try { SessionState.SetBool(PendingKey, value); } catch (System.Exception) { } }
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (Application.isPlaying || Application.isBatchMode) return;
            foreach (var path in imported)
            {
                if (path.StartsWith(GeneratedAssets.Root + "/")) continue;
                string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".fbx" && ext != ".prefab" && ext != ".blend" && ext != ".gltf" && ext != ".glb") continue;
                if (!WildlifePackSetup.LooksLikeAnimalImport(path)) continue; // a tree or rock pack is not an animal pack
                Pending = true;
                Queue();
                return;
            }
        }

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.EnteredEditMode && Pending) Queue(); };
            if (Pending && !EditorApplication.isPlayingOrWillChangePlaymode) Queue();
        }

        private static void Queue()
        {
            if (_queued) return;
            _queued = true;
            EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            _queued = false;
            if (!Pending) return;
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return; // picked up again on EnteredEditMode
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Queue(); return; } // a reload may still come: Pending survives it
            Pending = false; // before the work, so a failure cannot loop
            var settings = AssetDatabase.LoadAssetAtPath<SliceBuildSettings>(WildLensSliceBuilder.SettingsPath);
            if (settings != null && !settings.autoWildlifeFromPacks) return;
            var db = AssetDatabase.LoadAssetAtPath<SpeciesDatabase>(WildLensSliceBuilder.DatabasePath);
            if (db == null) return; // no database yet: the first build will do it
            try { WildlifePackSetup.AutoSetUp(db); }
            catch (System.Exception e) { Debug.LogWarning("[WildLens] Wildlife models: set-up after import failed: " + e); }
        }
    }
}
