using UnityEngine;
using WildLens.Data;
using WildLens.Environment;

namespace WildLens.Photography
{
    /// <summary>
    /// The weather and hour rules behind small life's natural emergence (1.9), in one place: butterflies in sunshine, a second
    /// wave of them after a shower, dragonflies on warm days, fireflies on fair evenings, frogs after rain, treefrogs on wet nights,
    /// mushrooms the day after rain. Everything is derived from <see cref="DayCycle"/> and <see cref="WeatherCycle"/> only, so it is
    /// the same on every playthrough and follows the four-day forecast (fair, grey morning, afternoon shower, overcast with dusk rain).
    ///
    /// Rain is remembered by <see cref="WeatherCycle"/> alone (one memory for the big animals and for small life): its last-rain time,
    /// seeded at the start of a game from the forecast it owns (the shower on forecast day 3 ends about 16:06; the dusk rain of day 4 runs
    /// on to midnight), so the morning after a shower is damp even if the player was not there to see it fall. This file only reads it.
    /// The two rules keep their own windows on purpose: small life's "sun after rain" is three game hours (<see cref="SmallLifeSunAfterRainHours"/>),
    /// the animals' is two (<see cref="WeatherCycle.AnimalSunAfterRainHours"/>).
    ///
    /// Cached and refreshed at most four times a second; nothing here allocates.
    /// </summary>
    public static class NaturalConditions
    {
        public const float RainThreshold = 0.25f;       // the same rain level the rest of macro mode calls "raining"
        public const float SunnyCover = 0.55f;           // below this the sun is out
        private const float CheckInterval = 0.25f;

        /// <summary>SMALL LIFE's window for the first sun after a shower (the second wave of butterflies): three game hours. The big animals use two (WeatherCycle.AnimalSunAfterRainHours).</summary>
        public const float SmallLifeSunAfterRainHours = 3f;

        private static float _nextCheck = -1f;
        private static float _hour = 12f, _cover = 0.1f, _rain;
        private static int _day;
        private static bool _raining;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _nextCheck = -1f; _hour = 12f; _cover = 0.1f; _rain = 0f; _day = 0; _raining = false;
        }

        /// <summary>Reads the clock and the weather (cached, four times a second).</summary>
        public static void Refresh()
        {
            float t = Time.unscaledTime;
            if (t < _nextCheck) return;
            _nextCheck = t + CheckInterval;
            var clock = DayCycle.Instance;
            var weather = WeatherCycle.Instance;
            _cover = weather != null ? weather.Cover : 0.1f;
            _rain = weather != null ? weather.Rain : 0f;
            _raining = _rain > RainThreshold;
            if (clock == null) { _hour = 12f; _day = 0; return; }
            _hour = clock.Hour;
            _day = clock.Day;
        }

        // ------------------------------------------------------------------ the clock and the weather

        public static float Hour { get { Refresh(); return _hour; } }
        public static bool RainingNow { get { Refresh(); return _raining; } }
        public static float Cover { get { Refresh(); return _cover; } }

        /// <summary>Game hours since it last rained (0 while it rains; a very large number when there is no memory of rain, or no weather or clock).</summary>
        public static float HoursSinceRain
        {
            get
            {
                Refresh();
                var weather = WeatherCycle.Instance;
                return weather != null ? weather.HoursSinceRain : 1e9f;
            }
        }

        /// <summary>True while it rains and for <paramref name="hours"/> game hours after.</summary>
        public static bool RecentlyRained(float hours) => HoursSinceRain <= hours;

        /// <summary>It rained today or yesterday (the rest of that day and the next).</summary>
        public static bool RainedTodayOrYesterday
        {
            get
            {
                Refresh();
                var weather = WeatherCycle.Instance;
                if (weather == null) return false;
                if (weather.IsRaining) return true;
                if (!weather.HasRainMemory) return false;
                return Mathf.FloorToInt(weather.LastRainTime / 24f) >= _day - 1;
            }
        }

        // ------------------------------------------------------------------ the named conditions

        /// <summary>Dry, not overcast, in daylight.</summary>
        public static bool Sunny { get { Refresh(); return !_raining && _cover < SunnyCover && _hour >= 6.5f && _hour < 18.5f; } }

        /// <summary>Sunshine within <see cref="SmallLifeSunAfterRainHours"/> (three game hours) of a shower: butterflies and bees come out in greater numbers.</summary>
        public static bool SunAfterRain => Sunny && HoursSinceRain <= SmallLifeSunAfterRainHours && HoursSinceRain < 1e8f;

        /// <summary>The warm part of a dry day (dragonflies and damselflies).</summary>
        public static bool Warm { get { Refresh(); return !_raining && _cover < 0.8f && _hour >= 9.5f && _hour < 18.5f; } }

        /// <summary>
        /// A dry, clear evening with no rain that afternoon (within eight hours), from 18:45; <paramref name="stagger"/> (0 to 1) makes
        /// each firefly rise a little later, over about 20 game minutes, and go a little later too.
        /// </summary>
        public static bool FairEvening(float stagger)
        {
            Refresh();
            if (_raining || _cover >= 0.5f || HoursSinceRain <= 8f) return false;
            float start = 18.75f + Mathf.Clamp01(stagger) * 0.34f, end = 22f + Mathf.Clamp01(stagger) * 0.6f;
            return _hour >= start && _hour < end;
        }

        /// <summary>Evening, night or dawn within fourteen game hours of rain (gray treefrogs).</summary>
        public static bool WetNight { get { Refresh(); return (_hour >= 18.5f || _hour < 6.5f) && HoursSinceRain <= 14f; } }

        /// <summary>Dusk, night or dawn, or an overcast day (wolf spiders): from 18:30 to 06:30, or whenever the cover is at least the sunny threshold.</summary>
        public static bool GloomOrNight { get { Refresh(); return _hour >= 18.5f || _hour < 6.5f || _cover >= SunnyCover; } }

        public static bool Check(SubjectCondition condition, float stagger)
        {
            switch (condition)
            {
                case SubjectCondition.Sunshine: return Sunny;
                case SubjectCondition.Warm: return Warm;
                case SubjectCondition.FairEvening: return FairEvening(stagger);
                case SubjectCondition.WetNight: return WetNight;
                case SubjectCondition.GloomOrNight: return GloomOrNight;
                case SubjectCondition.RainedLately: return RainedTodayOrYesterday; // 1.14: a fairy ring, all of it, only after rain
                default: return true;
            }
        }

        /// <summary>Whether a second tier of instances is out now.</summary>
        public static bool Tier(SubjectExtra extra)
        {
            switch (extra)
            {
                case SubjectExtra.SunAfterRain: return SunAfterRain;
                case SubjectExtra.AfterRain: return RecentlyRained(6f);
                case SubjectExtra.AfterRainOrDusk: return RecentlyRained(6f) || (Hour >= 18.5f || _hour < 7f);
                case SubjectExtra.RainedLately: return RainedTodayOrYesterday;
                default: return true;
            }
        }
    }
}
