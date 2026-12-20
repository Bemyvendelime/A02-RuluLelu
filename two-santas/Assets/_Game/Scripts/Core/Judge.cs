namespace TwoSantas.Core
{
    public static class Judge
    {
        public static bool ScaleOk(int sum) => sum == 4 || sum == 5;
        public static bool PadPressed(int mass) => mass == MassPool.Total;
        public static bool FitsNeck(int mass) => mass <= 3;
    }
}
