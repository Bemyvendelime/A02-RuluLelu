using System;
using System.Collections.Generic;

namespace TwoSantas.Core
{
    // 체형 단계와 실제 kg을 분리한다. 공이 날아가는 동안에는 대사하지 않는다.
    public sealed class BodyWeight
    {
        public const float StartKg = 100, FoodKg = 20, ThrowKg = 20;
        readonly float[] bodies = {StartKg, StartKg};
        readonly Dictionary<int, (SantaId owner, float kg)> loose = new Dictionary<int, (SantaId,float)>();
        int serial;
        public float this[SantaId id] => bodies[(int)id];
        public int Tier(SantaId id)
        {
            float kg = this[id];
            return kg <= 0 ? 0 : kg <= 40 ? 1 : kg <= 80 ? 2 : kg <= 100 ? 3 : kg <= 130 ? 4 : kg <= 155 ? 5 : 6;
        }
        public void Burn(float amount)
        {
            for(int i=0;i<2;i++) bodies[i]=Math.Max(0,bodies[i]-Math.Max(0,amount));
        }
        public void Eat(SantaId id) => bodies[(int)id]+=FoodKg;
        public int Release(SantaId owner)
        {
            float kg=Math.Min(ThrowKg,this[owner]);
            if(kg<=0)return 0;
            bodies[(int)owner]-=kg;
            loose.Add(++serial,(owner,kg));
            return serial;
        }
        public bool Collect(int number,SantaId? receiver=null)
        {
            if(!loose.TryGetValue(number,out var ball))return false;
            loose.Remove(number);
            bodies[(int)(receiver??ball.owner)]+=ball.kg;
            return true;
        }
        public bool Steal(SantaId attacker)
        {
            int key=Release(attacker==SantaId.Red?SantaId.Green:SantaId.Red);
            return Collect(key,attacker);
        }
    }
}
