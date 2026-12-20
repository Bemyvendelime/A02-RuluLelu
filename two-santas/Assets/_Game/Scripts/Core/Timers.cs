namespace TwoSantas.Core
{
    public sealed class HungerTimer
    {
        public const int Full = 45;
        private double spent;
        private static int Rate(int mass) => mass == 0 ? 3 : mass == 1 ? 1 : 0;
        public float Remaining => System.Math.Max(0, Full - (float)spent);
        public float SecondsLeft(int mass) => mass < 2 ? Remaining / Rate(mass) : 0;

        // Dropping from 1 kg to 0 kg speeds up the same countdown.
        public bool Tick(int mass, float dt)
        {
            if (mass >= 2) Reset();
            else spent += (double)dt * Rate(mass);
            return Remaining <= 0;
        }

        public void Reset() => spent = 0;
    }

    public sealed class HoldTimer
    {
        private readonly float required;
        private double elapsed;

        public HoldTimer(float required) => this.required = required;

        public bool Tick(bool condition, float dt)
        {
            // 누적 오차가 물리 한 틱을 늦추지 않도록 비교할 때만 float로 반올림한다.
            elapsed = condition ? elapsed + dt : 0;
            return condition && (float)elapsed >= required;
        }
    }

    public sealed class HintTimer
    {
        private readonly float delay;
        private double elapsed;

        public HintTimer(float delay = 40f) => this.delay = delay;

        public void NotifyProgress() => elapsed = 0;

        public bool Tick(float dt)
        {
            elapsed += dt;
            return (float)elapsed >= delay;
        }
    }
}
