using System.Collections.Generic;
using UnityEngine;
using WildLens.Core;
using WildLens.Data;
using WildLens.Environment;

namespace WildLens.Wildlife
{
    /// <summary>
    /// Daily rhythms by placement, not by new AI (0.9). When the <see cref="DayCycle"/> period changes, each animal's
    /// home range moves to the kind of place its species uses at that time, chosen near its own territory, and it
    /// walks (or flies) there by itself. Behaviour weights shift too (deer bed down at midday).
    ///
    ///   Deer       dawn & golden hour: meadows · morning: meadows · midday: woodland cover (resting) · dusk: water
    ///   Cottontail dawn & dusk: out on the meadow edge · otherwise: brushy cover (sitting more at midday)
    ///   Fox        dawn & dusk: hunting meadow edges · midday: woodland (resting) · otherwise: home
    ///   Hawk       morning → golden hour: soaring over the ridge, using its perch · dawn & dusk: snags by meadows
    ///   Squirrel   stays in its trees; busiest in the morning and late afternoon, quiet at midday
    ///
    /// 1.9, natural events: the weather moves them too, by data (<see cref="WeatherHabits"/> on each species, decided by
    /// <see cref="WeatherHabitRules"/>): songbirds sit tight in brush while it rains and bathe at the water's edge after it, deer
    /// shelter and then come out to feed in the first sun, the hawk soars only in fair weather, the owl calls it a night in the rain,
    /// crows gather at the trailhead at dusk. Nothing is triggered by the player and nothing is spawned: the same hour and the same
    /// forecast always give the same pattern. Weather-triggered moves are staggered by a stable per-group delay so a flock
    /// does not set off on the same frame; a change of day period still moves everyone at once, as before.
    ///
    /// Players learn these patterns the way naturalists do; the trailhead board and signs hint at them.
    /// </summary>
    public class WildlifeSchedule : MonoBehaviour
    {
        [Tooltip("Animals only move to places within this distance of their own territory.")]
        public float maxShift = 320f;

        [Tooltip("Longest delay (seconds) before a group answers a change of weather; each group and animal has its own stable share of it.")]
        public float weatherStagger = 14f;

        public static WildlifeSchedule Instance { get; private set; }

        private sealed class AnimalState
        {
            public int appliedKey = int.MinValue;
            public int appliedPeriod = -1;
            public int pendingKey = int.MinValue;
            /// <summary>1.10: the "away" the animal was last given (for the basking species; false for everyone else, always).</summary>
            public bool appliedAway;
            public AnimalRetreat retreat;
            public bool retreatLooked;
            /// <summary>Clock-neutral seconds still to wait before a pending weather move applies (counts down faster while the game clock is accelerated).</summary>
            public float remaining;
            public bool hasHome;
            public RhythmPlace homePlace;
            public Vector3 homeTarget;
        }

        private WildlifeSpawner _spawner;
        private readonly Dictionary<AnimalAgent, AnimalState> _states = new Dictionary<AnimalAgent, AnimalState>();
        private float _nextPoll;
        private float _lastPoll = -1f;
        private float _nextClean;

