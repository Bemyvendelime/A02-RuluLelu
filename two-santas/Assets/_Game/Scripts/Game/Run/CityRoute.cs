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
        internal const int Inspection=5, HotBridge=6, Descent=7, Shore=8;
        internal const float WarningSeconds=3;
        internal static readonly V[] Cookies = {
            new V(23.64f,.98f,6.05f),       // stone in the palm garden
            Fountain-V.right*4.12f,         // stone rim between the benches
            new V(26.66f,.82f,21.66f),      // bench on the exit side
            new V(-7.32f,0,34.4f),          // bus shelter across the street
            Phone,                          // accessed by the belly jump
            new V(-21.25f,.02f,84.45f)     // beach-side footpath by the palms
        };
        internal static readonly string[] CookieNames = {
            "야자수 바위", "분수 테두리", "공원 벤치", "길 건너 정류장", "전화 부스 지붕", "해변 산책로"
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
                case 4: return new V(24,.12f,20.6f+side*.95f);
                case 5: return new V(5+side, .09f,61.9f);
                case HotBridge: return Arm+Forward*2.5f+Across*side*1.15f+V.up*.09f;
                case Descent: return Crest-Forward*3.5f+Across*side*.95f+V.up*.06f;
                default: return Wall+Forward*1.9f+Across*side*.9f+V.down*.34f;
            }
        }
        internal static float Heading(int stage)=>stage switch
        {
            3=>60, 4=>-85, 5=>-54, HotBridge or Descent or Shore=>-45, _=>90
        };
        internal static float Tilt(int stage)=>stage<=1?8:stage==HotBridge?-5:stage>=Descent?5:-2;
        internal static float Distance(V a,V b)
        {
            float x=a.x-b.x,z=a.z-b.z;
            return Mathf.Sqrt(x*x+z*z);
        }
    }
}
