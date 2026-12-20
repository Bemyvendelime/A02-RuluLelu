using System;

namespace TwoSantas.Core
{
    public sealed class MassPool
    {
        public const int Total = 6;
        private int redMass;

        public event Action Changed;

        public MassPool(int red, int green) => Set(red, green);

        public BodyWeight Weight { get; private set; }
        public bool PunchTransfers { get; set; } = true;
        public void ResetWeight() => Weight = new BodyWeight();
        public static MassPool ForHouse(bool steal) => new MassPool(3,3) { Weight=new BodyWeight(), PunchTransfers=steal };
        public int Get(SantaId id) => Weight != null ? Weight.Tier(id) : id switch
        {
            SantaId.Red => redMass,
            SantaId.Green => Total - redMass,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        public bool TryPunch(SantaId attacker)
        {
            if(Weight!=null) return PunchTransfers && Weight.Steal(attacker);
            if (Get(attacker) == Total) return false;
            int red = redMass + (attacker == SantaId.Red ? 1 : -1);
            Set(red, Total - red);
            return true;
        }

        public bool TryShare(SantaId giver)
        {
            if(Weight!=null)return false;
            if (Get(giver) < 5) return false;
            int red = redMass + (giver == SantaId.Red ? -1 : 1);
            Set(red, Total - red);
            return true;
        }

        public void Set(int red, int green)
        {
            if (red < 0 || green < 0 || red != Total - green)
                throw new ArgumentException("Both masses must be nonnegative and sum to six.");

            if (redMass == red) return;
            redMass = red;
            Changed?.Invoke();
        }
    }
}
