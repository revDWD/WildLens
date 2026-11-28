using System.Collections.Generic;
using UnityEngine;
using WildLens.Core;
using WildLens.Data;
using WildLens.Photography;

namespace WildLens.Wildlife
{
    /// <summary>
    /// Populates the reserve at start: finds habitat-appropriate home ranges near the trail for each species,
    /// spawns groups, and assembles each animal (body, brain, animation, photo target, trigger collider).
    /// </summary>
    public class WildlifeSpawner : MonoBehaviour
    {
        [SerializeField] private SpeciesDatabase database;
        [SerializeField] private WildlifeWorld world;
        [SerializeField] private int seed = 20261125;
        [SerializeField] private bool spawnOnStart = true;
        [SerializeField, Range(0f, 3f)] private float populationMultiplier = 1f;
        [Tooltip("Keep ground animals at least this far from the player's start so they aren't spooked instantly.")]
        [SerializeField] private float playerStartClearance = 25f;

        private readonly List<AnimalAgent> _spawned = new List<AnimalAgent>();
        private Transform _container;
        private int _ownStreamIndex;

        /// <summary>
        /// Species added after 1.7 draw their groups from their own random stream and their own individual seeds, so adding
        /// them to a reserve never moves an animal that was already there (the shared stream below is consumed in species
        /// order, then by residences). Append new ids here when a species is appended to SpeciesDefaults.CreateAll().
        /// </summary>
        private static readonly HashSet<string> OwnStreamSpecies = new HashSet<string>
        {
            "american_crow", "american_robin", "black_capped_chickadee", "american_goldfinch", "song_sparrow", "american_black_bear",
            "eastern_bluebird", "tufted_titmouse", "louisiana_waterthrush", // 1.9
            "mallard", "painted_turtle", "striped_skunk", "common_garter_snake", // 1.10: bank, log, den and rock residents
            "wild_boar", "common_muskrat", // 1.13: the boar sounder in the woods, the muskrats on the pond banks
            "eastern_chipmunk", "turkey_vulture", "baltimore_oriole", "indigo_bunting", "eastern_box_turtle", // 1.14: grove, ridge, pond trees, meadow brush, woodland floor
        };

        /// <summary>
        /// The 1.10 residents. Besides drawing from their own stream they leave every counter the older residents use untouched: a place that
        /// holds only these species does not take a place number, and their individuals have a seed counter of their own, so no animal
        /// that was already there (a crow, a bluebird...) gets a different spot or a different temper because a duck was added.
        /// </summary>
        private static readonly HashSet<string> LateStreamSpecies = new HashSet<string> { "mallard", "painted_turtle", "striped_skunk", "common_garter_snake" };

        /// <summary>
        /// The 1.13 residents (the boar's sounder and the muskrats). Drawn from their own streams like the 1.10 ones, and numbered on the SECOND late set of counters (places,
        /// individuals, schedule salt; the 1.10 set is the first, the 1.14 set the third), so adding them moves neither an older animal nor one of the 1.10 residents, whichever order the builders place them in.
        /// </summary>
        private static readonly HashSet<string> LateStream2Species = new HashSet<string> { "wild_boar", "common_muskrat" };

        /// <summary>
        /// 1.14: the five telephoto species (chipmunk, turkey vulture, oriole, indigo bunting, box turtle). The 1.13 set has shipped, so they are numbered on a
        /// THIRD set of late counters of their own (places, individuals, schedule salt): adding them moves no older animal, no 1.10 and no 1.13 resident.
        /// </summary>
        private static readonly HashSet<string> W14LateStream3Species = new HashSet<string> { "eastern_chipmunk", "turkey_vulture", "baltimore_oriole", "indigo_bunting", "eastern_box_turtle" };

        private int _lateStreamIndex, _lateStream2Index, _w14LateStream3Index;

        /// <summary>Whether a species is one of the late residents (1.10: mallard, painted turtle, striped skunk, garter snake). This is the first late set: the 1.13 boar and muskrat are the second (see <see cref="IsLateStream2"/>) and the 1.14 five the third (see <see cref="IsLateStream3"/>). WildlifeSchedule numbers these apart from every older animal.</summary>
        public static bool IsLateStream(string speciesId) => speciesId != null && LateStreamSpecies.Contains(speciesId);

