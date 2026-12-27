using IronReliquary.Core;
using UnityEngine;
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Desktop Windows/Linux mouse+keyboard input driver implementing IMechInputSource.
    /// Automatically uses Unity 6 Input System when enabled and falls back cleanly to legacy Input
    /// so controls work regardless of Active Input Handling project settings.
    /// </summary>
    public sealed class PlayerInputDriver : MonoBehaviour, IMechInputSource
    {
        private MechCameraRig _cameraRig;
        private MatchManager7v7 _matchManager;

        private float _lastLeftTapTime = -10f;
        private float _lastRightTapTime = -10f;
        private const float DoubleTapWindow = 0.25f;

        public void Initialize(MechCameraRig cameraRig, MatchManager7v7 matchManager)
        {
            _cameraRig = cameraRig;
            _matchManager = matchManager;
        }

        private void Update()
        {
            if (_matchManager == null)
                return;

            if (WasEscapePressed())
            {
                _matchManager.TogglePause();
            }

            if (WasKey1Pressed()) _matchManager.SelectPlayerChassis(MechArchetypeId.Jackal);
            if (WasKey2Pressed()) _matchManager.SelectPlayerChassis(MechArchetypeId.Paladin);
            if (WasKey3Pressed()) _matchManager.SelectPlayerChassis(MechArchetypeId.Cathedral);

            if (!_matchManager.IsPausedOrMenu && _cameraRig != null)
            {
                Vector2 lookDelta = ReadMouseDelta();
                _cameraRig.AddLookDelta(lookDelta);
            }
        }

        public bool IsScoreboardHeld()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tabKey.isPressed;
#else
            return Input.GetKey(KeyCode.Tab);
#endif
        }

        public MechCommandFrame SampleCommand(float dt)
        {
            MechCommandFrame cmd = new MechCommandFrame();
            if (_cameraRig == null)
                return cmd;

            Vector2 move = ReadMoveVector();
            bool shiftDown = ReadShiftPressedThisFrame();
            bool shiftHeld = ReadShiftHeld();
            bool doubleTapDash = false;
            Vector2 doubleTapDir = Vector2.zero;

            if (ReadKeyAPressedThisFrame())
            {
                if (Time.time - _lastLeftTapTime <= DoubleTapWindow)
                {
                    doubleTapDash = true;
                    doubleTapDir = Vector2.left;
                }
                _lastLeftTapTime = Time.time;
            }
            if (ReadKeyDPressedThisFrame())
            {
                if (Time.time - _lastRightTapTime <= DoubleTapWindow)
                {
                    doubleTapDash = true;
                    doubleTapDir = Vector2.right;
                }
                _lastRightTapTime = Time.time;
            }

            bool wantsDash = doubleTapDash || (shiftDown && (Mathf.Abs(move.x) > 0.1f || move.y < -0.1f));
            Vector2 dashDir = doubleTapDash ? doubleTapDir : move;

            cmd.MoveInput = move;
            cmd.DesiredCameraYaw = _cameraRig.Yaw;
            cmd.WorldAimPoint = _cameraRig.ConvergedAimPoint;
            cmd.WantsBoost = shiftHeld && move.y > 0.1f && Mathf.Abs(move.x) < 0.75f;
            cmd.WantsDash = wantsDash;
            cmd.DashDirection = dashDir;
            cmd.WantsHover = ReadSpaceHeld();
            cmd.FireLeftArm = ReadLeftMouseHeld();
            cmd.FireRightArm = ReadRightMouseHeld();
            cmd.FireCarapace = ReadKeyQPressed();
            cmd.TriggerAbility = ReadKeyEPressed();
            cmd.WantsManualVent = ReadKeyRHeld();

            return cmd;
        }

        private static Vector2 ReadMoveVector()
        {
            float x = 0f;
            float y = 0f;
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed) x += 1f;
                if (kb.sKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed) y += 1f;
            }
#else
            if (Input.GetKey(KeyCode.A)) x -= 1f;
            if (Input.GetKey(KeyCode.D)) x += 1f;
            if (Input.GetKey(KeyCode.S)) y -= 1f;
            if (Input.GetKey(KeyCode.W)) y += 1f;
#endif
            return new Vector2(x, y);
        }

        private static Vector2 ReadMouseDelta()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
            return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 14f;
#endif
        }

        private static bool ReadShiftHeld()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
#else
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
        }

        private static bool ReadShiftPressedThisFrame()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
#endif
        }

        private static bool ReadKeyAPressedThisFrame()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.aKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.A);
#endif
        }

        private static bool ReadKeyDPressedThisFrame()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.dKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.D);
#endif
        }

        private static bool ReadSpaceHeld()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
#else
            return Input.GetKey(KeyCode.Space);
#endif
        }

        private static bool ReadLeftMouseHeld()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }

        private static bool ReadRightMouseHeld()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }

        private static bool ReadKeyQPressed()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Q);
#endif
        }

        private static bool ReadKeyEPressed()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        private static bool ReadKeyRHeld()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.rKey.isPressed;
#else
            return Input.GetKey(KeyCode.R);
#endif
        }

        private static bool WasEscapePressed()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private static bool WasKey1Pressed()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.digit1Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Alpha1);
#endif
        }

        private static bool WasKey2Pressed()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.digit2Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Alpha2);
#endif
        }

        private static bool WasKey3Pressed()
        {
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.digit3Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Alpha3);
#endif
        }
    }
}
