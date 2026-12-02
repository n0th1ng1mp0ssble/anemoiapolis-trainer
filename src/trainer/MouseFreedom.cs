using System;
using UnityEngine;

namespace AnemoiaTrainer
{
    /// <summary>
    /// Releases the mouse from the game while the menu is open.
    ///
    /// The game locks and hides the cursor for its first-person camera. Releasing
    /// it means: unlock the cursor, make it visible, and stop the game from
    /// re-locking it every frame (its controller is suspended while the menu is
    /// open, which is what makes the cursor stay free).
    /// </summary>
    internal static class MouseFreedom
    {
        private static bool _released;
        private static CursorLockMode _savedLock;
        private static bool _savedVisible;

        public static bool Released { get { return _released; } }

        public static void Release()
        {
            if (_released) return;
            _savedLock = Cursor.lockState;
            _savedVisible = Cursor.visible;
            _released = true;
            Apply();
        }

        public static void Restore()
        {
            if (!_released) return;
            _released = false;
            Cursor.lockState = _savedLock;
            Cursor.visible = _savedVisible;
        }

        /// <summary>Re-asserted every frame because the game keeps re-locking.</summary>
        public static void Tick()
        {
            if (!_released) return;
            Apply();
        }

        private static void Apply()
        {
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }
    }
}