        /// <summary>Whether a species is one of the 1.13 residents (wild boar, common muskrat). WildlifeSchedule numbers these apart from the 1.10 residents and from every older animal.</summary>
        public static bool IsLateStream2(string speciesId) => speciesId != null && LateStream2Species.Contains(speciesId);

        /// <summary>Whether a species is one of the 1.14 residents (chipmunk, turkey vulture, oriole, indigo bunting, box turtle). WildlifeSchedule numbers these apart from every set before them.</summary>
        public static bool IsLateStream3(string speciesId) => speciesId != null && W14LateStream3Species.Contains(speciesId);

        private static bool HasOwnStream(SpeciesDefinition s) => s != null && OwnStreamSpecies.Contains(s.speciesId);

        private System.Random OwnStream(SpeciesDefinition s, int salt)
        {
            int h = 17;
            foreach (char c in s.speciesId) h = h * 31 + c;
            return new System.Random(unchecked(seed ^ h) + salt * 7919);
        }

        public IReadOnlyList<AnimalAgent> Spawned => _spawned;

        public void Configure(SpeciesDatabase db, WildlifeWorld w)
        {
            database = db;
            world = w;
        }

        private void Start()
        {
            if (spawnOnStart) SpawnAll();
        }

        public void SpawnAll()
        {
            if (world == null) world = WildlifeWorld.Instance;
            var db = database != null ? database : (WildLensGame.Instance != null ? WildLensGame.Instance.Species : null);
            if (db == null)
            {
                Debug.LogWarning("[WildLens] WildlifeSpawner has no species database.");
                return;
            }

            if (_container == null) _container = new GameObject("Wildlife").transform;
            var rng = new System.Random(seed);
            Vector3? avoid = Camera.main != null ? Camera.main.transform.position : (Vector3?)null;

            int index = 0;
            _ownStreamIndex = 0;
            _w14LateStream3Index = 0; // 1.14: reset here (not in SpawnResidents) so a group spawn of a 1.14 species, should an asset ever get one, and its residents never share a seed
            foreach (var species in db.species)
            {
                if (species == null) continue;
                bool own = HasOwnStream(species);
                var srng = own ? OwnStream(species, 0) : rng;
                int groups = Mathf.RoundToInt(species.groupCount * populationMultiplier);
                for (int g = 0; g < groups; g++)
                {
                    Vector3 home = FindHome(species, srng, avoid);
                    int size = srng.Next(species.groupSize.x, species.groupSize.y + 1);
                    for (int i = 0; i < size; i++)
                    {
                        Vector3 pos = home;
                        if (i > 0)
                        {
                            float a = (float)srng.NextDouble() * Mathf.PI * 2f;
                            float r = 1.5f + (float)srng.NextDouble() * 3.5f;
                            pos += new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                        }
                        // 1.14: a 1.14 species (all residents-only by default) never takes an own-stream number here, which would renumber every own-stream resident after it.
                        int groupSeed = IsLateStream3(species.speciesId) ? seed + (400000 + (++_w14LateStream3Index)) * 7919
                                      : own ? seed + (100000 + (++_ownStreamIndex)) * 7919 : seed + (++index) * 7919;
                        Spawn(species, pos, home, groupSeed);
                    }
                }
            }
            index = SpawnResidents(db, rng, avoid, index);
            Debug.Log($"[WildLens] Spawned {_spawned.Count} animals across {db.Count} species.");
        }

