using UnityEngine;
using WildLens.Sound;

namespace WildLens.Core
{
    /// <summary>
    /// The player's options (1.12): master volume, animal voices, mouse sensitivity, invert-Y look, graphics quality and
    /// fullscreen. One small static class owns the defaults, the clamping, the PlayerPrefs keys and where each value is applied,
    /// so the pause card (<see cref="WildLens.UI.PauseMenuView"/>) only calls setters. <see cref="Load"/> and <see cref="Apply"/>
    /// run once at game start (<c>WildLensGame.Awake</c>), so saved settings hold in every session. Every call is null-safe
    /// when a system is absent (no VoiceDirector yet: it reads its own two keys when it wakes up). The time of day's pace is
    /// deliberately not a setting: it is part of the design.
    /// </summary>
    public static class GameSettings
    {
        // PlayerPrefs keys. The two voice keys are the VoiceDirector's own and must stay spelled exactly as it spells them.
        public const string KeyMaster = "WildLens.MasterVolume";        // int percent, 0..100 in steps of 10
        public const string KeyVoices = "WildLens.Voices";              // int 0 / 1 (VoiceDirector)
        public const string KeyVoiceVolume = "WildLens.VoiceVolume";    // float 0..1 (VoiceDirector)
        public const string KeySensitivity = "WildLens.MouseSensitivity"; // int 1..10
        public const string KeyInvertY = "WildLens.InvertY";            // int 0 / 1
        public const string KeyQuality = "WildLens.Quality";            // int index into QualitySettings.names
        public const string KeyFullscreen = "WildLens.Fullscreen";      // int 0 / 1

        public const int MasterDefault = 100;
        /// <summary>0 = off, 1..5 = 20 .. 100 % of the voices' own volume.</summary>
        public const int VoiceStepMax = 5;
        public const int VoiceStepDefault = 4;                          // 80 %: the VoiceDirector's own default
        public const int SensitivityMin = 1, SensitivityMax = 10, SensitivityDefault = 5;

        private static bool _loaded;
        private static int _master = MasterDefault, _voiceStep = VoiceStepDefault, _sensitivity = SensitivityDefault;
        private static bool _invertY, _fullscreen;
        private static int _quality, _defaultQuality;
        private static bool _defaultFullscreen;
        private static bool _hasQualityKey, _hasVoiceKeys, _hasMasterKey;
        private static float _lookScale = 1f, _ySign = 1f;

        /// <summary>Multiplier on the look sensitivity of the walking controller and the bike. Level 5 is 1 (today's feel); each level is 25 % more or less.</summary>
        public static float LookScale => _lookScale;
        /// <summary>+1 normally, -1 with "Invert look (Y)": multiply the vertical mouse delta by this.</summary>
        public static float YSign => _ySign;