        /// <summary>Raining hard enough to send animals to shelter (1.4).</summary>
        public static bool Raining => WeatherCycle.Instance != null && WeatherCycle.Instance.IsRaining;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Behaviour weighting for a species at a time of day (multiplies the species' own weights). Kept for callers from before 1.9.</summary>
        public static float Bias(string species, DayPeriod p, AnimalActivity a) =>
            WeatherHabitRules.Bias(species, new HabitDecision { period = (int)p }, a);

        private static HabitWeather Snapshot(DayCycle clock)
        {
            var w = new HabitWeather { fair = true, hoursSinceRain = 1e9f, hour = clock.Hour };
            var weather = WeatherCycle.Instance;
            if (weather == null) return w;
            w.raining = weather.IsRaining;
            w.fair = weather.IsFair;
            w.overcast = weather.OvercastSky;
            w.sunAfterRain = weather.SunAfterRain;
            w.hoursSinceRain = weather.HoursSinceRain;
            return w;
        }

        private void Update()
        {
            var clock = DayCycle.Instance;
            if (clock == null) return;
            if (_spawner == null) _spawner = SceneQuery.FindOne<WildlifeSpawner>();
            if (_spawner == null || _spawner.Spawned.Count == 0) return;
            if (Time.time < _nextPoll) return;
            _nextPoll = Time.time + 0.25f;
            // Real seconds since the last poll, scaled by the game clock's speed (DayCycle: waitSpeed while T is held, nightSpeed at night),
            // so a stagger of a few seconds does not outlast the after-rain stages when time runs fast.
            float dt = _lastPoll < 0f ? 0f : Mathf.Min(Time.time - _lastPoll, 2f);
            _lastPoll = Time.time;
            float speed = clock.Period == DayPeriod.Night ? Mathf.Max(1f, clock.nightSpeed) : clock.IsWaiting ? Mathf.Max(1f, clock.waitSpeed) : 1f;
            float elapsed = dt * speed;
            if (Time.time >= _nextClean) { _nextClean = Time.time + 20f; CleanStates(); }

            var weather = Snapshot(clock);
            int period = (int)clock.Period;
            var spawned = _spawner.Spawned;
            // The per-animal salt (home jitter and stagger delay) counts the animals that existed before 1.10 exactly as their index in the list always
            // did (empty slots included), and numbers the 1.10 residents (WildlifeSpawner.IsLateStream) on a separate count, so interleaving a duck or a
            // turtle into the list moves no older animal's jitter or timing.
            int stable = 0, late = 0, late2 = 0; // late2 (1.13): the boar and the muskrat, counted apart from the 1.10 residents too
            int w14Late3 = 0; // 1.14: the chipmunk, vulture, oriole, bunting and box turtle, counted apart from every earlier set
            for (int i = 0; i < spawned.Count; i++)
            {
                var a = spawned[i];
                int salt = a != null && a.Species != null && WildlifeSpawner.IsLateStream3(a.Species.speciesId) ? 300000 + w14Late3++
                         : a != null && a.Species != null && WildlifeSpawner.IsLateStream2(a.Species.speciesId) ? 200000 + late2++
                         : a != null && a.Species != null && WildlifeSpawner.IsLateStream(a.Species.speciesId) ? 100000 + late++ : stable++;
                if (a == null || a.Species == null) continue;
                if (!_states.TryGetValue(a, out var st)) _states[a] = st = new AnimalState();
                var species = a.Species;
                var d = WeatherHabitRules.Decide(species.speciesId, species.rhythm, species.weatherHabits, period, weather);
                int key = d.Key;
                if (key == st.appliedKey) { st.pendingKey = int.MinValue; continue; }

                // The first placement and a change of day period are immediate (as before 1.9). A change of weather alone is
                // answered after a stable delay that differs per group and, a little, per animal.
                // A basking animal that goes away or comes out goes through the stagger even when the period changed with it (three turtles
                // must not all appear in one frame); for every other animal d.away is always false, so nothing changes for them.
                bool immediate = st.appliedKey == int.MinValue || (st.appliedPeriod != period && d.away == st.appliedAway);
                if (!immediate)
                {
                    if (st.pendingKey == int.MinValue) st.remaining = Delay(a, salt);
                    else
                    {
                        st.remaining -= elapsed;
                        // The wanted state changed while a move waits: keep the earlier due time, so a move is applied, never endlessly re-armed.
                        if (st.pendingKey != key) st.remaining = Mathf.Min(st.remaining, Delay(a, salt));
                    }
                    st.pendingKey = key;
                    if (st.remaining > 0f) continue;
                }
                st.appliedKey = key;
                st.appliedPeriod = period;
                st.appliedAway = d.away;
                st.pendingKey = int.MinValue;
                Apply(a, d, st, salt);
            }
        }

        /// <summary>Forgets animals that no longer exist (cheap, every twenty seconds).</summary>
        private void CleanStates()
        {
            List<KeyValuePair<AnimalAgent, AnimalState>> live = null;
            foreach (var kv in _states) if (kv.Key == null) { live = new List<KeyValuePair<AnimalAgent, AnimalState>>(); break; }
            if (live == null) return;
            foreach (var kv in _states) if (kv.Key != null) live.Add(kv);
            _states.Clear();
            foreach (var kv in live) _states[kv.Key] = kv.Value;
        }

        /// <summary>A stable delay in seconds: the group's share (territory and species) plus a little of each animal's own (its salt: see <see cref="Update"/>).</summary>
        private float Delay(AnimalAgent a, int salt)
        {
            Vector3 o = a.OriginHome;
            string id = a.Species.speciesId;
            float group = WeatherHabitRules.Hash01(id, Mathf.FloorToInt(o.x / 12f), Mathf.FloorToInt(o.z / 12f));
            float self = WeatherHabitRules.Hash01(id, Mathf.RoundToInt(o.x * 10f) + salt * 7919, Mathf.RoundToInt(o.z * 10f) + 7);
            return Mathf.Max(0f, weatherStagger) * group + self * 3f;
        }

        private void Apply(AnimalAgent a, HabitDecision d, AnimalState st, int salt)
        {
            // 1.10: out or away, before anything that can return early ("same place, nothing to do" is true for a turtle that simply goes under).
            if (!st.retreatLooked) { st.retreatLooked = true; st.retreat = a.GetComponent<AnimalRetreat>(); }
            if (st.retreat != null) st.retreat.Request(d.away);

            string id = a.Species.speciesId;
            a.ActivityBias = act => WeatherHabitRules.Bias(id, d, act);
            Vector3 origin = a.OriginHome;
            Vector3 target = origin;
            switch (d.place)
            {
                case RhythmPlace.Meadow: target = Nearest(origin, HotspotType.Meadow, null, false) ?? origin; break;
                case RhythmPlace.MeadowEdge: target = Nearest(origin, HotspotType.Meadow, null, true) ?? origin; break;
                case RhythmPlace.Brush: target = Nearest(origin, HotspotType.BrushPile, null, false) ?? origin; break;
                case RhythmPlace.Perch: target = Nearest(origin, HotspotType.Perch, null, false) ?? origin; break;
                case RhythmPlace.Woodland: target = Nearest(origin, HotspotType.None, ScheduleRole.Woodland, false) ?? origin; break;
                case RhythmPlace.Water: target = Nearest(origin, HotspotType.None, ScheduleRole.Water, false) ?? origin; break;
                case RhythmPlace.Ridge: target = Nearest(origin, HotspotType.None, ScheduleRole.Ridge, false, 450f) ?? origin; break;
                case RhythmPlace.Roost: target = Roost(a.Species, origin); break;
            }
            // Residents of a place mostly stay put; others commute. A small stable jitter keeps a group from stacking up.
            // The per-animal salt keeps animals that share a territory (a whole group has one OriginHome) from landing on one point.
            int ox = Mathf.RoundToInt(origin.x * 10f) + salt * 7919, oz = Mathf.RoundToInt(origin.z * 10f);
            // 1.10: the jitter is 3 m for every species that roams 5 m or more (all that existed before), and shrinks for the very small
            // ranges of a turtle or a snake, whose home is a log or a rock, not "somewhere near it".
            float jitter = Mathf.Min(3f, Mathf.Max(0.3f, a.Species.wanderRadius * 0.6f));
            float jx = (WeatherHabitRules.Hash01(id, ox, oz + 1) * 2f - 1f) * jitter;
            float jz = (WeatherHabitRules.Hash01(id, ox, oz + 2) * 2f - 1f) * jitter;
            Vector3 home = TerrainUtil.Ground(target + new Vector3(jx, 0f, jz));
            // A bank dweller is never given a home in the water.
            if (a.Species.maxStepDown > 0f && home.y < target.y - a.Species.maxStepDown) home = TerrainUtil.Ground(target);
            // Same place and same spot as it already has: leave it alone (no yanking circling birds into transit for a no-op).
            if (st.hasHome && st.homePlace == d.place && (st.homeTarget - home).sqrMagnitude < 0.01f) return;
            st.hasHome = true; st.homePlace = d.place; st.homeTarget = home;
            a.SetHome(home);
        }

        /// <summary>The place a species gathers at: one of its own residences (the one labelled in its habits, else the first); its own territory if it has none.</summary>
        private static Vector3 Roost(SpeciesDefinition species, Vector3 fallback)
        {
            // Note: <see cref="maxShift"/> does not apply here. A roost is a named place the species gathers at from anywhere on the reserve.
            string label = species.weatherHabits != null ? species.weatherHabits.roostLabel : "";
            Vector3? first = null;
            foreach (var res in WildlifeResidence.All)
            {
                if (res == null || res.species == null || System.Array.IndexOf(res.species, species.speciesId) < 0) continue;
                if (!first.HasValue) first = res.transform.position;
                if (!string.IsNullOrEmpty(label) && string.Equals(res.label, label, System.StringComparison.OrdinalIgnoreCase)) return res.transform.position;
            }
            return first ?? fallback;
        }

        private Vector3? Nearest(Vector3 origin, HotspotType type, ScheduleRole? role, bool edge, float limit = -1f)
        {
            if (limit < 0f) limit = maxShift;
            Vector3? best = null;
            float bestD = limit;
            if (role.HasValue)
            {
                foreach (var anchor in ScheduleAnchor.All)
                {
                    if (anchor.role != role.Value) continue;
                    float d = TerrainUtil.FlatDistance(origin, anchor.transform.position);
                    if (d < bestD) { bestD = d; best = anchor.transform.position; }
                }
                return best;
            }
            var world = WildlifeWorld.Instance;
            if (world == null) return null;
            foreach (var h in world.Hotspots)
            {
                if (h.type != type) continue;
                float d = TerrainUtil.FlatDistance(origin, h.position);
                if (d >= bestD) continue;
                bestD = d;
                // The edge of a meadow nearest the animal's cover: out in the open, a dash from safety.
                best = edge ? h.position + TerrainUtil.Flat(origin - h.position).normalized * h.radius * 0.8f : h.position;
            }
            return best;
        }
    }
}
