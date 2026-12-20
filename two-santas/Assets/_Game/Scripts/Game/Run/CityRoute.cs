using UnityEngine;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // Metres in the transformed vendor scene. The park runs east from the crossing,
    // the escape road turns north-west, and the bridge centreline is x + z = 54.72.
    internal static class CityRoute
    {
        // Return via the diagonal coastal road, then the avenue west of the park.
        internal static readonly V[] HomeRoute={
            new V(0,0,54.72f),new V(0,0,31.4f),new V(0,0,10.8f),new V(-.8f,0,3.53f)
        };
        internal static readonly V Crossing = new V(-1.9f,0,6.8f);
        internal static readonly V Switch = new V(6.42f,.02f,6.8f);
        internal static readonly V Gate = new V(9.79f,.11f,6.8f);
        internal static readonly V Fountain = new V(30.98f,2.41f,16.8f);
        internal static readonly V Burrow=new V(24.62f,.01f,16.8f);
        internal const float BurrowX=1.21f,BurrowZ=1.56f;
        internal static bool OverOpening(V p)=>Mathf.Abs(p.x-Burrow.x)<BurrowX&&Mathf.Abs(p.z-Burrow.z)<BurrowZ;

        // The capsule's rounded foot would otherwise turn the sharp lip into a ramp.
        // Only constrain outward motion until the soles have actually cleared the paving.
        internal static V InsidePit(V feet,float radius,V velocity)
        {
            float Limit(float offset,float extent,float speed)
            {
                float gap=extent-radius-Mathf.Sign(speed)*offset;
                return Mathf.Sign(speed)*Mathf.Min(Mathf.Abs(speed),Mathf.Max(0,gap)/Time.fixedDeltaTime);
            }
            V d=feet-Burrow;
            velocity.x=Limit(d.x,BurrowX,velocity.x);
            velocity.z=Limit(d.z,BurrowZ,velocity.z);
            return velocity;
        }
        internal static readonly V Phone = new V(6.06f,4.13f,64.04f);
        internal static readonly V Arm = new V(-43.7f,0,98.42f);
        internal static readonly V Arch = new V(-83.7f,7.66f,138.42f);
        internal static readonly V Wall = new V(-60.2f,1.12f,114.92f);
        internal static readonly V Forward = new V(-1,0,1).normalized;
        internal static readonly V Downhill = -Forward;
        internal static readonly V Across = new V(1,0,1).normalized;
        internal static readonly V Breach=Arch+Forward*6;
        internal static readonly V Shade=Breach-Forward*15.8f;
        internal static readonly V Crest=Breach+Forward*13;
        // Only the final detent clears the light capsule's 70 cm diameter.
        internal const float FirstGap=.48f, SecondGap=.60f, Gap=.82f;
        internal const float Threshold = 110f, Impact = 7.5f;

        // The two weigh pads face along the road, five metres before the lifting arm.
        internal static readonly V WeighIn = Arm-Forward*5.4f;
        internal static V Pad(int lane)=>WeighIn+Across*(lane==0?-1.36f:1.36f);
        internal const int LightLoad=80, CargoTarget=150, CookieKg=5;
        internal const int GateStage=2, FountainStage=3, PitStage=4, RelayStage=5, PhoneStage=6;
        internal const int Inspection=7, HotBridge=8, SeesawStage=9, Descent=10;
        internal static readonly V Rock=new V(23.64f,.98f,6.05f);
        internal static readonly V BenchLeft=new V(26.69f,.82f,12.65f);
        internal static readonly V BenchRight=new V(26.66f,.82f,21.66f);
        internal static readonly V NorthExit=new V(32.13f,.02f,45.2f);
        internal static readonly V HoistBase=new V(33.3f,.02f,61.38f);
        internal static readonly V HighPad=new V(35.05f,26.034f,73.35f);
        internal static readonly V LowPad=new V(41.51f,16.182f,73.35f);
        internal static readonly V RoofBox=new V(45.25f,18.362f,73.35f);
        internal static readonly V Brake=Crest-Forward*3+Across*2.74f;
        // On the way home, turn the same pair of decks around and couple them.
        internal static V BalancePad(int lane)=>Pad(1-lane);

        // Only the last challenge of a chapter gives a present. Earlier
        // mechanisms feed that same physical lock without interrupting play.
        internal static readonly int[] GiftSteps={GateStage,FountainStage,RelayStage,Inspection,SeesawStage,Descent};
        internal static int Chapter(int step)
        {
            for(int n=0;n<GiftSteps.Length;n++)if(step<=GiftSteps[n])return n;
            throw new System.ArgumentOutOfRangeException(nameof(step));
        }
        internal static V GiftSpot(int step)=>GiftSteps[Chapter(step)] switch
        {
            GateStage=>Rock,
            FountainStage=>Burrow+new V(.45f,-.4f,.58f),
            RelayStage=>RoofBox,
            Inspection=>Arm+Forward*3,
            SeesawStage=>Crest+Forward*2.2f,
            Descent=>WeighIn+Downhill*1.68f,
            _=>throw new System.ArgumentOutOfRangeException(nameof(step))
        };
        internal const float WarningSeconds=3;
        // The apartment mesh includes a stairwell but its original collider ends at the terrace.
        internal static readonly V StairwellTop=new V(30.281f,29.271f,77.362f);
        internal const int CookieSlots=6, RoofCookie=6;
        internal static readonly V[] Cookies = {
            new V(16.2f,.08f,7.18f),       // palm walk
            new V(23.96f,.08f,13.04f),      // fountain approach
            BenchRight,                     // bench on the exit side
            new V(32.12f,.02f,40.35f),      // north path just inside the park railings
            new V(5.11f,.04f,58.26f),       // footpath before the phone booth
            new V(-21.25f,.02f,84.45f),    // beach-side footpath by the palms
            StairwellTop+new V(1.54f,0,-1.58f) // visible from the lift and the door
        };
        internal static readonly string[] CookieNames = {
            "야자수 길", "분수 광장", "공원 벤치", "공원 북문", "전화 부스 앞", "해변 산책로", "옥상 출입구"
        };

        internal static V Scale(int i)=>Crossing+V.forward*(i==0?1.15f:-1.15f);
        internal static V Spawn(int stage,int i)
        {
            float side=i==0?1:-1;
            switch(stage)
            {
                case 0: case 1: return Scale(i)+V.up*.105f;
                case 2: return Switch+new V(-1.05f,.12f,side*.94f);
                case 3: return new V(13,.08f,7.2f+side*.88f);
                case PitStage: return Burrow+(i==0?new V(-.52f,.1f,2.42f):new V(-.13f,-.92f,-.24f));
                case RelayStage: return HoistBase+new V(side*.76f,.09f,-3.6f);
                case PhoneStage: return new V(33+side,.1f,55);
                case Inspection: return new V(5+side, .09f,61.9f);
                case HotBridge: return Arm+Forward*2.5f+Across*side*1.15f+V.up*.09f;
                case SeesawStage: return Breach-Forward*14.5f+Across*(i==0?1.45f:3.5f)+V.up*.09f;
                default: return Crest-Forward*2+Across*side*.95f+V.up*.06f;
            }
        }
        internal static float Heading(int stage)=>stage switch
        {
            3=>60, PitStage=>90, RelayStage=>0, PhoneStage=>-85, Inspection=>-54, HotBridge or SeesawStage=>-45, Descent=>135, _=>90
        };
        internal static float Tilt(int stage)=>stage<=1?8:stage==HotBridge?-5:stage>=SeesawStage?5:-2;
        internal static float Distance(V a,V b)
        {
            float x=a.x-b.x,z=a.z-b.z;
            return Mathf.Sqrt(x*x+z*z);
        }
    }
}
