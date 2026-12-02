using System;
using UnityEngine;

namespace AnemoiaTrainer
{
    /// <summary>Logical keys the trainer polls.</summary>
    public enum TrainerKey
    {
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        W, A, S, D,
        Space, LeftCtrl, LeftShift, Q, E,
        PageUp, PageDown, Insert, Home, Delete, End,
        LeftBracket, RightBracket, Escape, Grave,
        Digit1, Digit2, Digit3,
        KeyF, KeyV, KeyB, KeyN, KeyM, KeyG, KeyH, KeyJ, KeyK, KeyL,
        KeyP, KeyR, KeyT, KeyU, KeyI, KeyO, KeyY, KeyX, KeyC, KeyZ
    }

    /// <summary>
    /// Input bridge. The game disables the legacy input manager and reads
    /// bindings through the Input System package, so polling UnityEngine.Input
    /// throws. This helper tries the legacy API first and transparently falls
    /// back to Keyboard.current / Mouse.current.
    /// </summary>
    internal static class TrainerInput
    {
        private static int _legacyProbe = -1;   // -1 unknown, 0 unusable, 1 usable

        /// <summary>
        /// The legacy Input class either throws (manager disabled) or silently
        /// reports nothing, so it is only trusted when it can actually see a
        /// device. The Input System is the primary source.
        /// </summary>
        private static bool UseLegacy
        {
            get
            {
                if (_legacyProbe >= 0) return _legacyProbe == 1;
                try
                {
                    object any = Input.anyKey;
                    object mouse = Input.mousePresent;
                    _legacyProbe = (any is bool && mouse is bool) ? 1 : 0;
                }
                catch
                {
                    _legacyProbe = 0;
                }
                return _legacyProbe == 1;
            }
        }

        public static bool Held(TrainerKey key)
        {
            bool sys = SystemHeld(key);
            if (sys) return true;
            if (!UseLegacy) return false;
            try
            {
                KeyCode kc = ToKeyCode(key);
                return kc != KeyCode.None && Input.GetKey(kc);
            }
            catch { return false; }
        }

        public static bool Pressed(TrainerKey key)
        {
            bool sys = SystemPressed(key);
            if (sys) return true;
            if (!UseLegacy) return false;
            try
            {
                KeyCode kc = ToKeyCode(key);
                return kc != KeyCode.None && Input.GetKeyDown(kc);
            }
            catch { return false; }
        }

        private static KeyCode ToKeyCode(TrainerKey key)
        {
            switch (key)
            {
                case TrainerKey.W: return KeyCode.W;
                case TrainerKey.A: return KeyCode.A;
                case TrainerKey.S: return KeyCode.S;
                case TrainerKey.D: return KeyCode.D;
                case TrainerKey.Space: return KeyCode.Space;
                case TrainerKey.LeftCtrl: return KeyCode.LeftControl;
                case TrainerKey.LeftShift: return KeyCode.LeftShift;
                case TrainerKey.Escape: return KeyCode.Escape;
                default: return KeyCode.None;
            }
        }

        private static UnityEngine.InputSystem.Controls.KeyControl Control(
            UnityEngine.InputSystem.Keyboard kb, TrainerKey key)
        {
            switch (key)
            {
                case TrainerKey.F1: return kb.f1Key;
                case TrainerKey.F2: return kb.f2Key;
                case TrainerKey.F3: return kb.f3Key;
                case TrainerKey.F4: return kb.f4Key;
                case TrainerKey.F5: return kb.f5Key;
                case TrainerKey.F6: return kb.f6Key;
                case TrainerKey.F7: return kb.f7Key;
                case TrainerKey.F8: return kb.f8Key;
                case TrainerKey.F9: return kb.f9Key;
                case TrainerKey.F10: return kb.f10Key;
                case TrainerKey.F11: return kb.f11Key;
                case TrainerKey.F12: return kb.f12Key;
                case TrainerKey.W: return kb.wKey;
                case TrainerKey.A: return kb.aKey;
                case TrainerKey.S: return kb.sKey;
                case TrainerKey.D: return kb.dKey;
                case TrainerKey.Q: return kb.qKey;
                case TrainerKey.E: return kb.eKey;
                case TrainerKey.Space: return kb.spaceKey;
                case TrainerKey.LeftCtrl: return kb.leftCtrlKey;
                case TrainerKey.LeftShift: return kb.leftShiftKey;
                case TrainerKey.PageUp: return kb.pageUpKey;
                case TrainerKey.PageDown: return kb.pageDownKey;
                case TrainerKey.Insert: return kb.insertKey;
                case TrainerKey.Home: return kb.homeKey;
                case TrainerKey.Delete: return kb.deleteKey;
                case TrainerKey.End: return kb.endKey;
                case TrainerKey.LeftBracket: return kb.leftBracketKey;
                case TrainerKey.RightBracket: return kb.rightBracketKey;
                case TrainerKey.Escape: return kb.escapeKey;
                case TrainerKey.Grave: return kb.backquoteKey;
                case TrainerKey.Digit1: return kb.digit1Key;
                case TrainerKey.Digit2: return kb.digit2Key;
                case TrainerKey.Digit3: return kb.digit3Key;
                default: return null;
            }
        }

        private static UnityEngine.InputSystem.Controls.KeyControl Key(TrainerKey key)
        {
            try
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                return kb == null ? null : Control(kb, key);
            }
            catch { return null; }
        }

        private static bool SystemHeld(TrainerKey key)
        {
            var c = Key(key);
            if (c == null) return false;
            try { return c.isPressed; } catch { return false; }
        }

        private static bool SystemPressed(TrainerKey key)
        {
            var c = Key(key);
            if (c == null) return false;
            try { return c.wasPressedThisFrame; } catch { return false; }
        }
    }
}