        public static int MasterPercent { get { EnsureLoaded(); return _master; } }
        public static int VoiceStep { get { EnsureLoaded(); return _voiceStep; } }
        public static int Sensitivity { get { EnsureLoaded(); return _sensitivity; } }
        public static bool InvertY { get { EnsureLoaded(); return _invertY; } }
        public static bool Fullscreen { get { EnsureLoaded(); return _fullscreen; } }
        public static int QualityLevel { get { EnsureLoaded(); return _quality; } }
        /// <summary>
        /// The quality names, or an empty array. The row is offered only with more than one. In the Unity EDITOR it is always empty (like the Editor's missing window mode):
        /// a quality level changed in Play mode persists in the project, and the builder configures only the project's current level's URP asset, so the other levels would look wrong.
        /// </summary>
        public static string[] QualityNames
        {
            get
            {
#if UNITY_EDITOR
                return new string[0];
#else
                try { return QualitySettings.names ?? new string[0]; } catch { return new string[0]; }
#endif
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Enter Play Mode without a domain reload keeps statics: start again from the defaults.
            _loaded = false;
            _master = MasterDefault; _voiceStep = VoiceStepDefault; _sensitivity = SensitivityDefault;
            _invertY = false; _fullscreen = false; _quality = 0; _defaultQuality = 0;
            _hasQualityKey = false; _hasVoiceKeys = false; _hasMasterKey = false;
            _lookScale = 1f; _ySign = 1f;
        }

        private static void EnsureLoaded() { if (!_loaded) Load(); }

        /// <summary>Reads the saved values (and remembers the project's own quality level and window mode as the defaults).</summary>
        public static void Load()
        {
            if (!_loaded)
            {
                _defaultQuality = SafeQualityLevel();
                _defaultFullscreen = Screen.fullScreen;
            }
            _loaded = true;
            _master = MasterDefault; _voiceStep = VoiceStepDefault; _sensitivity = SensitivityDefault;
            _invertY = false; _quality = _defaultQuality; _fullscreen = _defaultFullscreen;
            _hasQualityKey = false; _hasVoiceKeys = false; _hasMasterKey = false;
            try
            {
                if (PlayerPrefs.HasKey(KeyMaster)) { _hasMasterKey = true; _master = Mathf.Clamp(PlayerPrefs.GetInt(KeyMaster, MasterDefault), 0, 100); }
                _master = Mathf.Clamp(Mathf.RoundToInt(_master / 10f) * 10, 0, 100);
                if (PlayerPrefs.HasKey(KeySensitivity)) _sensitivity = Mathf.Clamp(PlayerPrefs.GetInt(KeySensitivity, SensitivityDefault), SensitivityMin, SensitivityMax);
                if (PlayerPrefs.HasKey(KeyInvertY)) _invertY = PlayerPrefs.GetInt(KeyInvertY, 0) != 0;
                if (PlayerPrefs.HasKey(KeyFullscreen)) _fullscreen = PlayerPrefs.GetInt(KeyFullscreen, _fullscreen ? 1 : 0) != 0;
                int n = QualityNames.Length;
                if (n > 1 && PlayerPrefs.HasKey(KeyQuality))
                {
                    _quality = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, _quality), 0, n - 1);
                    _hasQualityKey = true;
                }
                if (PlayerPrefs.HasKey(KeyVoices) || PlayerPrefs.HasKey(KeyVoiceVolume))
                {
                    _hasVoiceKeys = true;
                    bool on = PlayerPrefs.GetInt(KeyVoices, 1) != 0;
                    float vol = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyVoiceVolume, VoiceStepDefault * 0.2f));
                    int step = Mathf.Clamp(Mathf.RoundToInt(vol * 5f), 1, VoiceStepMax);
                    _voiceStep = on ? step : 0;
                }
            }
            catch { /* settings are a convenience */ }
            RefreshDerived();
        }

        /// <summary>Pushes every value to the engine and to the systems that exist now. Safe to call again.</summary>
        public static void Apply()
        {
            EnsureLoaded();
            if (_hasMasterKey) AudioListener.volume = _master / 100f; // only a saved choice: never touch the engine's own volume for a player who never changed it
            RefreshDerived();
            if (_hasQualityKey) ApplyQuality();
#if !UNITY_EDITOR
            if (Screen.fullScreen != _fullscreen) Screen.fullScreen = _fullscreen; // the Editor's Game view has no window mode
#endif
            if (_hasVoiceKeys) ApplyVoices();
        }

        // ------------------------------------------------------------------ setters (each applies at once and saves)

        public static void SetMasterPercent(int percent)
        {
            EnsureLoaded();
            _master = Mathf.Clamp(Mathf.RoundToInt(percent / 10f) * 10, 0, 100);
            _hasMasterKey = true;
            AudioListener.volume = _master / 100f;
            SaveInt(KeyMaster, _master);
        }

        public static void SetVoiceStep(int step)
        {
            EnsureLoaded();
            _voiceStep = Mathf.Clamp(step, 0, VoiceStepMax);
            _hasVoiceKeys = true;
            try
            {
                PlayerPrefs.SetInt(KeyVoices, _voiceStep > 0 ? 1 : 0);
                if (_voiceStep > 0) PlayerPrefs.SetFloat(KeyVoiceVolume, _voiceStep * 0.2f);
                PlayerPrefs.Save();
            }
            catch { }
            ApplyVoices();
        }

        public static void SetSensitivity(int level)
        {
            EnsureLoaded();
            _sensitivity = Mathf.Clamp(level, SensitivityMin, SensitivityMax);
            RefreshDerived();
            SaveInt(KeySensitivity, _sensitivity);
        }

        public static void SetInvertY(bool on)
        {
            EnsureLoaded();
            _invertY = on;
            RefreshDerived();
            SaveInt(KeyInvertY, on ? 1 : 0);
        }

        public static void SetQualityLevel(int index)
        {
            EnsureLoaded();
            int n = QualityNames.Length;
            if (n < 2) return;
            _quality = Mathf.Clamp(index, 0, n - 1);
            _hasQualityKey = true;
            ApplyQuality();
            SaveInt(KeyQuality, _quality);
        }

        public static void SetFullscreen(bool on)
        {
            EnsureLoaded();
            _fullscreen = on;
#if !UNITY_EDITOR
            Screen.fullScreen = on;
#endif
            SaveInt(KeyFullscreen, on ? 1 : 0);
        }

        /// <summary>Every setting back to its default (quality and window mode to what the project started with), applied and saved.</summary>
        public static void ResetToDefaults()
        {
            EnsureLoaded();
            SetMasterPercent(MasterDefault);
            SetVoiceStep(VoiceStepDefault);
            SetSensitivity(SensitivityDefault);
            SetInvertY(false);
            if (QualityNames.Length > 1) SetQualityLevel(_defaultQuality);
            SetFullscreen(_defaultFullscreen);
        }

        // ------------------------------------------------------------------ helpers

        private static void RefreshDerived()
        {
            _lookScale = Mathf.Pow(1.25f, _sensitivity - SensitivityDefault);
            _ySign = _invertY ? -1f : 1f;
        }

        private static int SafeQualityLevel()
        {
            try { return QualitySettings.GetQualityLevel(); } catch { return 0; }
        }

        private static void ApplyQuality()
        {
            try
            {
                int n = QualityNames.Length;
                if (n < 2) return;
                int q = Mathf.Clamp(_quality, 0, n - 1);
                if (q != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(q); // applyExpensiveChanges defaults to true
            }
            catch { }
        }

        private static void ApplyVoices()
        {
            var vd = VoiceDirector.Instance;
            if (vd == null) return; // not created yet: it reads the same two keys itself when it wakes up
            vd.SetVoices(_voiceStep > 0);
            if (_voiceStep > 0) vd.SetVoiceVolume(_voiceStep * 0.2f);
        }

        private static void SaveInt(string key, int value)
        {
            try { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); } catch { }
        }
    }
}
