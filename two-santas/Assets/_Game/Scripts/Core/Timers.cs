namespace TwoSantas.Core
{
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
