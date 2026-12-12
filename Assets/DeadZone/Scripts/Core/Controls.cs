using UnityEngine;
using UnityEngine.InputSystem;

namespace DeadZone
{
    // Pembacaan keyboard + mouse lewat Input System (GDD 11). Rebinding di luar scope.
    public static class Controls
    {
        static Keyboard K => Keyboard.current;
        static Mouse M => Mouse.current;

        public static Vector2 MousePos() => M != null ? M.position.ReadValue() : Vector2.zero;

        public static Vector2 Move()
        {
            if (K == null) return Vector2.zero;
            var v = new Vector2((K.dKey.isPressed ? 1 : 0) - (K.aKey.isPressed ? 1 : 0), (K.wKey.isPressed ? 1 : 0) - (K.sKey.isPressed ? 1 : 0));
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        public static bool FireHeld => M != null && M.leftButton.isPressed;
        public static bool FirePressed => M != null && M.leftButton.wasPressedThisFrame;
        public static bool Grenade => (M != null && M.rightButton.wasPressedThisFrame) || (K != null && K.gKey.wasPressedThisFrame);
        public static bool Reload => K != null && K.rKey.wasPressedThisFrame;
        public static bool Interact => K != null && K.eKey.wasPressedThisFrame;
        public static bool Sprint => K != null && (K.leftShiftKey.isPressed || K.rightShiftKey.isPressed);
        public static bool Pause => K != null && K.escapeKey.wasPressedThisFrame;
        public static bool SpaceHeld => K != null && K.spaceKey.isPressed; // tahan spasi (lewati cutscene)
        public static bool Confirm => K != null && (K.spaceKey.wasPressedThisFrame || K.enterKey.wasPressedThisFrame);
        public static float Scroll => M != null ? M.scroll.ReadValue().y : 0f;

        public static int WeaponKey()
        {
            if (K == null) return -1;
            if (K.digit1Key.wasPressedThisFrame) return 0;
            if (K.digit2Key.wasPressedThisFrame) return 1;
            if (K.digit3Key.wasPressedThisFrame) return 2;
            if (K.digit4Key.wasPressedThisFrame) return 3;
            if (K.digit5Key.wasPressedThisFrame) return 4;
            if (K.digit6Key.wasPressedThisFrame) return 5;
            if (K.digit7Key.wasPressedThisFrame) return 6;
            return -1;
        }

        public static bool Inventory => K != null && K.tabKey.wasPressedThisFrame;
        public static bool NextWeapon => K != null && K.qKey.wasPressedThisFrame;
        public static bool NightVision => K != null && K.nKey.wasPressedThisFrame;
        public static bool Flashlight => K != null && K.fKey.wasPressedThisFrame;
        public static bool Map => K != null && K.mKey.wasPressedThisFrame;
        public static bool ToggleView => K != null && K.vKey.wasPressedThisFrame;
    }
}
