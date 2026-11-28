using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WildLens.Core;

namespace WildLens.UI
{
    /// <summary>
    /// The pause card (1.12): Esc, on foot or riding, opens one paper card in the controls card's style (same size, paper, spine
    /// and shadow). Two pages share it, both driven by the keyboard exactly like the journal (no mouse, no EventSystem):
    ///   Pause     Resume · Controls · Settings · Journal      W / S (or Up / Down) choose, Enter / Space select, Esc resume
    ///   Settings  seven rows, W / S choose, A / D (or Left / Right) change, Enter toggles, Esc / Backspace back
    /// While it is open the world is paused through <see cref="WildLensGame.SetUiOpen"/>, the same way the journal pauses it, so the
    /// cursor is freed and gameplay (the bike included) ignores input until it closes. Nothing here uses time: input is read from the
    /// keyboard each frame, so <c>Time.timeScale == 0</c> does not matter. Controls opens the controls card on top and comes back
    /// here when it closes; Journal hands the pause over to the journal (closing the journal resumes the game).
    /// The settings themselves live in <see cref="GameSettings"/>; this file only draws them and calls its setters.
    ///
    /// Layout (reference canvas 1920 x 1080, match 0.5, so the visible canvas is 1920x1080, 1821x1138, 2200x943 or 1663x1247 for the
    /// four screens tested; width x height is always about 2.07 million): the card is 1480 x 800, centred, so it keeps at least
    /// 71 px above and below (2200x943) and 91 px left and right (1663x1247). Pause rows: 820 wide, 64 high, pitch 84, first row 170 px
    /// below the card's top. Settings rows: 1220 wide, 54 high, pitch 62, first row 138 px below the top, label 480 px, bar of ten
    /// 22 px pips (292 px), value text 330 px, or a 660 px word column; seven rows end at 574 px, the footer sits at 776 px.
    ///
    /// Icons: every row is built by <see cref="Row"/>, which makes a hidden icon Image. A later editor step (for the casual icons
    /// pack) only has to call <see cref="SetIcon"/> with a sprite for a pause row or a settings row; nothing else changes.
    /// </summary>
    public class PauseMenuView
    {
        private enum Page { Closed, Pause, Settings, Child }
        private enum Setting { Master, Voices, Look, Invert, Quality, Fullscreen, Reset }

        private sealed class RowView
        {
            public Image bg, marker, icon;
            public Text label, value;
            public Image[] pips;
            public float labelX, labelW;
            public int filled = -1;
        }

        private static readonly string[] PauseLabels = { "Resume", "Controls", "Settings", "Journal" };

        private readonly Canvas _canvas;
        private readonly WildLensGame _game;
        private readonly ControlsCardView _controls;
        private readonly RectTransform _pausePage, _settingsPage;
        private readonly Text _subtitle, _footer, _measure;
        private readonly List<RowView> _pauseRows = new List<RowView>();
        private readonly List<RowView> _settingRows = new List<RowView>();
        private readonly List<Setting> _settingIds = new List<Setting>();
        private Page _page = Page.Closed;
        private int _selPause, _selSetting;
        private int _skipFrame = -1;

        private static readonly Color Marker = UIFactory.Accent;
        private static readonly Color PipOn = UIFactory.Ink;
        private static readonly Color PipOff = new Color(UIFactory.Ink.r, UIFactory.Ink.g, UIFactory.Ink.b, 0.2f);

        /// <summary>True while the pause card or its settings page is showing.</summary>
        public bool IsOpen => _page == Page.Pause || _page == Page.Settings;
        /// <summary>True from Esc until the card closes, including while the controls card sits on top of it.</summary>
        public bool IsActive => _page != Page.Closed;

        public PauseMenuView(Transform parent, WildLensGame game, ControlsCardView controls)
        {
            _game = game;
            _controls = controls;
            _canvas = UIFactory.CreateCanvas("Pause Canvas", 11, parent);
            var root = (RectTransform)_canvas.transform;

            var dim = UIFactory.CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.55f));
            UIFactory.Stretch(dim.rectTransform);

