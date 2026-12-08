using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BBWitch
{
    public static class BBInput
    {
        public static Vector2 Move { get; private set; }
        public static Vector2 MouseLook { get; private set; }
        public static Vector2 StickLook { get; private set; }
        public static float Zoom { get; private set; }
        public static bool RunHeld { get; private set; }
        public static bool BlockHeld { get; private set; }
        public static bool AttackPressed { get; private set; }
        public static bool HeavyPressed { get; private set; }
        public static bool HeavyHeld { get; private set; }
        public static bool CastPressed { get; private set; }
        public static bool AreaPressed { get; private set; }
        public static bool DashPressed { get; private set; }

        public static bool ManageCursor;

        static int polledFrame = -1;

        public static bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public static void Poll()
        {
            if (polledFrame == Time.frameCount) return;
            polledFrame = Time.frameCount;
            Read();
            if (!ManageCursor) return;
            if (EscapePressed()) SetCursorLocked(false);
            else if (!CursorLocked && MouseClicked())
            {
                SetCursorLocked(true);
                AttackPressed = false;
                HeavyPressed = false;
                HeavyHeld = false;
            }
            if (CursorLocked) return;
            MouseLook = Vector2.zero;
            AttackPressed &= !MouseClicked();
            HeavyPressed &= !RightClicked();
            HeavyHeld &= !RightHeld();
        }

#if ENABLE_INPUT_SYSTEM
        static void Read()
        {
            var kb = Keyboard.current;
            var ms = Mouse.current;
            var gp = Gamepad.current;

            var move = Vector2.zero;
            if (kb != null)
            {
                move.x = Axis(kb.dKey.isPressed || kb.rightArrowKey.isPressed, kb.aKey.isPressed || kb.leftArrowKey.isPressed);
                move.y = Axis(kb.wKey.isPressed || kb.upArrowKey.isPressed, kb.sKey.isPressed || kb.downArrowKey.isPressed);
            }
            if (gp != null)
            {
                var stick = gp.leftStick.ReadValue();
                if (stick.sqrMagnitude > move.sqrMagnitude) move = stick;
            }
            Move = Vector2.ClampMagnitude(move, 1f);

            MouseLook = ms != null ? ms.delta.ReadValue() : Vector2.zero;
            StickLook = gp != null ? gp.rightStick.ReadValue() : Vector2.zero;
            Zoom = (ms != null ? ms.scroll.ReadValue().y / 120f : 0f) +
                   (gp != null ? Axis(gp.dpad.down.isPressed, gp.dpad.up.isPressed) * Time.deltaTime * 4f : 0f);

            RunHeld = (kb != null && kb.leftShiftKey.isPressed) || (gp != null && gp.leftShoulder.isPressed);
            BlockHeld = (kb != null && kb.fKey.isPressed) || (gp != null && gp.leftTrigger.ReadValue() > 0.4f);
            AttackPressed = (ms != null && ms.leftButton.wasPressedThisFrame) || (gp != null && gp.buttonWest.wasPressedThisFrame);
            HeavyPressed = (ms != null && ms.rightButton.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame);
            HeavyHeld = (ms != null && ms.rightButton.isPressed) || (gp != null && gp.buttonNorth.isPressed);
            CastPressed = (kb != null && kb.qKey.wasPressedThisFrame) || (gp != null && gp.rightShoulder.wasPressedThisFrame);
            AreaPressed = (kb != null && kb.eKey.wasPressedThisFrame) || (gp != null && gp.rightTrigger.wasPressedThisFrame);
            DashPressed = (kb != null && kb.cKey.wasPressedThisFrame) || (gp != null && gp.buttonEast.wasPressedThisFrame);
        }

        static bool EscapePressed() => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        static bool MouseClicked() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        static bool RightClicked() => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        static bool RightHeld() => Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
        static void Read()
        {
            var move = new Vector2(
                Axis(Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow), Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)),
                Axis(Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow), Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)));
            var stick = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (stick.sqrMagnitude > move.sqrMagnitude) move = stick;
            Move = Vector2.ClampMagnitude(move, 1f);

            MouseLook = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
            StickLook = Vector2.zero;
            Zoom = Input.mouseScrollDelta.y;

            RunHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.JoystickButton4);
            BlockHeld = Input.GetKey(KeyCode.F);
            AttackPressed = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.JoystickButton2);
            HeavyPressed = Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.JoystickButton3);
            HeavyHeld = Input.GetMouseButton(1) || Input.GetKey(KeyCode.JoystickButton3);
            CastPressed = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton5);
            AreaPressed = Input.GetKeyDown(KeyCode.E);
            DashPressed = Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.JoystickButton1);
        }

        static bool EscapePressed() => Input.GetKeyDown(KeyCode.Escape);
        static bool MouseClicked() => Input.GetMouseButtonDown(0);
        static bool RightClicked() => Input.GetMouseButtonDown(1);
        static bool RightHeld() => Input.GetMouseButton(1);
#endif

        static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
