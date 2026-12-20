using System;
using System.Collections.Generic;

namespace TwoSantas.Core
{
    public sealed class MassPool
    {
        public const int Total = 6; // The original physics lab uses six fixed units.
        public const float MaximumKg = 160f;
        public const float StartKg = 100f;
        public const float PunchKg = 15f, ShareKg = 10f, ThrowKg = 20f;
        public const double IdleRate = .25, MovingRate = 1.4;
        public const float HeatRate = .5f;
        // City weight includes the recoverable loss, but excludes mass in flight.
        private readonly double[] weights = new double[2];
        private readonly double[] heatLoss = new double[2];
        private readonly List<ThrownMass> pending = new List<ThrownMass>();

        public sealed class ThrownMass
        {
            public SantaId Sender { get; }
            internal double Amount { get; }
            public float Kg => (float)Amount;

            internal ThrownMass(SantaId sender, double amount)
            {
                Sender = sender;
                Amount = amount;
            }
        }
        public bool IsSurvival { get; }
        public bool IsCity { get; }
        public event Action Changed;

        public MassPool(int red, int green) => Set(red, green);

        private MassPool(bool city)
        {
            IsSurvival = true;
            IsCity = city;
            Restore(StartKg, StartKg);
        }

        public static MassPool Survival() => new MassPool(false);
        public static MassPool City() => new MassPool(true);

        private static int Index(SantaId id) => id switch
        {
            SantaId.Red => 0,
            SantaId.Green => 1,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        private double Live(int i) => weights[i] - heatLoss[i];
        public float Kg(SantaId id) => (float)Live(Index(id));
        public float HeatLoss(SantaId id) => (float)heatLoss[Index(id)];

        public float PendingKg(SantaId sender)
        {
            double kg = 0;
            foreach (var ball in pending)
                if (ball.Sender == sender) kg += ball.Amount;
            return (float)kg;
        }

        // Every outstanding ball could come to this Santa, either as a catch or a refund.
        // Reserve space for both cases and for cooling off before allowing more weight in.
        private double FreeSpace(int i)
        {
            double room = MaximumKg - weights[i];
            foreach (var ball in pending) room -= ball.Amount;
            return Math.Max(0, room);
        }

        public float Capacity(SantaId id) => IsSurvival ? (float)FreeSpace(Index(id)) : 0;

        // Get selects an existing motor and collider profile. Only Kg represents live health.
        public int Get(SantaId id)
        {
            float kg = Kg(id);
            if (!IsSurvival) return (int)kg;
            if (kg <= 0) return 0;
            if (IsCity)
            {
                if (kg <= 80) return 2;
                if (kg < 110) return 3;
                if (kg <= 130) return 4;
                return kg <= 155 ? 5 : 6;
            }
            if (kg <= 45) return 1;
            if (kg <= 75) return 2;
            if (kg < 110) return 3;
            if (kg < 125) return 4;
            return kg < 145 ? 5 : 6;
        }

        public void Drain(SantaId id, bool moving, float dt)
        {
            int i = Index(id);
            if (!IsSurvival || IsCity || weights[i] <= 0 || !(dt > 0)) return;
            double rate = moving ? MovingRate : IdleRate;
            double remaining = weights[i] - rate * dt;
            // Float frame intervals can leave a few milligrams at the expected deadline.
            weights[i] = remaining < .00001 ? 0 : remaining;
            Changed?.Invoke();
        }

        public void Heat(SantaId id, float dt)
        {
            int i = Index(id);
            if (!IsCity || Live(i) <= 0 || !(dt > 0)) return;
            heatLoss[i] += (double)HeatRate * dt;
            if (Live(i) < .00001) heatLoss[i] = weights[i];
            Changed?.Invoke();
        }

        public void Cool(SantaId id)
        {
            int i = Index(id);
            if (!IsCity || Live(i) <= 0 || heatLoss[i] == 0) return;
            heatLoss[i] = 0;
            Changed?.Invoke();
        }

        public float Eat(SantaId id, float amount)
        {
            int i = Index(id);
            if (!IsSurvival || Live(i) <= 0 || !(amount > 0)) return 0;
            double gain = Math.Min(amount, FreeSpace(i));
            if (gain <= 0) return 0;
            weights[i] += gain;
            Changed?.Invoke();
            return (float)gain;
        }

        public bool TryPunch(SantaId attacker) => Transfer(1 - Index(attacker), true);

        public bool TryShare(SantaId giver) => !IsCity && Transfer(Index(giver), false);

        // The parcel owns this mass until a catch or refund. A throw never directly feeds the partner.
        public bool TryThrow(SantaId giver, bool confirmed, out ThrownMass ball, float maxThrowKg = ThrowKg)
        {
            ball = null;
            int from = Index(giver);
            double available = Live(from);
            if (!IsCity || available <= 1 || Live(1 - from) <= 0 || !(maxThrowKg > 0)) return false;
            double requested = Math.Min(Math.Min(ThrowKg, maxThrowKg), FreeSpace(1 - from));
            if (requested <= 0 || (!confirmed && requested >= available)) return false;
            ball = new ThrownMass(giver, Math.Min(requested, available - 1));
            pending.Add(ball);
            weights[from] -= ball.Amount;
            Changed?.Invoke();
            return true;
        }

        public bool ResolveThrow(ThrownMass ball, bool caught)
        {
            if (!IsCity || Live(0) <= 0 || Live(1) <= 0 || !pending.Remove(ball)) return false;
            int sender = Index(ball.Sender);
            weights[caught ? 1 - sender : sender] += ball.Amount;
            Changed?.Invoke();
            return true;
        }

        private bool Transfer(int from, bool punch)
        {
            int to = 1 - from;
            double amount = 1;
            if (IsSurvival)
            {
                if (Live(from) <= 0 || Live(to) <= 0) return false;
                // Only the legacy survival course permits stealing past the attacker's cap.
                amount = punch ? Math.Min(PunchKg, Live(from))
                    : Math.Min(ShareKg, Math.Min(weights[from] - 1, MaximumKg - weights[to]));
                if (IsCity) amount = Math.Min(amount, FreeSpace(to));
                if (amount <= 0) return false;
            }
            else if (weights[from] < (punch ? 1 : 5)) return false;

            weights[from] = amount >= Live(from) ? heatLoss[from] : weights[from] - amount;
            weights[to] = Math.Min(MaximumKg, weights[to] + amount);
            Changed?.Invoke();
            return true;
        }

        public void Restore(float redKg, float greenKg)
        {
            if (!IsSurvival) throw new InvalidOperationException("Use Set for the physics lab.");
            if (!(redKg >= 0 && redKg <= MaximumKg && greenKg >= 0 && greenKg <= MaximumKg))
                throw new ArgumentException("Checkpoint weights must be in range.");
            Assign(redKg, greenKg);
        }

        public void Set(int red, int green)
        {
            if (IsSurvival) throw new InvalidOperationException("Use Restore for survival weights.");
            if (red < 0 || green < 0 || red != Total - green)
                throw new ArgumentException("Both masses must be nonnegative and sum to six.");
            Assign(red, green);
        }

        private void Assign(double red, double green)
        {
            if (weights[0] == red && weights[1] == green &&
                heatLoss[0] == 0 && heatLoss[1] == 0 && pending.Count == 0) return;
            heatLoss[0] = heatLoss[1] = 0;
            pending.Clear();
            weights[0] = red;
            weights[1] = green;
            Changed?.Invoke();
        }
    }
}
