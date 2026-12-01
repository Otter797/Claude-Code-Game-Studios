using Gravelight.Config;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravelight.Player
{
    /// <summary>One frame of fighter input, already converted to look degrees.</summary>
    public struct FighterInputFrame
    {
        /// <summary>x = strafe, y = forward, each -1..1.</summary>
        public Vector2 Move;
        /// <summary>x = yaw degrees, y = pitch degrees (up positive) to apply this frame.</summary>
        public Vector2 LookDegrees;
        public bool SprintHeld;
        public bool CrouchHeld;
        public bool DodgePressed;
        public bool BlockHeld;
        public bool AttackPressed;
        /// <summary>LMB held (drawing a bow).</summary>
        public bool AttackHeld;
        public bool RestartPressed;
        public bool SpawnBanditPressed;
        public bool ScreenshotPressed;
        /// <summary>F (gamepad west) pressed this frame: open, pick, use.</summary>
        public bool InteractPressed;
        /// <summary>F (gamepad west) held: channelled actions such as extracting.</summary>
        public bool InteractHeld;
        /// <summary>Q (gamepad left shoulder): first skill slot.</summary>
        public bool SkillQPressed;
        /// <summary>E (gamepad right shoulder): second skill slot.</summary>
        public bool SkillEPressed;
    }

    /// <summary>Source of fighter input. Swappable so tests and the demo can drive the fighter.</summary>
    public interface IFighterInput
    {
        /// <summary>Reads input for this frame. One-shot presses are consumed by the read.</summary>
        FighterInputFrame Read(float deltaTime);
    }

    /// <summary>
    /// Keyboard and mouse (with partial gamepad) through the Input System package.
    /// WASD move, mouse look, Shift sprint, Ctrl/C crouch, Space dodge, RMB block, LMB attack,
    /// F interact, Q and E skills.
    /// Debug: R restart, B spawn a bandit, F12 screenshot.
    /// </summary>
    public sealed class KeyboardMouseInput : IFighterInput
    {
        private readonly FighterConfig _config;

        /// <summary>Creates the reader with look sensitivities from <paramref name="config"/>.</summary>
        public KeyboardMouseInput(FighterConfig config) => _config = config;

        /// <inheritdoc />
        public FighterInputFrame Read(float deltaTime)
        {
            var frame = new FighterInputFrame();
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;

            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                frame.Move = new Vector2(x, y);
                frame.SprintHeld = kb.leftShiftKey.isPressed;
                frame.CrouchHeld = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
                frame.DodgePressed = kb.spaceKey.wasPressedThisFrame;
                frame.RestartPressed = kb.rKey.wasPressedThisFrame;
                frame.SpawnBanditPressed = kb.bKey.wasPressedThisFrame;
                frame.ScreenshotPressed = kb.f12Key.wasPressedThisFrame;
                frame.InteractPressed = kb.fKey.wasPressedThisFrame;
                frame.InteractHeld = kb.fKey.isPressed;
                frame.SkillQPressed = kb.qKey.wasPressedThisFrame;
                frame.SkillEPressed = kb.eKey.wasPressedThisFrame;
            }

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                frame.LookDegrees = mouse.delta.ReadValue() * _config.MouseSensitivity;
                frame.BlockHeld = mouse.rightButton.isPressed;
                frame.AttackPressed = mouse.leftButton.wasPressedThisFrame;
                frame.AttackHeld = mouse.leftButton.isPressed;
            }

            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > frame.Move.sqrMagnitude) frame.Move = stick;
                frame.LookDegrees += pad.rightStick.ReadValue() * (_config.GamepadLookSpeed * deltaTime);
                frame.SprintHeld |= pad.leftStickButton.isPressed;
                frame.CrouchHeld |= pad.rightStickButton.isPressed;
                frame.DodgePressed |= pad.buttonEast.wasPressedThisFrame;
                frame.BlockHeld |= pad.leftTrigger.isPressed;
                frame.AttackPressed |= pad.rightTrigger.wasPressedThisFrame;
                frame.AttackHeld |= pad.rightTrigger.isPressed;
                frame.InteractPressed |= pad.buttonWest.wasPressedThisFrame;
                frame.InteractHeld |= pad.buttonWest.isPressed;
                frame.SkillQPressed |= pad.leftShoulder.wasPressedThisFrame;
                frame.SkillEPressed |= pad.rightShoulder.wasPressedThisFrame;
            }

            frame.Move = Vector2.ClampMagnitude(frame.Move, 1f);
            return frame;
        }
    }

    /// <summary>
    /// Input set from code (demo fight, PlayMode tests). Held values persist;
    /// presses fire once on the next <see cref="Read"/>.
    /// </summary>
    public sealed class ScriptedFighterInput : IFighterInput
    {
        public Vector2 Move;
        public Vector2 LookDegrees;
        public bool SprintHeld;
        public bool CrouchHeld;
        public bool BlockHeld;
        public bool InteractHeld;
        /// <summary>Holds the attack button (draws a bow).</summary>
        public bool AttackHeld;
        private bool _dodge;
        private bool _attack;
        private bool _interact;
        private bool _skillQ;
        private bool _skillE;

        /// <summary>Queues an interact press for the next frame.</summary>
        public void PressInteract() => _interact = true;

        /// <summary>Queues a skill press for the next frame (0 = Q, 1 = E).</summary>
        public void PressSkill(int slot)
        {
            if (slot == 0) _skillQ = true;
            else _skillE = true;
        }

        /// <summary>Queues a dodge for the next frame.</summary>
        public void PressDodge() => _dodge = true;

        /// <summary>Queues an attack for the next frame.</summary>
        public void PressAttack() => _attack = true;

        /// <inheritdoc />
        public FighterInputFrame Read(float deltaTime)
        {
            var frame = new FighterInputFrame
            {
                Move = Vector2.ClampMagnitude(Move, 1f),
                LookDegrees = LookDegrees,
                SprintHeld = SprintHeld,
                CrouchHeld = CrouchHeld,
                BlockHeld = BlockHeld,
                DodgePressed = _dodge,
                AttackPressed = _attack,
                InteractPressed = _interact,
                InteractHeld = InteractHeld || _interact,
                AttackHeld = AttackHeld || _attack,
                SkillQPressed = _skillQ,
                SkillEPressed = _skillE,
            };
            _skillQ = false;
            _skillE = false;
            _dodge = false;
            _attack = false;
            _interact = false;
            LookDegrees = Vector2.zero;
            return frame;
        }
    }
}
