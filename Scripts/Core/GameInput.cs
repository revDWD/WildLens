using UnityEngine;
#if ENABLE_INPUT_SYSTEM && WILDLENS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace WildLens.Core
{
    /// <summary>
    /// Single point of contact between gameplay code and the input backend.
    /// Uses the Input System package when it is installed and active, otherwise the legacy Input Manager,
    /// so the slice runs in either project configuration. Rebinding / gamepad support can be added here later
    /// without touching gameplay code.
    /// </summary>
    public static class GameInput
    {
        // The new Input System reports raw pixel deltas; the legacy "Mouse X/Y" axes are pixels * 0.1.
        private const float NewInputMouseScale = 0.1f;

        public static Vector2 Move
        {
            get
            {
                float x = 0f, y = 0f;
                if (Held(Key.Left)) x -= 1f;
                if (Held(Key.Right)) x += 1f;
                if (Held(Key.Back)) y -= 1f;
                if (Held(Key.Forward)) y += 1f;
                var v = new Vector2(x, y);
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        public static Vector2 Look
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && WILDLENS_INPUT_SYSTEM
                var mouse = Mouse.current;
                return mouse == null ? Vector2.zero : mouse.delta.ReadValue() * NewInputMouseScale;
#else
                return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
            }
        }

        /// <summary>
        /// Raw vertical scroll value this frame, exactly as the input backend reports it (positive = away from the
        /// user). Its scale depends on the backend and settings, so gameplay should use <see cref="ZoomDirection"/>.
        ///   • Input System ≥ 1.9 (Unity 6 default, ScrollDeltaBehavior.UniformAcrossAllPlatforms): ±1 per notch
        ///   • Input System &lt; 1.9, or KeepPlatformSpecificInputRange: ±120 per notch on Windows, ±1 on macOS/Linux
        ///   • Legacy Input Manager: about ±1 per notch
        ///   • Trackpads: many small fractional values
        /// </summary>
        public static float ScrollRaw
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && WILDLENS_INPUT_SYSTEM
                var mouse = Mouse.current;
                return mouse == null ? 0f : mouse.scroll.ReadValue().y;
#else
                return Input.mouseScrollDelta.y;
#endif
            }
        }

        /// <summary>
        /// Zoom intent this frame, independent of scroll scaling: the sign of the scroll wheel, plus the E (in) and
        /// Q (out) keys. -1, 0 or +1. Callers apply their own step rate limiting.
        /// </summary>
        /// <remarks>
        /// 0.3.x divided the raw value by 120, assuming Windows-style deltas. With Input System 1.9+ a notch is ±1,
        /// so one notch became 0.008 and needed ~60 notches per zoom step, so the wheel "did nothing". Using the
        /// sign makes every backend and setting behave the same.
        /// </remarks>
        public static int ZoomDirection
        {
            get
            {
                if (Pressed(Key.ZoomIn)) return 1;
                if (Pressed(Key.ZoomOut)) return -1;
                float raw = ScrollRaw;
                if (raw > 0.0001f) return 1;
                if (raw < -0.0001f) return -1;
                return 0;
            }
        }

        /// <summary>Name of the active input backend (diagnostics).</summary>
        public static string Backend
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && WILDLENS_INPUT_SYSTEM
                return "Input System package";
#else
                return "Legacy Input Manager";