        /// <summary>
        /// Reserve destinations name their resident species (deer at the pond, squirrels in the old-growth grove…):
        /// one group of each settles there, so travelling somewhere is rewarded with the wildlife it promises.
        /// </summary>
        private int SpawnResidents(SpeciesDatabase db, System.Random sharedRng, Vector3? avoid, int index)
        {
            var places = new List<(string[] ids, Vector3 centre, float radius, Vector3 water, float waterRadius)>();
            foreach (var dest in WildLens.Environment.ReserveDestination.All)
                if (dest != null && dest.residentSpecies != null)
                    places.Add((dest.residentSpecies, dest.WildlifeCentre, dest.wildlifeRadius, dest.transform.position, dest.waterRadius));
            // 0.8: residences that aren't destinations (deer at the creek, a deer crossing, cottontails on a meadow edge).
            foreach (var res in WildLens.Environment.WildlifeResidence.All)
                if (res != null && res.species != null)
                    places.Add((res.species, res.transform.position, res.radius, Vector3.zero, 0f));

            int placeNumber = 0, latePlaceNumber = 0, late2PlaceNumber = 0, late3PlaceNumber = 0;
            _lateStreamIndex = 0; _lateStream2Index = 0;
            foreach (var place in places)
            {
                bool lateOnly = place.ids.Length > 0;
                foreach (string lateId in place.ids) if (!LateStreamSpecies.Contains(lateId)) { lateOnly = false; break; }
                bool late2Only = place.ids.Length > 0;
                foreach (string lateId in place.ids) if (!LateStream2Species.Contains(lateId)) { late2Only = false; break; }
                // 1.14: a place that names only 1.14 species is numbered on their own count. (A NEW place that mixes a 1.14 species with an older one would take
                // a place number and renumber every mixed place after it: new residences name only 1.14 species.)
                bool late3Only = place.ids.Length > 0;
                foreach (string lateId in place.ids) if (!W14LateStream3Species.Contains(lateId)) { late3Only = false; break; }
                int salt = late3Only ? 29000 + (++late3PlaceNumber) : late2Only ? 19000 + (++late2PlaceNumber) : lateOnly ? 9000 + (++latePlaceNumber) : ++placeNumber;
                foreach (string id in place.ids)
                {
                    var species = db.Get(id);
                    if (species == null) continue;
                    bool own = HasOwnStream(species);
                    var rng = own ? OwnStream(species, salt) : sharedRng;
                    Vector3 centre = place.centre;
                    Vector3 home = TerrainUtil.Ground(centre);
                    if (species.habitat != HabitatPreference.Sky)
                    {
                        for (int attempt = 0; attempt < 25; attempt++)
                        {
                            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                            float r = Mathf.Sqrt((float)rng.NextDouble()) * place.radius;
                            Vector3 c = TerrainUtil.Ground(centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
                            if (TerrainUtil.SlopeDegrees(c) > species.maxSlope * 0.8f) continue;
                            // 1.10: a bank dweller's home is never lower than the residence's own ground less its step-down: the pond's waterline wanders
                            // about a metre from the circle the builder used, and a spot in the water is rejected here (only for species with the limit).
                            if (species.maxStepDown > 0f && c.y < TerrainUtil.SampleHeight(centre) - species.maxStepDown) continue;
                            if (place.waterRadius > 0f && TerrainUtil.FlatDistance(c, place.water) < place.waterRadius + 1.5f) continue;
                            if (avoid.HasValue && TerrainUtil.FlatDistance(c, avoid.Value) < playerStartClearance) continue;
                            home = c;
                            break;
                        }
                    }
                    int size = Mathf.Max(1, rng.Next(species.groupSize.x, species.groupSize.y + 1));
                    for (int i = 0; i < size; i++)
                    {
                        Vector3 pos = home;
                        if (i > 0 && species.habitat != HabitatPreference.Sky)
                        {
                            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                            pos = TerrainUtil.Ground(home + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (1.5f + (float)rng.NextDouble() * 3f));
                            // A bank dweller (duck) never starts in the water: pull the spot back toward home until it is on dry ground,
                            // and keep the members of a group apart (see SettleBankMember).
                            if (species.maxStepDown > 0f) pos = SettleBankMember(pos, home, i, species.maxStepDown);
                        }
                        int individualSeed = W14LateStream3Species.Contains(id) ? seed + (400000 + (++_w14LateStream3Index)) * 7919
                                           : LateStream2Species.Contains(id) ? seed + (300000 + (++_lateStream2Index)) * 7919
                                           : LateStreamSpecies.Contains(id) ? seed + (200000 + (++_lateStreamIndex)) * 7919
                                           : own ? seed + (100000 + (++_ownStreamIndex)) * 7919 : seed + (++index) * 7919;
                        Spawn(species, pos, home, individualSeed);
                    }
                }
            }
            return index;
        }

        /// <summary>
        /// A group member of a bank dweller: its random spot pulled back toward home in steps of 30% (not halved, so it stays as near its own
        /// spot as the water allows) until it is on dry ground, then kept at least 0.5 m x its index from home so three ducks do not stand in one
        /// spot. No random draws; a member that cannot be placed dry stands at home.
        /// </summary>
        private static Vector3 SettleBankMember(Vector3 pos, Vector3 home, int index, float maxStepDown)
        {
            float floor = home.y - maxStepDown;
            Vector3 offset = TerrainUtil.Flat(pos - home);
            for (int k = 0; k < 6 && pos.y < floor; k++)
            {
                offset *= 0.7f;
                pos = TerrainUtil.Ground(home + offset);
            }
            if (pos.y < floor) return home;

            float minOffset = 0.5f * index;
            if (TerrainUtil.FlatDistance(pos, home) >= minOffset) return pos;
            Vector3 dir = TerrainUtil.Flat(pos - home);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
            // Out to the minimum along its own bearing, else swing round it (alternately either way) until a dry spot is found.
            for (int t = 0; t < 7; t++)
            {
                float swing = 50f * ((t + 1) / 2) * (t % 2 == 1 ? -1f : 1f);
                Vector3 c = TerrainUtil.Ground(home + Quaternion.Euler(0f, swing, 0f) * dir * minOffset);
                if (c.y >= floor) return c;
            }
            return pos;
        }

        private Vector3 FindHome(SpeciesDefinition species, System.Random rng, Vector3? avoid)
        {
            var trail = world != null ? world.Trail : null;
            Vector3 candidate = transform.position;

            // Most groups live around a preferred habitat hotspot, so the landscape becomes learnable.
            if (world != null && species.preferredHotspots != HotspotType.None && rng.NextDouble() < species.hotspotAffinity &&
                world.TryPickHotspot(species.preferredHotspots, rng, out var hotspot))
            {
                if (species.habitat == HabitatPreference.Sky) return hotspot.position;
                for (int attempt = 0; attempt < 15; attempt++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float r = hotspot.type == HotspotType.MatureTree
                        ? 1.2f + (float)rng.NextDouble() * 2f
                        : Mathf.Sqrt((float)rng.NextDouble()) * hotspot.radius * 0.7f;
                    Vector3 c = TerrainUtil.Ground(hotspot.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
                    if (TerrainUtil.SlopeDegrees(c) > species.maxSlope * 0.8f) continue;
                    if (trail != null && trail.DistanceToTrail(c) < trail.Width + 1f) continue;
                    if (avoid.HasValue && TerrainUtil.FlatDistance(c, avoid.Value) < playerStartClearance) continue;
                    return c;
                }
            }

            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector3 p, dir;
                if (trail != null && trail.Points.Count > 1)
                {
                    float along = (float)rng.NextDouble() * trail.Length;
                    p = trail.GetPoint(along);
                    dir = trail.GetDirection(along);
                }
                else
                {
                    p = transform.position;
                    float a = (float)rng.NextDouble() * 360f;
                    dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                }

                Vector3 side = Vector3.Cross(Vector3.up, dir) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                float dist = Mathf.Lerp(species.spawnDistanceFromTrail.x, species.spawnDistanceFromTrail.y, (float)rng.NextDouble());
                candidate = TerrainUtil.Ground(p + side * dist);

                if (species.habitat == HabitatPreference.Sky) return p;
                if (avoid.HasValue && TerrainUtil.FlatDistance(candidate, avoid.Value) < playerStartClearance) continue;
                if (TerrainUtil.SlopeDegrees(candidate) > species.maxSlope * 0.8f) continue;
                if (trail != null && trail.DistanceToTrail(candidate) < trail.Width + 1f) continue;
                if (world == null) return candidate;

                switch (species.habitat)
                {
                    case HabitatPreference.OpenMeadow:
                        if (world.DistanceToNearestTree(candidate, 8f) >= 7f) return candidate;
                        break;
                    case HabitatPreference.ForestEdge:
                        float d = world.DistanceToNearestTree(candidate, 16f);
                        if (d >= 3f && d <= 15f) return candidate;
                        break;
                    case HabitatPreference.Trees:
                        if (world.TryGetNearestTree(candidate, 12f, out var tree))
                        {
                            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                            return TerrainUtil.Ground(tree.basePosition + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (tree.radius + 1.2f));
                        }
                        break;
                }
            }
            return candidate; // habitat not found: accept the last candidate rather than skip the species
        }

        private void Spawn(SpeciesDefinition species, Vector3 position, Vector3 home, int individualSeed)
        {
            GameObject go;
            if (species.prefab != null)
            {
                go = Instantiate(species.prefab, position, Quaternion.identity, _container);
            }
            else
            {
                go = new GameObject();
                go.transform.SetParent(_container, false);
                go.transform.position = position;
                PlaceholderAnimalBuilder.Build(species, go.transform);
            }
            go.name = $"{species.displayName} #{_spawned.Count + 1}";
            MaterialGuard.Check(go, species.displayName, species.primaryColor, species.secondaryColor, species.accentColor); // 1.11.1: never magenta in play

            EnsureTriggerCollider(go);
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            // Perception must exist before the brain initialises so the brain can subscribe to it.
            var awareness = go.GetComponent<WildlifeAwareness>();
            if (awareness == null) awareness = go.AddComponent<WildlifeAwareness>();
            var rig = go.GetComponent<AnimalRig>();
            awareness.Initialize(species, rig != null && rig.head != null ? rig.head : null);

            var agent = go.GetComponent<AnimalAgent>();
            if (agent == null)
                agent = species.locomotion == LocomotionType.Flying
                    ? (AnimalAgent)go.AddComponent<FlyingAnimal>()
                    : go.AddComponent<GroundAnimal>();

            if (rig != null && go.GetComponent<ProceduralAnimalAnimator>() == null)
                go.AddComponent<ProceduralAnimalAnimator>();
            if (go.GetComponentInChildren<Animator>() != null && go.GetComponent<AnimalAnimatorBridge>() == null)
                go.AddComponent<AnimalAnimatorBridge>();

            var photo = go.GetComponent<Photographable>();
            if (photo == null) photo = go.AddComponent<Photographable>();
            photo.Initialize(species, agent);

            agent.Initialize(species, species.locomotion == LocomotionType.Flying ? home : position, world, individualSeed);

            // 1.10: a basking species (turtle, garter snake) is out only in basking weather and otherwise simply not there. The component exists only for
            // species with the habit, so no other animal is touched. It starts away; the schedule's first answer brings it out at once if it is fair.
            var habits = species.weatherHabits;
            if (habits != null && habits.enabled && habits.awayUnlessFair)
            {
                var retreat = go.GetComponent<AnimalRetreat>();
                if (retreat == null) retreat = go.AddComponent<AnimalRetreat>();
                retreat.Begin(agent);
            }
            _spawned.Add(agent);
        }

        /// <summary>One trigger box around the visuals: used for photo occlusion tests, never blocks the player.</summary>
        private static void EnsureTriggerCollider(GameObject go)
        {
            var existing = go.GetComponentInChildren<Collider>();
            if (existing != null) return;

            var renderers = go.GetComponentsInChildren<Renderer>();
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            if (renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            // Spawned with identity rotation, so world AABB maps directly into local space.
            box.center = go.transform.InverseTransformPoint(b.center);
            Vector3 s = go.transform.lossyScale;
            box.size = new Vector3(b.size.x / Mathf.Max(0.0001f, s.x), b.size.y / Mathf.Max(0.0001f, s.y), b.size.z / Mathf.Max(0.0001f, s.z));
        }
    }
}
