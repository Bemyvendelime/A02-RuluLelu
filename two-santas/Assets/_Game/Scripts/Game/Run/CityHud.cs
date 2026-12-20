using TwoSantas.Core;
using static TwoSantas.Game.CityRoute;
using UnityEngine;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        int CityProfile(int i) => IsBelly(i) ? -1 : actors[i].Mass;

        // Show the actual caught amount on both cards. A missed throw cannot credit the partner.
        float redTransfer,cityTransferUntil;
        void CityTransfer(int sender,float kg)
        {
            redTransfer=sender==0?-kg:kg;
            cityTransferUntil=Time.time+1.5f;
        }
        float CityDelta(int i)=>Time.time<cityTransferUntil?(i==0?redTransfer:-redTransfer):0;

        string CityToast(int viewer)=>CityMessage(viewer)??"";

        // The guest uses the same projection and safe margins on a 1280 x 720 canvas.
        void PlaceCityMarkers(Camera view,int viewer,float w,float h,bool invite=false,bool showHelp=false)
        {
            markers[1].arrow=2;
            markers[0]=Project(CityTarget(viewer),118);
            if(string.IsNullOrEmpty(CityLabel(viewer)))markers[0].arrow=2;
            if(Stage==BenchStage&&!GiftReady)
            {
                if(OnBothBenches)markers[0].arrow=2;
                else if(!BenchLit(0)&&!BenchLit(1))
                {
                    markers[1]=Project(BenchTarget(1-BenchLane(viewer)),118);
                    Separate(ref markers[1],markers[0],224);
                }
            }
            var partner=actors[1-viewer];
            var friend=Project(partner.Center+Vector3.up*(IsBelly(1-viewer)?.65f:Stage==CityRoute.Inspection&&!CargoLoaded&&Caller==1-viewer?2.43f:1.53f),82);
            Separate(ref friend,markers[0],192);
            Separate(ref friend,markers[1],192);
            markers[2]=friend;

            void Separate(ref Marker mark,Marker other,float width)
            {
                if(other.arrow==2||Mathf.Abs(other.x-mark.x)>=width||Mathf.Abs(other.y-mark.y)>=40)return;
                mark.y=other.y+(other.y>h-205?-41:41);
            }

            Marker Project(Vector3 world,float margin)
            {
                var pt=view.WorldToViewportPoint(world);
                float x=w*pt.x, y=h*(1-pt.y);
                int arrow=0;
                if(pt.z<0||x<margin||x>w-margin)
                {
                    bool left=pt.z<0?x>w/2:x<w/2;
                    arrow=left?-1:1;
                    x=left?margin:w-margin;
                    if(pt.z<0)y=h*.45f;
                }
                float top=showHelp&&x<480?346:invite&&x>w-536?213:104;
                if(HeatActive)
                {
                    if(Mathf.Abs(x-w*.5f)<212+margin)
                        top=Mathf.Max(top,HeatSeconds<CityRoute.WarningSeconds?190:156);
                    // Reserve the sun's position in the upper right of the bridge view.
                    if(x>w*.70f-margin&&x<w*.81f+margin)top=Mathf.Max(top,242);
                }
                return new Marker{x=x,y=Mathf.Clamp(y,top,h-162),arrow=arrow};
            }
        }

        void DrawCityMarkers(float w,float h,bool invite)
        {
            PlaceCityMarkers(cams[0],focus,w,h,invite,help);
            for(int i=0;i<3;i++)
            {
                var mark=markers[i];
                if(mark.arrow==2)continue;
                bool goal=i<2;
                string text=goal?CityLabel(focus):$"{2-focus}P   {ShownKg(1-focus):0.0} kg";
                if(mark.arrow!=0)text=mark.arrow<0?"<   "+text:text+"   >";
                var rect=new Rect(mark.x-(goal?106:70),mark.y-16,goal?212:140,32);
                Paint(rect,goal?(GiftReady?Honey:Ink):focus==0?Pine:Ruby);
                if(goal&&GiftReady)
                {
                    GiftIcon(rect.x+22,rect.center.y,.72f);
                    rect.xMin+=34;
                    rect.xMax-=7;
                }
                FitCityText(rect,text,goal?17:16,goal?(GiftReady?Ink:Honey):Cream);
            }
        }

        void FitCityText(Rect rect,string text,int size,Color color)
        {
            style.fontSize=size;
            style.fontStyle=FontStyle.Bold;
            float width=style.CalcSize(new GUIContent(text)).x;
            if(width>rect.width-14)size=Mathf.Max(12,Mathf.FloorToInt(size*(rect.width-14)/width));
            Type(rect,text,size,color);
        }

        void CityWeightCard(int i,float x,float h,bool local)
        {
            float kg=ShownKg(i),y=h-84;
            int profile=CityProfile(i);
            Color accent=i==0?Coral:Mint;
            string state=profile<0?"누움":actors[i].IsRolling?$"{actors[i].RollSpeed:0.0} m/s":
                profile>=5?"구르기":profile==4?"무거움":profile==2?"가벼움":"보통";
            bool active=local&&focus==i;
            if(active)Paint(new Rect(x-2,y-2,270,56),Honey);
            Paint(new Rect(x,y,266,52),active?(Color)new Color32(22,33,64,255):Ink);
            if(local)
            {
                var badge=new Rect(x+10,y+9,93,34);
                Paint(badge,i==0?Ruby:Pine);
                Type(badge,$"{i+1}P  "+(active?"조작 중":"Tab 전환"),15,Cream);
                Type(new Rect(x+104,y+7,94,37),$"{kg:0.0} kg",19,Cream);
                Type(new Rect(x+198,y+11,62,29),state,14,accent);
            }
            else
            {
                Paint(new Rect(x+14,y+11,66,29),i==0?Ruby:Pine);
                Type(new Rect(x+14,y+11,66,29),$"{i+1}P  "+(focus==i?"나":"친구"),15,Cream);
                Type(new Rect(x+80,y+7,106,37),$"{kg:0.0} kg",21,Cream);
                Type(new Rect(x+183,y+11,72,29),state,15,accent);
            }
            float delta=CityDelta(i);
            if(delta==0)return;
            var tag=new Rect(x+21,y-39,224,32);
            Paint(tag,Ink);
            Type(tag,$"{delta:+0.#;-0.#} kg",18,delta<0?Honey:Mint);
        }

        static readonly Color Crust=new Color32(193,107,44,255),Dough=new Color32(255,198,101,255),
            Chocolate=new Color32(104,53,39,255),HeatRed=new Color32(171,43,20,249);

        // Keep the crimson box, gold ribbon and two loops readable even at waypoint size.
        void GiftIcon(float x,float y,float scale)
        {
            void Part(float dx,float dy,float w,float h,Color color,float radius=1)
            {
                var r=new Rect(x+dx*scale,y+dy*scale,w*scale,h*scale);
                if(QualitySettings.activeColorSpace==ColorSpace.Linear)color=color.linear;
                GUI.DrawTexture(r,pill,ScaleMode.StretchToFill,true,0,color,0,radius*scale);
            }
            Part(-12,-15,11,9,Honey,4);
            Part(1,-15,11,9,Honey,4);
            Part(-9,-12,5,4,Ruby,2);
            Part(4,-12,5,4,Ruby,2);
            Part(-14,-5,28,20,Ruby,3);
            Part(-16,-8,32,7,new Color32(251,72,83,255),2);
            Part(-3,-10,6,25,Honey);
            Part(-3,-8,6,7,Cream);
        }

        void CityHeader(float cx)
        {
            Paint(new Rect(24,22,348,56),Ink);
            FitCityText(new Rect(34,22,207,56),CityTitle,19,Cream);
            Paint(new Rect(243,38,2,24),Track);
            FitCityText(new Rect(248,22,116,56),ClockText,23,Honey);

            int locks=LockTotal;
            float rail=Mathf.Min(100,locks*20);
            float x=cx-(362+rail)*.5f;
            Paint(new Rect(x,22,362+rail,56),Ink);
            GiftIcon(x+34,50,1.07f);
            Type(new Rect(x+58,22,52,56),"선물",17,Cream);
            Type(new Rect(x+105,22,56,56),$"{GiftCount}/{GiftTotal}",22,Honey);
            if(locks>0)LockStuds(x+166,rail,locks,LockCount);
            x+=rail;
            Paint(new Rect(x+189,38,2,24),Track);
            Paint(new Rect(x+210,37,26,27),Crust);
            Paint(new Rect(x+211,36,24,24),Dough);
            Paint(new Rect(x+217,41,5,5),Chocolate);
            Paint(new Rect(x+225,46,5,5),Chocolate);
            Paint(new Rect(x+216,51,4,4),Chocolate);
            Type(new Rect(x+241,22,52,56),"쿠키",17,Cream);
            Type(new Rect(x+292,22,54,56),$"{CookieCount}/{CookieTotal}",20,Cream);
        }

        void LockStuds(float left,float width,int count,int lit)
        {
            float stride=width/count,r=Mathf.Min(7,stride*.38f),core=r*.7f;
            var recess=new Color32(10,18,38,255);
            Paint(new Rect(left,37,width+10,26),recess);
            for(int i=0;i<count;i++)
            {
                float x=left+5+(i+.5f)*stride;
                bool on=i<lit;
                Paint(new Rect(x-r,50-r,2*r,2*r),on?Crust:Track);
                Paint(new Rect(x-core,50-core,2*core,2*core),on?Honey:Ink);
                if(on)Paint(new Rect(x-r*.52f,50-r*.52f,r*.6f,r*.6f),Cream);
            }
        }

        void CityCinema(float w,float h)
        {
            const float bar=52;
            GUI.DrawTexture(new Rect(0,0,w,bar),pill,ScaleMode.StretchToFill,false,0,Color.black,0,0);
            GUI.DrawTexture(new Rect(0,h-bar,w,bar),pill,ScaleMode.StretchToFill,false,0,Color.black,0,0);
            float mid=h-bar*.5f,cx=w*.5f;
            float pulse=.5f+.5f*Mathf.Sin(ShotTime*6.4f);
            GiftIcon(48,mid,1+.1f*pulse);
            Spark(25,mid+6,3+3*pulse);
            Spark(70,mid-11,6-3*pulse);
            Type(new Rect(77,h-bar,112,bar),$"선물   {GiftCount}/{GiftTotal}",18,Honey);
            float reveal=Mathf.SmoothStep(0,1,(ShotTime-.5f)/.32f);
            Color gold=Color.Lerp(Color.black,Honey,reveal);
            Paint(new Rect(cx-210,mid,40,2),gold);
            Paint(new Rect(cx+170,mid,40,2),gold);
            FitCityText(new Rect(cx-166,h-bar,332,bar),PreviewTitle,20,Color.Lerp(Color.black,Cream,reveal));

            void Spark(float x,float y,float size)
            {
                Paint(new Rect(x-1,y-size,2,size*2),Honey);
                Paint(new Rect(x-size,y-1,size*2,2),Honey);
            }
        }

        bool wasFilming;
        float fadeInUntil;
        void FinishCityHud(float w,float h)
        {
            // Cover the switch from pickup to flyover, then ease back into the player camera.
            if(wasFilming&&!Cutscene)fadeInUntil=Time.unscaledTime+.12f;
            wasFilming=Cutscene;
            float fade=Cutscene?Mathf.Max((.12f-Mathf.Abs(ShotTime-.5f))/.10f,(ShotTime-2.86f)/.14f):
                (fadeInUntil-Time.unscaledTime)/.12f;
            if(fade<=0)return;
            var black=new Color(0,0,0,Mathf.SmoothStep(0,1,fade));
            GUI.DrawTexture(new Rect(0,0,w,h),pill,ScaleMode.StretchToFill,true,0,black,0,0);
        }

        void HeatBanner(float cx)
        {
            if(!HeatActive)return;
            bool safe=InShade(focus);
            if(!safe&&HeatSeconds<CityRoute.WarningSeconds)
            {
                var alert=new Rect(cx-212,89,424,76);
                Paint(alert,HeatRed);
                Type(new Rect(alert.x,93,424,36),$"폭염경보     {Mathf.CeilToInt(CityRoute.WarningSeconds-HeatSeconds)}초 후 시작",24,Honey);
                Type(new Rect(alert.x,128,424,30),$"두 산타의 체중이 초당 {MassPool.HeatRate:0.0} kg씩 줄어요",16,Cream);
                return;
            }
            var badge=new Rect(cx-181,89,362,40);
            Paint(badge,safe?Pine:HeatRed);
            Type(badge,safe?"그늘 도착   ·   체중 회복 완료":$"폭염경보   ·   초당 -{MassPool.HeatRate:0.0} kg",17,Cream);
        }

        void CityControls()
        {
            Paint(new Rect(24,88,338,230),Ink);
            Type(new Rect(24,98,338,30),"조작법     ·     H 닫기",18,Honey);
            Type(new Rect(24,134,338,25),"WASD  이동      Space  점프",16,Cream);
            Type(new Rect(24,161,338,25),"클릭  시점      C  방향 보기      Esc  커서",16,Cream);
            Type(new Rect(24,188,338,25),"B  던지기      F  펀치",16,Cream);
            Type(new Rect(24,215,338,25),"G  눕기 / 일어서기 / 당기기",16,Cream);
            Type(new Rect(24,242,338,25),"R  구간 재시도      Shift + R  처음부터",16,Cream);
            Type(new Rect(24,277,338,28),Remote?"L  연결 종료":"Tab  전환     1  빨강 선택     2  초록 선택",16,Honey);
        }

        void CityHud(float w,float h,bool invite)
        {
            float cx=w*.5f,cy=h*.5f;
            if(Cutscene){CityCinema(w,h);return;}
            CityHeader(cx);

            if(won||starved>=0)
            {
                string result=won?$"선물 {GiftTotal}개를 모두 찾았다!":$"{starved+1}P 산타가 0 kg이 됐어요";
                string record=won?$"두 산타의 기록   {CityElapsed:0.0}초":"두 산타가 함께 다시 도전해요";
                Paint(new Rect(cx-228,cy-94,456,188),Ink);
                Type(new Rect(cx-226,cy-80,452,58),result,32,Honey);
                Type(new Rect(cx-226,cy-19,452,40),record,20,Cream);
                Type(new Rect(cx-226,cy+37,452,36),won?"R   처음부터":"R   구간 재시도      Shift + R   처음부터",17,Cream);
                return;
            }
            if(Playing)
            {
                HeatBanner(cx);
                Paint(new Rect(cx-4,cy-4,8,8),Ink);
                Paint(new Rect(cx-2,cy-2,4,4),Cream);
                DrawCityMarkers(w,h,invite);
            }
            // Keep the two local seats fixed. Only the active outline changes sides.
            bool local=!Remote;
            int left=local?0:focus;
            CityWeightCard(left,24,h,local);
            CityWeightCard(1-left,w-290,h,local);
            string clue=CityHint(focus);
            bool hasClue=!string.IsNullOrWhiteSpace(clue);
            Paint(new Rect(cx-320,h-(hasClue?96:84),640,hasClue?74:52),Ink);
            if(hasClue)FitCityText(new Rect(cx-314,h-91,628,35),clue,19,Honey);
            string controls="WASD 이동    Space 점프    B 던지기    F 펀치    G 눕기";
            string helpKey=help?"H 닫기":"H 조작법";
            float line=h-(hasClue?56:71);
            if(local)
            {
                FitCityText(new Rect(cx-314,line,350,26),controls,15,Cream);
                var swap=new Rect(cx+39,line+1,188,24);
                Paint(swap,Honey);
                FitCityText(swap,"Tab 전환    1 · 2 직접 선택",15,Ink);
                Type(new Rect(cx+228,line,86,26),helpKey,15,Cream);
            }
            else FitCityText(new Rect(cx-314,line,628,26),controls+"    "+helpKey,15,Cream);
            string message=CityToast(focus);
            if(message.Length>0)
            {
                var toast=new Rect(cx-270,h-135,540,32);
                Paint(toast,Ink);
                FitCityText(toast,message,16,Mint);
            }
            if(help)CityControls();
        }
    }
}
