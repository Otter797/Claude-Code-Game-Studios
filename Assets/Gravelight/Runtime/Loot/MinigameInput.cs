using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravelight.Loot
{
    /// <summary>One frame of loot minigame input.</summary>
    public struct MinigameInputFrame
    {
        /// <summary>Mouse movement this frame, pixels.</summary>
        public Vector2 Pointer;
        /// <summary>LMB pressed this frame: confirm, crank, lift, probe.</summary>
        public bool Primary;
        /// <summary>Space pressed this frame: cut a wire.</summary>
        public bool Alternate;
        /// <summary>Number key 1-9 pressed this frame (0 = none).</summary>
        public int Number;
        /// <summary>Shift held: turn a ring backwards.</summary>
        public bool Shift;
        /// <summary>RMB or Esc: leave.</summary>
        public bool Cancel;
    }

    /// <summary>Source of minigame input, swappable for the scripted tour and tests.</summary>
    public interface IMinigameInput
    {
        /// <summary>Reads this frame's input.</summary>
        MinigameInputFrame Read();
    }

    /// <summary>Mouse and keyboard (with partial gamepad: right stick, RT, B).</summary>
    public sealed class MouseMinigameInput : IMinigameInput
    {
        /// <inheritdoc />
        public MinigameInputFrame Read()
        {
            var f = new MinigameInputFrame();
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (mouse != null)
            {
                f.Pointer = mouse.delta.ReadValue();
                f.Primary = mouse.leftButton.wasPressedThisFrame;
                f.Cancel = mouse.rightButton.wasPressedThisFrame;
            }
            if (kb != null)
            {
                f.Alternate = kb.spaceKey.wasPressedThisFrame;
                f.Shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                f.Cancel |= kb.escapeKey.wasPressedThisFrame;
                Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
                for (int i = 0; i < digits.Length; i++)
                    if (kb[digits[i]].wasPressedThisFrame) f.Number = i + 1;
            }
            if (pad != null)
            {
                f.Pointer += pad.rightStick.ReadValue() * 8f;
                f.Primary |= pad.rightTrigger.wasPressedThisFrame;
                f.Alternate |= pad.buttonNorth.wasPressedThisFrame;
                f.Cancel |= pad.buttonEast.wasPressedThisFrame;
            }
            return f;
        }
    }

    /// <summary>Minigame input set from code (tour, tests). Presses fire once.</summary>
    public sealed class ScriptedMinigameInput : IMinigameInput
    {
        public Vector2 Pointer;
        public bool Shift;
        private bool _primary;
        private bool _alternate;
        private bool _cancel;
        private int _number;

        public void PressPrimary() => _primary = true;
        public void PressAlternate() => _alternate = true;
        public void PressCancel() => _cancel = true;
        public void PressNumber(int n) => _number = n;

        /// <inheritdoc />
        public MinigameInputFrame Read()
        {
            var f = new MinigameInputFrame
            {
                Pointer = Pointer, Primary = _primary, Alternate = _alternate, Cancel = _cancel, Number = _number, Shift = Shift,
            };
            Pointer = Vector2.zero;
            _primary = _alternate = _cancel = false;
            _number = 0;
            return f;
        }
    }
}
