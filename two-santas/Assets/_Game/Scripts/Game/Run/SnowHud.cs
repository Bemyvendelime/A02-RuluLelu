using TwoSantas.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        Texture2D pill;
        Font font;
        GUIStyle style;
        static readonly Color Ink=new Color32(22,33,64,242),Cream=new Color32(255,249,225,255),
            Honey=new Color32(255,210,83,255),Ruby=new Color32(207,43,68,255),Pine=new Color32(0,126,103,255);
        string ClockText => $"{(int)clock/60:00}:{(int)clock%60:00}";
        string Hint => won?"두 산타 탈출 성공!":expired?"시간 초과":transition>0?"별이 켜졌어요!":
            Stage==2?"140kg 초과는 바닥 · 40kg 이하는 굴뚝 옆에서 점프":
            Stage==1?"120kg 초과는 다리로 · 60kg 이하는 징검다리로":
            map.lit[0]?"80kg 이하 산타를 승강기에 태우세요":"발판 100kg 초과  ·  승강기 80kg 이하";
        void Paint(Rect r,Color c)
        {
            GUI.color=Color.white;
            GUI.DrawTexture(r,pill,ScaleMode.StretchToFill,true,0,c,0,Mathf.Min(r.height/2,19));
            GUI.color=Color.white;
        }
        void Type(Rect r,string message,int size,Color color,bool bold=true)
        {
            style.fontSize=size;
            style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            style.normal.textColor=color;
            GUI.Label(r,message,style);
        }
        void SurvivalHud(float cx,float height,Santa me)
        {
            if(starved>=0)
            {
                Paint(new Rect(cx-196,106,392,96),Ink);
                Type(new Rect(cx-196,113,392,41),$"게임 오버   ·   {starved+1}P  0 kg",25,Honey);
                Type(new Rect(cx-196,155,392,36),$"R    두 산타 다시 시작",18,Cream);
                return;
            }
            int i=Hungry;
            if(!Playing||i<0)return;
            int seconds=SecondsLeft(i);
            bool mine=i==focus;
            var bar=seconds<=5?new Color(1,.36f,.27f):Honey;
            Paint(new Rect(cx-190,84,380,56),Ink);
            string status=mine?"내 허기":"친구 허기";
            string action=mine?"쿠키 먹기  +20 kg":"B   20 kg 던지기";
            Type(new Rect(cx-184,88,174,31),$"{status}   {seconds}초",18,bar);
            Type(new Rect(cx-10,88,196,31),action,16,Cream);
            Paint(new Rect(cx-165,122,330,6),new Color(.28f,.34f,.47f));
            float left=Kg(i)/20;
            Paint(new Rect(cx-165,122,Mathf.Max(1,330*left),6),bar);
            if(mine)return;
            var r=new Rect(24,height-119,167,36);
            Paint(r,Ink);
            Type(r,me.IsRolling?$"구르기   {me.RollSpeed:0.0} m/s":"이동하면 구르기",16,Honey);
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||!map)return;
            if(!pill)
            {
                pill=new Texture2D(1,1);
                pill.SetPixel(0,0,Color.white); pill.Apply();
                #if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                font=Font.CreateDynamicFontFromOSFont("Malgun Gothic",28);
                #else
                font=Font.CreateDynamicFontFromOSFont("Apple SD Gothic Neo",28);
                #endif
                style=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(),richText=false};
            }
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            float cx=w*.5f,cy=h*.5f;
            var cam=cams[0];
            var me=actors[focus];
            var partner=actors[1-focus];
            Paint(new Rect(cx-4,cy-4,8,8),Ink);
            Paint(new Rect(cx-2,cy-2,4,4),Cream);
            void Beacon(Vector3 world,string label,Color color,int row)
            {
                Vectors(cam,world,w,h,scale,row,out float x,out float y,out string arrow);
                var r=new Rect(x-40,y-15,80,30);
                Paint(r,color); Type(r,arrow+label,16,color==Honey?Ink:Cream);
            }
            if(!won&&!expired&&starved<0)
            {
                for(int i=0;i<2;i++)
                {
                    var goal=map.goals[i];
                    if(map.lit[i]||Vector3.Distance(me.Feet,goal)<1.12f)continue;
                    Beacon(goal+Vector3.up*1.87f,Target(i)+" kg",Honey,i);
                }
                Beacon(partner.Center+Vector3.up*1.22f,Amount(1-focus)+" kg",focus==0?Pine:Ruby,2);
            }
            Paint(new Rect(24,22,247,54),Ink);
            Type(new Rect(29,23,88,52),"0"+(Stage+1)+" / 03",18,Honey);
            Type(new Rect(109,23,151,52),locations[Stage],20,Cream);
            Paint(new Rect(w/2-64,20,128,52),Ink);
            Type(new Rect(w/2-64,18,128,54),ClockText,29,clock<31?Honey:Cream);
            Paint(new Rect(w-237,22,213,56),Ink);
            Type(new Rect(w-237,22,213,56),Remote?"2P 연결됨   ·   L 종료":link==null?"L    두 컴퓨터 연결":"L    초대 취소",18,Remote?Honey:Cream);
            if(link!=null&&!Remote||error!="")
            {
                Paint(new Rect(w-410,86,386,101),Ink);
                Type(new Rect(w-410,90,386,41),link==null?"연결을 열 수 없어요":link.Address,21,Honey);
                Type(new Rect(w-410,126,386,51),link==null?error:"같은 Wi-Fi에서 접속   ·   PIN "+link.Code,17,Cream);
            }
            if(won||expired)
            {
                Paint(new Rect(w*.5f-228,h*.5f-100,456,200),Ink);
                Type(new Rect(w*.5f-220,h*.5f-86,440,80),Hint,37,Honey);
                Type(new Rect(w*.5f-220,h*.5f,440,60),won?$"별 6개 획득    ·    기록 {300-clock:0.0}초":"별이 꺼졌어요",23,Cream);
                Type(new Rect(w*.5f-220,h*.5f+53,440,34),"R    다시 도전",17,Cream);
            }
            else
            {
                SurvivalHud(cx,h,me);
                Paint(new Rect(24,h-76,167,51),focus==0?Ruby:Pine);
                Type(new Rect(24,h-76,167,51),(focus==0?"1P    ":"2P    ")+Amount(focus)+" kg",22,Cream);
                Paint(new Rect(cx-219,h-85,438,42),transition>0?Honey:Ink);
                Type(new Rect(cx-219,h-85,438,42),Hint,17,transition>0?Ink:Cream);
                Paint(new Rect(w-258,h-76,234,51),Ink);
                Type(new Rect(w-258,h-76,234,51),$"쿠키 +20  ·  −{metabolism:0.0} kg/s",17,Cream);
                if(help)
                {
                    Paint(new Rect(cx-320,h-39,640,31),Ink);
                    string keys=Cursor.lockState==CursorLockMode.Locked?"마우스 시점   F 펀치   G 구조   Esc 커서":"Esc 시점 복귀   WASD 이동   Space 점프";
                    Type(new Rect(cx-320,h-39,640,31),keys+"   B 투척   R 초기화   Tab 교대   H 숨김",15,Cream);
                }
            }
            GUI.matrix=Matrix4x4.identity;
        }
        static void Vectors(Camera cam,Vector3 pt,float w,float h,float scale,int row,out float x,out float y,out string arrow)
        {
            var v=cam.WorldToScreenPoint(pt);
            x=v.x/scale; y=h-v.y/scale;arrow="";
            if(v.z<0||x<53||x>w-53)
            {
                bool left=(v.z<0?x>w/2:x<w/2);
                x=left?56:w-56;y=h*.45f+row*37;
                arrow=left?"< ":"> ";
            }
            y=Mathf.Clamp(y,96,h-112);
        }
    }
}