#endif
            }
        }

        public static bool DiagnosticsTogglePressed => Pressed(Key.Diagnostics);
        public static bool ZoomSelfTestPressed => Pressed(Key.ZoomSelfTest);

        public static bool SprintHeld => Held(Key.Sprint);
        public static bool CameraRaiseHeld => MouseHeld(1);
        public static bool ShutterPressed => MouseDown(0) || Pressed(Key.Shutter);
        public static bool PrimaryClickPressed => MouseDown(0);
        public static bool JournalTogglePressed => Pressed(Key.Journal) || Pressed(Key.JournalAlt);
        public static bool CancelPressed => Pressed(Key.Cancel);
        public static bool NavigateUpPressed => Pressed(Key.Forward) || Pressed(Key.Up);
        public static bool NavigateDownPressed => Pressed(Key.Back) || Pressed(Key.Down);
        /// <summary>Enter or Space: choose the highlighted row of the pause card (1.12).</summary>
        public static bool ConfirmPressed => Pressed(Key.Enter) || Pressed(Key.Space);
        /// <summary>Backspace: back out of the settings page to the pause list (Esc does the same).</summary>
        public static bool BackspacePressed => Pressed(Key.Backspace);
        public static bool ToggleHintsPressed => Pressed(Key.Hints);
        /// <summary>H: the Field Guide controls card (the old always-on hint block is gone). Same key as <see cref="ToggleHintsPressed"/>.</summary>
        public static bool ControlsTogglePressed => Pressed(Key.Hints);
        /// <summary>A (and the left arrow): previous page inside the journal.</summary>
        public static bool NavigateLeftPressed => Pressed(Key.Left) || Pressed(Key.LeftArrow);
        /// <summary>D (and the right arrow): next page inside the journal.</summary>
        public static bool NavigateRightPressed => Pressed(Key.Right) || Pressed(Key.RightArrow);
        /// <summary>
        /// C toggles crouch (primary). Holding Left Ctrl also crouches; handy in builds, but in the Unity Editor
        /// Ctrl combinations can trigger editor shortcuts (Ctrl+P stops Play mode), so C is the advertised key.
        /// </summary>
        public static bool CrouchTogglePressed => Pressed(Key.CrouchToggle);
        public static bool CrouchHeld => Held(Key.CrouchHold);
        /// <summary>R: ride / park the trail bike. (E and Q are zoom; F is the shutter.)</summary>
        public static bool InteractPressed => Pressed(Key.Interact);
        /// <summary>Hold T: let time pass (wait for the light) while standing still.</summary>
        public static bool WaitHeld => Held(Key.Wait);
        /// <summary>M: macro lens on/off with the camera raised (1.5).</summary>
        public static bool MacroPressed => Pressed(Key.Macro);

        private enum Key { Forward, Back, Left, Right, Up, Down, Sprint, Shutter, Journal, JournalAlt, Cancel, Hints, CrouchToggle, CrouchHold, ZoomIn, ZoomOut, Diagnostics, ZoomSelfTest, Interact, Wait, Macro, LeftArrow, RightArrow, Enter, Space, Backspace }

        /// <summary>
        /// Short on-screen names of the bindings, for prompts and the controls card. Both backends bind the same keys
        /// (see <c>Control</c> and <c>Code</c> below), so one table serves both: change a binding there and here together.
        /// </summary>
        public static class Labels
        {
            public static readonly string Move = "W A S D";
            public static readonly string Forward = Name(Key.Forward);
            public static readonly string Back = Name(Key.Back);
            public static readonly string Left = Name(Key.Left);
            public static readonly string Right = Name(Key.Right);
            public static readonly string Sprint = Name(Key.Sprint);
            public static readonly string Shutter = Name(Key.Shutter);
            public static readonly string Journal = Name(Key.Journal);
            public static readonly string JournalAlt = Name(Key.JournalAlt);
            public static readonly string Cancel = Name(Key.Cancel);
            public static readonly string Controls = Name(Key.Hints);
            public static readonly string Crouch = Name(Key.CrouchToggle);
            public static readonly string ZoomIn = Name(Key.ZoomIn);
            public static readonly string ZoomOut = Name(Key.ZoomOut);
            public static readonly string Interact = Name(Key.Interact);
            public static readonly string Wait = Name(Key.Wait);
            public static readonly string Macro = Name(Key.Macro);
            public static readonly string Pause = Name(Key.Cancel);
            public static readonly string Up = Name(Key.Up);
            public static readonly string Down = Name(Key.Down);
            public static readonly string Confirm = Name(Key.Enter);
            public static readonly string Backspace = Name(Key.Backspace);
            public const string RaiseCamera = "RMB";
            public const string ShutterClick = "LMB";
            public const string Scroll = "Scroll";
        }

        private static string Name(Key key)
        {
            switch (key)
            {
                case Key.Forward: return "W";
                case Key.Back: return "S";
                case Key.Left: return "A";
                case Key.Right: return "D";
                case Key.Up: return "Up";
                case Key.Down: return "Down";
                case Key.Sprint: return "Shift";
                case Key.Shutter: return "F";
                case Key.Journal: return "J";
                case Key.JournalAlt: return "Tab";
                case Key.Cancel: return "Esc";
                case Key.Hints: return "H";
                case Key.CrouchToggle: return "C";
                case Key.CrouchHold: return "Ctrl";
                case Key.ZoomIn: return "E";
                case Key.ZoomOut: return "Q";
                case Key.Interact: return "R";
                case Key.Wait: return "T";
                case Key.Macro: return "M";
                case Key.LeftArrow: return "Left";
                case Key.RightArrow: return "Right";
                case Key.Enter: return "Enter";
                case Key.Space: return "Space";
                case Key.Backspace: return "Backspace";
                default: return "";
            }
        }

