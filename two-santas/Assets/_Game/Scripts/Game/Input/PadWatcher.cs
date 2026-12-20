using TwoSantas.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TwoSantas.Game
{
    public sealed class PadWatcher : MonoBehaviour
    {
        public PadSlots Slots { get; } = new PadSlots();

        private void OnEnable()
        {
            InputSystem.onDeviceChange += DeviceChanged;
            foreach (var pad in Gamepad.all)
                if (pad.enabled) Slots.Added(pad.deviceId);
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= DeviceChanged;
            if (Slots.DeviceFor(SantaId.Red) is int red) Slots.Removed(red);
            if (Slots.DeviceFor(SantaId.Green) is int green) Slots.Removed(green);
        }

        private void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad)) return;
            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Reconnected:
                case InputDeviceChange.Enabled:
                    if (device.enabled) Slots.Added(device.deviceId);
                    break;
                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                case InputDeviceChange.Disabled:
                    Slots.Removed(device.deviceId);
                    break;
            }
        }
    }
}
