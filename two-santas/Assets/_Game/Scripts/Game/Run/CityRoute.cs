using UnityEngine;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // Metres in the transformed vendor scene. The park runs east from the crossing,
    // the escape road turns north-west, and the bridge centreline is x + z = 54.72.
    internal static class CityRoute
    {
        internal static readonly V Crossing = new V(-1.9f,0,6.8f);
        internal static readonly V Switch = new V(6.42f,.02f,6.8f);
        internal static readonly V Gate = new V(9.79f,.11f,6.8f);
        internal static readonly V Fountain = new V(30.98f,2.41f,16.8f);
        internal static readonly V WestExit = new V(9.79f,.11f,21.65f);
        internal static readonly V Phone = new V(6.06f,4.13f,64.04f);
        internal static readonly V Arm = new V(-43.7f,0,98.42f);
        internal static readonly V Crest = new V(-102,7.66f,156.72f);
        internal static readonly V Wall = new V(-123.35f,3.31f,178.07f);
        internal static readonly V Finish = new V(-128.78f,1.25f,183.50f);
        internal static readonly V Forward = new V(-1,0,1).normalized;
        internal static readonly V Across = new V(1,0,1).normalized;
        internal const float Gap = .82f, Threshold = 110f, Impact = 7.5f;

        // The two weigh pads face along the road, five metres before the lifting arm.
        internal static readonly V WeighIn = Arm-Forward*5.4f;
        internal static V Pad(int lane)=>WeighIn+Across*(lane==0?-1.36f:1.36f);
        internal const int LightLoad=80, CargoTarget=150, CookieKg=5;
        internal const int GateStage=2, FountainStage=3, BenchStage=4, PhoneStage=5;
        internal const int Inspection=6, HotBridge=7, Descent=8, Shore=9;
        internal static readonly V Rock=new V(23.64f,.98f,6.05f);
        internal static readonly V BenchLeft=new V(26.69f,.82f,12.65f);
        internal static readonly V BenchRight=new V(26.66f,.82f,21.66f);
        internal static readonly V Summit=new V(-141.18f,7.32f,195.90f);
        internal static V BalancePad(int lane)=>Summit+Across*(lane==0?-1.4f:1.4f);

        // Each goal is a real place, measured at boot height on the island.
        internal static V GiftSpot(int stage)=>stage switch
        {
            0=>new V(1.65f,0,6.8f),
            1=>new V(8.43f,.1f,6.8f),
            GateStage=>Rock,
            FountainStage=>Fountain-V.right*4.12f,
            BenchStage=>new V(24.31f,.07f,21.65f),
            PhoneStage=>Phone,
            Inspection=>Arm+Forward*3,
            HotBridge=>Crest-Forward*2,
            Descent=>Wall+Forward*2.3f-V.up*.62f,
            _=>Summit+Forward*1.68f+V.up*.12f
        };
        internal const float WarningSeconds=3;
        internal static readonly V[] Cookies = {
            new V(16.2f,.08f,7.18f),       // palm walk
            new V(23.76f,.08f,16.8f),      // fountain approach
            BenchRight,                     // bench on the exit side
            new V(-7.32f,0,34.4f),          // bus shelter across the street
            new V(5.11f,.04f,58.26f),       // footpath before the phone booth
            new V(-21.25f,.02f,84.45f)     // beach-side footpath by the palms
        };
        internal static readonly string[] CookieNames = {
            "야자수 길", "분수 광장", "공원 벤치", "길 건너 정류장", "전화 부스 앞", "해변 산책로"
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
                case BenchStage: return new V(23.75f,.12f,16.8f+side*1.08f);
                case PhoneStage: return new V(23.45f,.12f,20.6f+side*.95f);
                case Inspection: return new V(5+side, .09f,61.9f);
                case HotBridge: return Arm+Forward*2.5f+Across*side*1.15f+V.up*.09f;
                case Descent: return Crest-Forward*3.5f+Across*side*.95f+V.up*.06f;
                default: return Wall+Forward*1.9f+Across*side*.9f+V.down*.34f;
            }
        }
        internal static float Heading(int stage)=>stage switch
        {
            3=>60, BenchStage=>90, PhoneStage=>-85, Inspection=>-54, HotBridge or Descent or Shore=>-45, _=>90
        };
        internal static float Tilt(int stage)=>stage<=1?8:stage==HotBridge?-5:stage>=Descent?5:-2;
        internal static float Distance(V a,V b)
        {
            float x=a.x-b.x,z=a.z-b.z;
            return Mathf.Sqrt(x*x+z*z);
        }
    }
}