            var card = UIFactory.CreateImage("Card", root, UIFactory.Paper);
            UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1480f, 800f));
            var b = card.rectTransform;
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(6f, -8f);

            var spine = UIFactory.CreateImage("Spine", b, UIFactory.Accent);
            spine.rectTransform.anchorMin = new Vector2(0f, 0f);
            spine.rectTransform.anchorMax = new Vector2(0f, 1f);
            spine.rectTransform.pivot = new Vector2(0f, 0.5f);
            spine.rectTransform.sizeDelta = new Vector2(14f, 0f);

            var title = UIFactory.CreateText("Title", b, "Willow Creek Nature Reserve", 44, UIFactory.Ink, TextAnchor.UpperLeft, FontStyle.Bold);
            UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(56f, -34f), new Vector2(980f, 60f));
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            _subtitle = UIFactory.CreateText("Subtitle", b, "Paused", 24, Faint(0.65f), TextAnchor.UpperRight, FontStyle.Italic);
            UIFactory.Place(_subtitle.rectTransform, new Vector2(1f, 1f), new Vector2(-56f, -50f), new Vector2(360f, 32f));
            var rule = UIFactory.CreateImage("Rule", b, Faint(0.4f));
            UIFactory.Place(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(1380f, 2f));

            _measure = UIFactory.CreateText("Measure", b, "", 30, UIFactory.Ink, TextAnchor.UpperLeft);
            _measure.horizontalOverflow = HorizontalWrapMode.Overflow;
            _measure.enabled = false;

            _pausePage = UIFactory.CreateRect("Pause Page", b);
            UIFactory.Stretch(_pausePage);
            _settingsPage = UIFactory.CreateRect("Settings Page", b);
            UIFactory.Stretch(_settingsPage);

            BuildPausePage();
            BuildSettingsPage();
            P14ApplyPackIcons();

            _footer = UIFactory.CreateText("Footer", b, "", 20, Faint(0.7f), TextAnchor.LowerCenter);
            UIFactory.Place(_footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1200f, 30f));

            ShowPage(Page.Pause);
            _page = Page.Closed; // built hidden: the card opens on Esc
            _canvas.gameObject.SetActive(false);
        }

        private static Color Faint(float a) => new Color(UIFactory.Ink.r, UIFactory.Ink.g, UIFactory.Ink.b, a);

        // ------------------------------------------------------------------ building

        private void BuildPausePage()
        {
            string[] hints = { GameInput.Labels.Pause, GameInput.Labels.Controls, "", GameInput.Labels.Journal + " / " + GameInput.Labels.JournalAlt };
            for (int i = 0; i < PauseLabels.Length; i++)
            {
                var r = Row(_pausePage, 330f, 170f + i * 84f, 820f, 64f, PauseLabels[i], hints[i], 36, 0, 0f);
                _pauseRows.Add(r);
            }
        }

        private void BuildSettingsPage()
        {
            _settingIds.Add(Setting.Master); _settingIds.Add(Setting.Voices); _settingIds.Add(Setting.Look); _settingIds.Add(Setting.Invert);
            if (GameSettings.QualityNames.Length > 1) _settingIds.Add(Setting.Quality); // one level: nothing to choose, so no row
            _settingIds.Add(Setting.Fullscreen); _settingIds.Add(Setting.Reset);

            for (int i = 0; i < _settingIds.Count; i++)
            {
                var id = _settingIds[i];
                string label = LabelOf(id);
                bool bar = id == Setting.Master || id == Setting.Voices || id == Setting.Look;
                float y = 138f + i * 62f + (id == Setting.Reset ? 14f : 0f);
                var r = Row(_settingsPage, 130f, y, 1220f, 54f, label, "", 30, bar ? 10 : 0, bar ? 972f : 660f);
                _settingRows.Add(r);
            }
        }

        private static string LabelOf(Setting s)
        {
            switch (s)
            {
                case Setting.Master: return "Master volume";
                case Setting.Voices: return "Animal voices";
                case Setting.Look: return "Mouse sensitivity";
                case Setting.Invert: return "Invert look (Y)";
                case Setting.Quality: return "Graphics quality";
                case Setting.Fullscreen: return "Fullscreen";
                default: return "Reset to defaults";
            }
        }

        /// <summary>
        /// One row: a highlight, a marker, an optional icon, a label and a value (a word, or a bar of <paramref name="pipCount"/> pips
        /// with a word beside it). <paramref name="valueX"/> is where the value text starts (card pixels); for a pause row (no pips,
        /// valueX 0) the value is a faint hint at the row's right edge.
        /// </summary>
        private RowView Row(RectTransform parent, float x, float y, float w, float h, string label, string value, int size, int pipCount, float valueX, Sprite icon = null)
        {
            var r = new RowView();
            var top = new Vector2(0f, 1f);
            r.bg = UIFactory.CreateImage("Row", parent, new Color(0f, 0f, 0f, 0f));
            UIFactory.Place(r.bg.rectTransform, top, new Vector2(x, -y), new Vector2(w, h));
            r.marker = UIFactory.CreateImage("Marker", parent, Marker);
            UIFactory.Place(r.marker.rectTransform, top, new Vector2(x, -y), new Vector2(6f, h));
            r.marker.enabled = false;
            r.icon = UIFactory.CreateImage("Icon", parent, Color.white);
            UIFactory.Place(r.icon.rectTransform, top, new Vector2(x + 16f, -(y + (h - 40f) * 0.5f)), new Vector2(40f, 40f));
            r.icon.enabled = false;

            r.labelX = x + 28f;
            r.labelW = pipCount > 0 || valueX > 0f ? 480f : w - 56f - 200f;
            r.label = UIFactory.CreateText("Label", parent, label, size, UIFactory.Ink, TextAnchor.MiddleLeft);
            UIFactory.Place(r.label.rectTransform, top, new Vector2(r.labelX, -y), new Vector2(r.labelW, h));
            r.label.horizontalOverflow = HorizontalWrapMode.Overflow;

            if (valueX > 0f)
            {
                float vw = pipCount > 0 ? 330f : 660f;
                r.value = UIFactory.CreateText("Value", parent, value, size, UIFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIFactory.Place(r.value.rectTransform, top, new Vector2(valueX, -y), new Vector2(vw, h));
            }
            else
            {
                r.value = UIFactory.CreateText("Hint", parent, value, 24, Faint(0.55f), TextAnchor.MiddleRight, FontStyle.Italic);
                UIFactory.Place(r.value.rectTransform, top, new Vector2(x + w - 28f - 220f, -y), new Vector2(220f, h));
            }
            r.value.horizontalOverflow = HorizontalWrapMode.Overflow;

            if (pipCount > 0)
            {
                r.pips = new Image[pipCount];
                for (int i = 0; i < pipCount; i++)
                {
                    var p = UIFactory.CreateImage("Pip", parent, PipOff);
                    UIFactory.Place(p.rectTransform, top, new Vector2(660f + i * 30f, -(y + (h - 22f) * 0.5f)), new Vector2(22f, 22f));
                    r.pips[i] = p;
                }
            }
            if (icon != null) SetRowIcon(r, icon);
            return r;
        }

        /// <summary>
        /// The hook for the icon pack: gives a row an icon (null removes it). <paramref name="settingsPage"/> picks the page;
        /// <paramref name="row"/> is the row's position from the top (pause: Resume 0, Controls 1, Settings 2, Journal 3;
        /// settings: Master volume 0, Animal voices 1, Mouse sensitivity 2, Invert look 3, Graphics quality 4 when present,
        /// Fullscreen, Reset to defaults last). An editor step assigns sprites by calling this once the HUD exists.
        /// </summary>
        public void SetIcon(bool settingsPage, int row, Sprite sprite)
        {
            var rows = settingsPage ? _settingRows : _pauseRows;
            if (row < 0 || row >= rows.Count) return;
            SetRowIcon(rows[row], sprite);
        }

        /// <summary>
        /// 1.14: the cog from the director's icon pack beside the pause page's Settings row (row 2), when the builder found one and stored it in the scene
        /// (<see cref="PauseIcons"/>). No such object, or an empty slot: nothing changes. Never throws (a card without an icon is fine).
        /// </summary>
        private void P14ApplyPackIcons()
        {
            try
            {
                var icons = SceneQuery.FindOne<PauseIcons>();
                if (icons != null && icons.settings != null) SetIcon(false, 2, icons.settings);
            }
            catch (System.Exception) { }
        }

        private static void SetRowIcon(RowView r, Sprite sprite)
        {
            r.icon.sprite = sprite;
            r.icon.enabled = sprite != null;
            float shift = sprite != null ? 56f : 0f;
            var p = r.label.rectTransform.anchoredPosition;
            r.label.rectTransform.anchoredPosition = new Vector2(r.labelX + shift, p.y);
        }

        // ------------------------------------------------------------------ input

        /// <summary>Call every frame from the HUD controller (also while the HUD is hidden).</summary>
        public void Update()
        {
            int frame = Time.frameCount;
            if (_page == Page.Closed)
            {
                // Esc opens it, unless a menu is open or closed this very frame (that Esc belonged to the menu, not to us).
                if (_game != null && !_game.IsUiOpen && _game.UiClosedFrame != frame && GameInput.CancelPressed) OpenPause();
                return;
            }
            if (_page == Page.Child || _skipFrame == frame) return;
            if (_game == null || !_game.IsUiOpen) { HideCard(); return; } // something else released the pause: never stay half open

            if (_page == Page.Pause) UpdatePause(); else UpdateSettings();
        }

        private void UpdatePause()
        {
            if (GameInput.CancelPressed) { Close(); return; }
            int n = _pauseRows.Count;
            if (GameInput.NavigateUpPressed) { _selPause = (_selPause - 1 + n) % n; RefreshPause(); }
            if (GameInput.NavigateDownPressed) { _selPause = (_selPause + 1) % n; RefreshPause(); }
            if (!GameInput.ConfirmPressed) return;

            switch (_selPause)
            {
                case 0: Close(); break;
                case 1: OpenControls(); break;
                case 2: ShowPage(Page.Settings); break;
                default: OpenJournal(); break;
            }
        }

        private void UpdateSettings()
        {
            if (GameInput.CancelPressed || GameInput.BackspacePressed) { _selPause = 2; ShowPage(Page.Pause); return; }
            int n = _settingRows.Count;
            bool moved = false;
            if (GameInput.NavigateUpPressed) { _selSetting = (_selSetting - 1 + n) % n; moved = true; }
            if (GameInput.NavigateDownPressed) { _selSetting = (_selSetting + 1) % n; moved = true; }
            int delta = 0;
            if (GameInput.NavigateLeftPressed) delta -= 1;
            if (GameInput.NavigateRightPressed) delta += 1;
            bool confirm = GameInput.ConfirmPressed;
            if (delta != 0 || confirm) Change(_settingIds[_selSetting], delta, confirm);
            if (moved || delta != 0 || confirm) RefreshSettings();
        }

        /// <summary>Applies one key press to one setting. Bars clamp at their ends; words and quality wrap round.</summary>
        private static void Change(Setting s, int delta, bool confirm)
        {
            switch (s)
            {
                case Setting.Master:
                    if (delta != 0) GameSettings.SetMasterPercent(GameSettings.MasterPercent + delta * 10);
                    break;
                case Setting.Voices:
                    if (delta != 0) GameSettings.SetVoiceStep(GameSettings.VoiceStep + delta);
                    break;
                case Setting.Look:
                    if (delta != 0) GameSettings.SetSensitivity(GameSettings.Sensitivity + delta);
                    break;
                case Setting.Invert:
                    GameSettings.SetInvertY(!GameSettings.InvertY);
                    break;
                case Setting.Quality:
                {
                    int n = GameSettings.QualityNames.Length;
                    if (n > 1) GameSettings.SetQualityLevel(((GameSettings.QualityLevel + (delta != 0 ? delta : 1)) % n + n) % n);
                    break;
                }
                case Setting.Fullscreen:
                    GameSettings.SetFullscreen(!GameSettings.Fullscreen);
                    break;
                default:
                    if (confirm) GameSettings.ResetToDefaults();
                    break;
            }
        }

        // ------------------------------------------------------------------ open / close

        private void OpenPause()
        {
            _selPause = 0;
            _skipFrame = Time.frameCount;
            _page = Page.Pause;
            ShowPage(Page.Pause);
            _canvas.gameObject.SetActive(true);
            _game.SetUiOpen(true);
        }

        private void Close()
        {
            HideCard();
            _skipFrame = Time.frameCount;
            if (_game != null) _game.SetUiOpen(false);
        }

        private void HideCard()
        {
            _page = Page.Closed;
            _canvas.gameObject.SetActive(false);
        }

        private void OpenControls()
        {
            if (_controls == null) return;
            // Hide this card only once the controls card really opened: if it refuses, stay here (never paused with no UI on screen).
            if (!_controls.OpenFromPause(OnControlsClosed)) return;
            _page = Page.Child;
            _canvas.gameObject.SetActive(false);
        }

        private void OnControlsClosed()
        {
            _skipFrame = Time.frameCount; // the Esc or H that closed the controls card is not ours to read
            _page = Page.Pause;
            _canvas.gameObject.SetActive(true);
            ShowPage(Page.Pause);
        }

        private void OpenJournal()
        {
            var journal = SceneQuery.FindOne<JournalUI>();
            if (journal == null) return;
            HideCard(); // the journal takes over the pause: closing it resumes the game
            _skipFrame = Time.frameCount;
            journal.SetOpen(true);
        }

        // ------------------------------------------------------------------ drawing (only when something changed)

        private void ShowPage(Page page)
        {
            _page = page;
            _pausePage.gameObject.SetActive(page == Page.Pause);
            _settingsPage.gameObject.SetActive(page == Page.Settings);
            _subtitle.text = page == Page.Settings ? "Settings" : "Paused";
            string nav = GameInput.Labels.Forward + " / " + GameInput.Labels.Back;
            _footer.text = page == Page.Settings
                ? nav + "   choose        " + GameInput.Labels.Left + " / " + GameInput.Labels.Right + "   change        "
                  + GameInput.Labels.Confirm + "   select        " + GameInput.Labels.Pause + " / " + GameInput.Labels.Backspace + "   back"
                : nav + "   choose        " + GameInput.Labels.Confirm + "   select        " + GameInput.Labels.Pause + "   resume";
            if (page == Page.Settings) { _selSetting = Mathf.Clamp(_selSetting, 0, _settingRows.Count - 1); RefreshSettings(); }
            else RefreshPause();
        }

        private void RefreshPause()
        {
            for (int i = 0; i < _pauseRows.Count; i++) Highlight(_pauseRows[i], i == _selPause);
        }

        private void RefreshSettings()
        {
            for (int i = 0; i < _settingRows.Count; i++)
            {
                var r = _settingRows[i];
                Highlight(r, i == _selSetting);
                string text = "";
                int pips = -1;
                switch (_settingIds[i])
                {
                    case Setting.Master: text = GameSettings.MasterPercent + "%"; pips = GameSettings.MasterPercent / 10; break;
                    case Setting.Voices:
                        text = GameSettings.VoiceStep == 0 ? "Off" : GameSettings.VoiceStep * 20 + "%";
                        pips = GameSettings.VoiceStep * 2; break;
                    case Setting.Look: text = GameSettings.Sensitivity.ToString(); pips = GameSettings.Sensitivity; break;
                    case Setting.Invert: text = GameSettings.InvertY ? "On" : "Off"; break;
                    case Setting.Quality:
                    {
                        var names = GameSettings.QualityNames;
                        text = names.Length > 0 ? names[Mathf.Clamp(GameSettings.QualityLevel, 0, names.Length - 1)] : "";
                        break;
                    }
                    case Setting.Fullscreen: text = GameSettings.Fullscreen ? "On" : "Off"; break;
                    case Setting.Reset: text = GameInput.Labels.Confirm; break; // a button: its value is the key that presses it
                }
                SetValue(r, text, 660f);
                if (r.pips != null && r.filled != pips)
                {
                    r.filled = pips;
                    for (int p = 0; p < r.pips.Length; p++) r.pips[p].color = p < pips ? PipOn : PipOff;
                }
            }
        }

        private static void Highlight(RowView r, bool on)
        {
            r.bg.color = on ? UIFactory.PaperDark : new Color(0f, 0f, 0f, 0f);
            r.marker.enabled = on;
            r.label.fontStyle = on ? FontStyle.Bold : FontStyle.Normal;
        }

        /// <summary>Sets a value's text, shrinking the type (never below 16) so a long name, such as a graphics preset, stays inside its column.</summary>
        private void SetValue(RowView r, string text, float maxWidth)
        {
            int size = 30;
            if (r.pips == null && !string.IsNullOrEmpty(text))
            {
                _measure.fontSize = 30;
                _measure.fontStyle = FontStyle.Bold;
                _measure.text = text;
                float w = _measure.preferredWidth;
                if (w > maxWidth) size = Mathf.Clamp(Mathf.FloorToInt(30f * maxWidth / w), 16, 30);
            }
            if (r.value.fontSize != size) r.value.fontSize = size;
            if (r.value.text != text) r.value.text = text;
        }
    }
}