#if ENABLE_INPUT_SYSTEM && WILDLENS_INPUT_SYSTEM
        private static UnityEngine.InputSystem.Controls.KeyControl Control(Keyboard k, Key key)
        {
            switch (key)
            {
                case Key.Forward: return k.wKey;
                case Key.Back: return k.sKey;
                case Key.Left: return k.aKey;
                case Key.Right: return k.dKey;
                case Key.Up: return k.upArrowKey;
                case Key.Down: return k.downArrowKey;
                case Key.Sprint: return k.leftShiftKey;
                case Key.Shutter: return k.fKey;
                case Key.Journal: return k.jKey;
                case Key.JournalAlt: return k.tabKey;
                case Key.Cancel: return k.escapeKey;
                case Key.Hints: return k.hKey;
                case Key.CrouchToggle: return k.cKey;
                case Key.CrouchHold: return k.leftCtrlKey;
                case Key.ZoomIn: return k.eKey;
                case Key.ZoomOut: return k.qKey;
                case Key.Diagnostics: return k.f3Key;
                case Key.ZoomSelfTest: return k.f4Key;
                case Key.Interact: return k.rKey;
                case Key.Wait: return k.tKey;
                case Key.Macro: return k.mKey;
                case Key.LeftArrow: return k.leftArrowKey;
                case Key.RightArrow: return k.rightArrowKey;
                case Key.Enter: return k.enterKey;
                case Key.Space: return k.spaceKey;
                case Key.Backspace: return k.backspaceKey;
                default: return null;
            }
        }

        private static bool Held(Key key)
        {
            var k = Keyboard.current;
            var c = k == null ? null : Control(k, key);
            return c != null && c.isPressed;
        }

        private static bool Pressed(Key key)
        {
            var k = Keyboard.current;
            var c = k == null ? null : Control(k, key);
            return c != null && c.wasPressedThisFrame;
        }

        private static bool MouseHeld(int button)
        {
            var m = Mouse.current;
            if (m == null) return false;
            return button == 0 ? m.leftButton.isPressed : m.rightButton.isPressed;
        }

        private static bool MouseDown(int button)
        {
            var m = Mouse.current;
            if (m == null) return false;
            return button == 0 ? m.leftButton.wasPressedThisFrame : m.rightButton.wasPressedThisFrame;
        }
#else
        private static KeyCode Code(Key key)
        {
            switch (key)
            {
                case Key.Forward: return KeyCode.W;
                case Key.Back: return KeyCode.S;
                case Key.Left: return KeyCode.A;
                case Key.Right: return KeyCode.D;
                case Key.Up: return KeyCode.UpArrow;
                case Key.Down: return KeyCode.DownArrow;
                case Key.Sprint: return KeyCode.LeftShift;
                case Key.Shutter: return KeyCode.F;
                case Key.Journal: return KeyCode.J;
                case Key.JournalAlt: return KeyCode.Tab;
                case Key.Cancel: return KeyCode.Escape;
                case Key.Hints: return KeyCode.H;
                case Key.CrouchToggle: return KeyCode.C;
                case Key.CrouchHold: return KeyCode.LeftControl;
                case Key.ZoomIn: return KeyCode.E;
                case Key.ZoomOut: return KeyCode.Q;
                case Key.Diagnostics: return KeyCode.F3;
                case Key.ZoomSelfTest: return KeyCode.F4;
                case Key.Interact: return KeyCode.R;
                case Key.Wait: return KeyCode.T;
                case Key.Macro: return KeyCode.M;
                case Key.LeftArrow: return KeyCode.LeftArrow;
                case Key.RightArrow: return KeyCode.RightArrow;
                case Key.Enter: return KeyCode.Return;
                case Key.Space: return KeyCode.Space;
                case Key.Backspace: return KeyCode.Backspace;
                default: return KeyCode.None;
            }
        }

        private static bool Held(Key key) => Input.GetKey(Code(key));
        private static bool Pressed(Key key) => Input.GetKeyDown(Code(key));
        private static bool MouseHeld(int button) => Input.GetMouseButton(button);
        private static bool MouseDown(int button) => Input.GetMouseButtonDown(button);
#endif
    }
}
