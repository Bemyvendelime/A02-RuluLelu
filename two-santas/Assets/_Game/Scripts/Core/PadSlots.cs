using System;

namespace TwoSantas.Core
{
    public sealed class PadSlots
    {
        private int? red, green;

        public void Added(int deviceId)
        {
            if (red == deviceId || green == deviceId) return;
            if (red == null) red = deviceId;
            else if (green == null) green = deviceId;
        }

        public void Removed(int deviceId)
        {
            if (red == deviceId) red = null;
            if (green == deviceId) green = null;
        }

        public int? DeviceFor(SantaId id) => id switch
        {
            SantaId.Red => red,
            SantaId.Green => green,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }
}
