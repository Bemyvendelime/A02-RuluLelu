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
        static readonly Color Ink=new Color32(16,48,49,242),Cream=new Color32(255,248,226,255),
            Honey=new Color32(255,206,115,255),Ruby=new Color32(167,42,61,255),Pine=new Color32(19,100,81,255),
            Coral=new Color32(255,157,151,255),Mint=new Color32(153,232,199,255),Track=new Color32(95,128,120,255);
        string ClockText => $"{(int)clock/60:00}:{(int)clock%60:00}";
        string Hint => won?"두 산타 탈출 성공!":expired?"시간 초과":transition>0?"별이 켜졌어요!":
            !started?"클릭으로 시작     ·     F 펀치로 친구에게서 15 kg 가져오기":
            Stage==2?$"바닥 {map.need[0]} kg 이상    /    계단을 올라 굴뚝 위 {map.need[1]} kg 이하":
            Stage==1?$"다리 입구 {map.need[0]} kg 이상    /    징검다리 건너 {map.need[1]} kg 이하":
            $"왼쪽 발판 {map.need[0]} kg 이상    /    승강기 {map.need[1]} kg 이하";
        float ShownKg(int i) => Kg(i)>0?Mathf.Max(.1f,Mathf.Round(Kg(i)*10)/10):0;
        float FoodBonus(int i) => Time.time<foodUntil[i]?foodGain[i]:0;
        void Paint(Rect r,Color c)
        {
            if(IslandCity&&QualitySettings.activeColorSpace==ColorSpace.Linear)c=c.linear;
            GUI.color=Color.white;
            GUI.DrawTexture(r,pill,ScaleMode.StretchToFill,true,0,c,0,Mathf.Min(Mathf.Min(r.height,r.width)*.5f,IslandCity&&r.width>32?7:19));
            GUI.color=Color.white;
        }
        void Type(Rect r,string message,int size,Color color,bool bold=true)
        {
            style.fontSize=size;
            style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            style.normal.textColor=color;
            GUI.Label(r,message,style);
        }
        void WeightCard(int i,float x,float h)
        {
            bool mine=i==focus;
            float kg=ShownKg(i),y=h-98;
            Color accent=kg<=20?Honey:i==0?Coral:Mint;
            Paint(new Rect(x,y,268,76),Ink);
            Paint(new Rect(x+13,y+12,68,29),i==0?Ruby:Pine);
            Type(new Rect(x+13,y+12,68,29),$"{i+1}P  "+(mine?"나":"친구"),15,Cream);
            Type(new Rect(x+82,y+8,106,36),$"{kg:0.0} kg",21,kg<=20?Honey:Cream);
            bool moving=Moving(i);
            string rate=!started||!Playing?"대기":moving?"-1.4/s":"-0.25/s";
            Type(new Rect(x+185,y+13,72,28),rate,15,moving?Honey:Cream);
            Paint(new Rect(x+17,y+51,234,9),Track);
            if(kg>0)Paint(new Rect(x+17,y+51,Mathf.Max(3,234*kg/MassPool.MaximumKg),9),accent);
            if(!Playing)return;
            float bonus=FoodBonus(i);
            string eventText=kg<=20?(mine?"위험!  음식을 찾으세요":"친구 위험!  B로 10 kg 나누기"):
                bonus>0?$"음식  +{bonus:0.#} kg":actors[i].IsRolling?$"구르기   {actors[i].RollSpeed:0.0} m/s":
                kg>=125?"이동하면 구르기":"";
            if(eventText.Length==0)return;
            var tag=new Rect(x+24,y-40,220,33);
            Paint(tag,Ink);
            Type(tag,eventText,16,kg<=20?Honey:Mint);
        }
        void SurvivalHud(float cx,float h)
        {
            WeightCard(focus,24,h);
            WeightCard(1-focus,cx*2-292,h);
            if(starved>=0)
            {
                Paint(new Rect(cx-196,106,392,96),Ink);
                Type(new Rect(cx-196,113,392,41),$"{starved+1}P 산타가 0 kg으로 쓰러졌어요",23,Honey);
                Type(new Rect(cx-196,155,392,36),$"{Mathf.CeilToInt(respawn)}초 후 함께 구간 재시작",18,Cream);
                return;
            }
            var goal=new Rect(cx-290,h-(help?106:65),580,39);
            Paint(goal,transition>0?Honey:Ink);
            Type(goal,Hint,18,transition>0?Ink:Cream);
            if(!help)return;
            Paint(new Rect(cx-313,h-61,626,55),Ink);
            Type(new Rect(cx-310,h-59,620,25),"F  펀치 15 kg     B  나누기 10 kg     음식 +20 kg     0 kg 사망",15,Honey);
            string mouse=Cursor.lockState==CursorLockMode.Locked?"Esc  커서":"클릭  시점";
            string swap=Remote?"":"     Tab  교대";
            Type(new Rect(cx-310,h-35,620,25),$"{mouse}     WASD  이동     Space  점프     R  재배치{swap}     H  숨김",15,Cream);
        }

        // Share screen coordinates and collision avoidance between the host and LAN views.
        struct Marker {public float x,y; public int arrow;}
        readonly Marker[] markers=new Marker[3];
        void PlaceMarkers(Camera camera,int viewer,float w,float h,float scale,bool invite=false)
        {
            for(int i=0;i<3;i++)
            {
                if(i<2&&map.lit[i]){markers[i].arrow=2;continue;}
                var pt=i==2?actors[1-viewer].Center+Vector3.up*1.22f:map.goals[i]+Vector3.up*1.87f;
                var v=camera.WorldToScreenPoint(pt);
                float x=v.x/scale,y=h-v.y/scale;
                int arrow=0;
                if(v.z<0||x<87||x>w-87)
                {
                    bool left=v.z<0?x>w/2:x<w/2;
                    arrow=left?-1:1;
                    x=left?89:w-89;
                    y=h*.45f+i*37;
                }
                float top=invite&&x>w-489?210:102;
                y=Mathf.Clamp(y,top,h-160);
                // Three slots suffice for two goals and one partner, even at the screen edge.
                float direction=y<h*.5f?1:-1;
                for(int j=0;j<i;j++)
                {
                    var prev=markers[j];
                    if(prev.arrow==2||Mathf.Abs(x-prev.x)>=154||Mathf.Abs(y-prev.y)>=35)continue;
                    y=prev.y+direction*37;
                    j=-1;
                }
                markers[i]=new Marker{x=x,y=y,arrow=arrow};
            }
        }
        void LinkHud(float w,bool invite)
        {
            if(IslandCity)
            {
                var b=StageButton(w);
                Paint(new Rect(b.x,b.y,w-b.x-24,b.height),Ink);
                DrawStageButton(w);
                Paint(new Rect(b.xMax,34,1,22),Track);
                FitCityText(new Rect(b.xMax+1,22,165,46),Remote?"2P 연결됨   L 종료":"L   "+(link==null?"두 컴퓨터 연결":"초대 취소"),16,Remote?Mint:Cream);
                Paint(new Rect(w-123,34,1,22),Track);
                Type(new Rect(w-122,22,98,46),help?"H   닫기":"H   조작법",16,Honey);
            }
            else
            {
                Paint(new Rect(w-237,22,213,56),Ink);
                Type(new Rect(w-237,22,213,56),Remote?"2P 연결됨   ·   L 종료":link==null?"L    두 컴퓨터 연결":"L    초대 취소",18,Remote?Honey:Cream);
            }
            if(!invite)return;
            Paint(new Rect(w-410,86,386,101),Ink);
            Type(new Rect(w-410,90,386,41),link==null?"연결을 열 수 없어요":link.Address,21,Honey);
            Type(new Rect(w-410,126,386,51),link==null?error:"같은 Wi-Fi에서 접속   ·   PIN "+link.Code,17,Cream);
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||FrontEnd||!map||framingCity)return;
            if(!pill)
            {
                pill=new Texture2D(1,1);
                pill.SetPixel(0,0,Color.white); pill.Apply();
                font=Font.CreateDynamicFontFromOSFont(new[]{"Apple SD Gothic Neo","Malgun Gothic","Arial"},28);
                style=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(),richText=false};
            }
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            float cx=w*.5f,cy=h*.5f;
            bool invite=link!=null&&!Remote||error!="";
            if(IslandCity)
            {
                if(stageMenu)DrawStageMenu(w,h);
                else
                {
                    CityHud(w,h,invite);
                    if(!Cutscene&&(!won||invite))LinkHud(w,invite);
                    FinishCityHud(w,h);
                }
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            if(Playing)
            {
                Paint(new Rect(cx-4,cy-4,8,8),Ink);
                Paint(new Rect(cx-2,cy-2,4,4),Cream);
                PlaceMarkers(cams[0],focus,w,h,scale,invite);
                for(int i=0;i<3;i++)
                {
                    var marker=markers[i];
                    if(marker.arrow==2)continue;
                    string arrow=marker.arrow==0?"":marker.arrow<0?"< ":"> ";
                    string label=i==2?$"{2-focus}P   {ShownKg(1-focus):0.0} kg":map.need[i]+(i==0?" kg 이상":" kg 이하");
                    var r=new Rect(marker.x-72,marker.y-15,144,30);
                    Paint(r,i<2?Honey:focus==0?Pine:Ruby);
                    Type(r,arrow+label,16,i<2?Ink:Cream);
                }
            }
            Paint(new Rect(24,22,247,54),Ink);
            Type(new Rect(29,23,88,52),"0"+(Stage+1)+" / 03",18,Honey);
            Type(new Rect(109,23,151,52),locations[Stage],20,Cream);
            Paint(new Rect(w/2-64,20,128,52),Ink);
            Type(new Rect(w/2-64,18,128,54),ClockText,29,clock<31?Honey:Cream);
            LinkHud(w,invite);
            if(won||expired)
            {
                Paint(new Rect(w*.5f-228,h*.5f-100,456,200),Ink);
                Type(new Rect(w*.5f-220,h*.5f-86,440,80),Hint,37,Honey);
                Type(new Rect(w*.5f-220,h*.5f,440,60),won?$"별 6개 획득    ·    기록 {300-clock:0.0}초":"별이 꺼졌어요",23,Cream);
                Type(new Rect(w*.5f-220,h*.5f+53,440,34),"R    다시 도전",17,Cream);
            }
            else SurvivalHud(cx,h);
            GUI.matrix=Matrix4x4.identity;
        }
    }
}
