using TwoSantas.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TwoSantas.Game
{
    public sealed class DeviceSantaInput : ISantaInput
    {
        private const float DeadZone = 0.2f;
        private readonly SantaId id;
        private readonly PadSlots slots;

        public DeviceSantaInput(SantaId id, PadSlots slots)
        {
            this.id = id;
            this.slots = slots;
        }

        public InputFrame Read()
        {
            InputFrame frame = default;
            var keys = Keyboard.current;
            if (keys != null)
            {
                bool red = id == SantaId.Red;
                frame.Move = red
                    ? new Vector2(Axis(keys.aKey, keys.dKey), Axis(keys.sKey, keys.wKey))
                    : new Vector2(Axis(keys.leftArrowKey, keys.rightArrowKey), Axis(keys.downArrowKey, keys.upArrowKey));
                frame.Jump = (red ? keys.spaceKey : keys.rightShiftKey).wasPressedThisFrame;
                frame.Punch = (red ? keys.fKey : keys.periodKey).wasPressedThisFrame;
                frame.Grab = (red ? keys.gKey : keys.slashKey).wasPressedThisFrame;
                frame.Share = (red ? keys.bKey : keys.commaKey).wasPressedThisFrame;
                if ((red ? keys.digit1Key : keys.numpad1Key).wasPressedThisFrame) frame.Gesture = 1;
                if ((red ? keys.digit2Key : keys.numpad2Key).wasPressedThisFrame) frame.Gesture = 2;
                if ((red ? keys.digit3Key : keys.numpad3Key).wasPressedThisFrame) frame.Gesture = 3;
                if ((red ? keys.digit4Key : keys.numpad4Key).wasPressedThisFrame) frame.Gesture = 4;
            }

            if (slots.DeviceFor(id) is int deviceId && InputSystem.GetDeviceById(deviceId) is Gamepad pad)
            {
                // 기본 데드존과 중복되지 않도록 스틱 원본 값에 한 번만 적용한다.
                Vector2 stick = pad.leftStick.ReadUnprocessedValue();
                float length = stick.magnitude;
                if (length > DeadZone)
                    frame.Move += stick / length * Mathf.InverseLerp(DeadZone, 1f, length);
                frame.Jump |= pad.buttonSouth.wasPressedThisFrame;
                frame.Punch |= pad.buttonWest.wasPressedThisFrame;
                frame.Grab |= pad.buttonEast.wasPressedThisFrame;
                frame.Share |= pad.buttonNorth.wasPressedThisFrame;
                if (pad.dpad.up.wasPressedThisFrame) frame.Gesture = 1;
                if (pad.dpad.right.wasPressedThisFrame) frame.Gesture = 2;
                if (pad.dpad.left.wasPressedThisFrame) frame.Gesture = 3;
                if (pad.dpad.down.wasPressedThisFrame) frame.Gesture = 4;
            }

            frame.Move = Vector2.ClampMagnitude(frame.Move, 1f);
            return frame;
        }

        private static int Axis(KeyControl negative, KeyControl positive) =>
            (positive.isPressed ? 1 : 0) - (negative.isPressed ? 1 : 0);
    }
}
