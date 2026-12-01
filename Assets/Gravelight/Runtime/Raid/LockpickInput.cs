using Gravelight.Config;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravelight.Raid
{
    /// <summary>One frame of lockpicking input.</summary>
    public struct LockpickInputFrame
    {
        /// <summary>Degrees to move the pick this frame.</summary>
        public float PickDelta;
        /// <summary>Turning the cylinder.</summary>
        public bool TensionHeld;
        /// <summary>Leave the lock.</summary>
        public bool CancelPressed;
    }

    /// <summary>Source of lockpicking input, swappable for the scripted demo.</summary>
    public interface ILockpickInput
    {
        /// <summary>Reads this frame's input.</summary>
        LockpickInputFrame Read(float deltaTime, LockpickConfig config);
    }

    /// <summary>Mouse moves the pick; hold D, A or LMB to turn the lock; RMB / Esc / F to stop. Gamepad: left stick, RT, B.</summary>
    public sealed class MouseLockpickInput : ILockpickInput
    {
        /// <inheritdoc />
        public LockpickInputFrame Read(float deltaTime, LockpickConfig config)
        {
            var frame = new LockpickInputFrame();
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            if (mouse != null)
            {
                frame.PickDelta = mouse.delta.ReadValue().x * config.MouseDegreesPerPixel;
                frame.TensionHeld = mouse.leftButton.isPressed;
                frame.CancelPressed = mouse.rightButton.wasPressedThisFrame;
            }
            if (kb != null)
            {
                frame.CancelPressed |= kb.escapeKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame;
                // Skyrim: hold D (or A) to turn the lock.
                frame.TensionHeld |= kb.dKey.isPressed || kb.aKey.isPressed;
            }
            if (pad != null)
            {
                frame.PickDelta += pad.leftStick.ReadValue().x * config.StickDegreesPerSecond * deltaTime;
                frame.TensionHeld |= pad.rightTrigger.isPressed;
                frame.CancelPressed |= pad.buttonEast.wasPressedThisFrame;
            }
            return frame;
        }
    }

    /// <summary>Lockpicking input set from code (demo, tests). Moves the pick toward <see cref="TargetAngle"/>.</summary>
    public sealed class ScriptedLockpickInput : ILockpickInput
    {
        /// <summary>Angle the pick moves toward, or null to leave it.</summary>
        public float? TargetAngle;
        /// <summary>Current pick angle, kept up to date by the minigame.</summary>
        public float CurrentAngle;
        /// <summary>Pick degrees per second.</summary>
        public float Speed = 120f;
        public bool TensionHeld;
        private bool _cancel;

        /// <summary>Queues a cancel for the next frame.</summary>
        public void PressCancel() => _cancel = true;

        /// <inheritdoc />
        public LockpickInputFrame Read(float deltaTime, LockpickConfig config)
        {
            float delta = 0f;
            if (TargetAngle.HasValue)
                delta = Mathf.MoveTowards(CurrentAngle, TargetAngle.Value, Speed * deltaTime) - CurrentAngle;
            var frame = new LockpickInputFrame { PickDelta = delta, TensionHeld = TensionHeld, CancelPressed = _cancel };
            _cancel = false;
            return frame;
        }
    }
}
