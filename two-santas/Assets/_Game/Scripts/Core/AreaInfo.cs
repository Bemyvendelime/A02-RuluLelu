using System;

namespace TwoSantas.Core
{
    public static class AreaInfo
    {
        public static (int red, int green) StartMasses(AreaId area) => area switch
        {
            AreaId.Basement => (3, 3),
            AreaId.KitchenFront => (4, 2),
            AreaId.KitchenBack => (6, 0),
            AreaId.Chimney => (0, 6),
            _ => throw new ArgumentOutOfRangeException(nameof(area))
        };

        public static AreaId? Next(AreaId area) => area switch
        {
            AreaId.Basement => AreaId.KitchenFront,
            AreaId.KitchenFront => AreaId.KitchenBack,
            AreaId.KitchenBack => AreaId.Chimney,
            AreaId.Chimney => null,
            _ => throw new ArgumentOutOfRangeException(nameof(area))
        };
    }
}
