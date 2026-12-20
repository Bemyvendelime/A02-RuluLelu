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
                float top=showHelp&&x<528?356:invite&&x>w-536?213:104;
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
                float width=Mathf.Min(goal?212:140,CityTextWidth(text,16)+(goal&&GiftReady?52:24));
                var rect=new Rect(mark.x-width*.5f,mark.y-15,width,30);
                Paint(rect,goal?(GiftReady?Honey:Ink):focus==0?Pine:Ruby);
                if(goal&&GiftReady)
                {
                    GiftIcon(rect.x+22,rect.center.y,.72f);
                    rect.xMin+=34;
                    rect.xMax-=7;
                }
                FitCityText(rect,text,16,goal?(GiftReady?Ink:Honey):Cream);
            }
        }

        readonly GUIContent cityMeasure=new GUIContent();
        float CityTextWidth(string text,int size)
        {
            style.fontSize=size;
            style.fontStyle=FontStyle.Bold;
            cityMeasure.text=text;
            return style.CalcSize(cityMeasure).x;
        }

        void FitCityText(Rect rect,string text,int size,Color color)
        {
            float width=CityTextWidth(text,size);
            if(width>rect.width-14)size=Mathf.Max(12,Mathf.FloorToInt(size*(rect.width-14)/width));
            Type(rect,text,size,color);
        }

        void CityWeightCard(int i,float x,float h,bool local)
        {
            float kg=ShownKg(i),y=h-70;
            int profile=CityProfile(i);
            Color accent=i==0?Coral:Mint;
            string state=profile<0?"누움":actors[i].IsRolling?$"{actors[i].RollSpeed:0.0} m/s":
                profile>=5?"구르기":profile==4?"무거움":profile==2?"가벼움":"보통";
            bool active=focus==i;
            Color team=i==0?Ruby:Pine;
            Paint(new Rect(x,y,250,48),active?Cream:Ink);
            var badge=new Rect(x+6,y+6,86,36);
            Paint(badge,team);
            string role=local?(active?"조작 중":"Tab 전환"):(active?"나":"친구");
            FitCityText(badge,$"{i+1}P  {role}",15,Cream);
            Type(new Rect(x+92,y,94,48),$"{kg:0.0} kg",20,active?Ink:Cream);
            FitCityText(new Rect(x+181,y,67,48),state,15,active?team:accent);
            float delta=CityDelta(i);
            if(delta==0)return;
            var tag=new Rect(x+72,y-39,106,32);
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
            Paint(new Rect(24,22,305,46),Ink);
            Type(new Rect(29,22,44,46),$"{Stage+1:00}",18,Honey);
            style.alignment=TextAnchor.MiddleLeft;
            FitCityText(new Rect(79,22,149,46),CityTitle,18,Cream);
            style.alignment=TextAnchor.MiddleCenter;
            Paint(new Rect(233,34,1,22),Track);
            Type(new Rect(234,22,95,46),ClockText,20,Cream);

            int locks=LockTotal;
            float rail=Mathf.Min(100,locks*19);
            float x=cx-(216+rail)*.5f;
            Paint(new Rect(x,22,216+rail,46),Ink);
            GiftIcon(x+28,45,.88f);
            Type(new Rect(x+43,22,54,46),$"{GiftCount}/{GiftTotal}",20,Honey);
            if(locks>0)LockStuds(x+96,rail,locks,LockCount);
            x+=rail;
            Paint(new Rect(x+108,34,1,22),Track);
            Paint(new Rect(x+125,34,22,24),Crust);
            Paint(new Rect(x+125,33,22,22),Dough);
            Paint(new Rect(x+130,37,5,5),Chocolate);
            Paint(new Rect(x+138,42,5,5),Chocolate);
            Paint(new Rect(x+130,47,4,4),Chocolate);
            Type(new Rect(x+149,22,54,46),$"{CookieCount}/{CookieTotal}",20,Cream);
        }

        void LockStuds(float left,float width,int count,int lit)
        {
            float stride=width/count,r=Mathf.Min(6,stride*.38f),core=r*.7f;
            for(int i=0;i<count;i++)
            {
                float x=left+(i+.5f)*stride;
                bool on=i<lit;
                Paint(new Rect(x-r,45-r,2*r,2*r),on?Crust:Track);
                Paint(new Rect(x-core,45-core,2*core,2*core),on?Honey:Ink);
                if(on)Paint(new Rect(x-r*.52f,45-r*.52f,r*.6f,r*.6f),Cream);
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
            if(departing){wasFilming=false;return;}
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
            Paint(new Rect(24,80,374,251),Ink);
            style.alignment=TextAnchor.MiddleLeft;
            Type(new Rect(44,88,160,32),"조작법",19,Cream);
            Type(new Rect(320,88,72,32),"H   닫기",15,Honey);
            Paint(new Rect(44,125,334,1),Track);
            Row(0,"WASD","이동","Space","점프");
            Row(1,"클릭","시점 조작","Esc","일시정지");
            Row(2,"Q / E","좌우 회전","C","방향 보기");
            Row(3,"B","점토 던지기","F","펀치");
            Row(4,"G","눕기 / 일어서기");
            Row(5,"R","재시도","Shift + R","처음부터");
            if(Remote)Row(6,"L","연결 종료");
            else Row(6,"Tab","산타 전환","1 / 2","빨강 / 초록");
            style.alignment=TextAnchor.MiddleCenter;

            void Row(int i,string key,string action,string key2=null,string action2=null)
            {
                float y=132+27*i;
                Type(new Rect(44,y,61,27),key,15,Honey);
                Type(new Rect(110,y,270,27),action,16,Cream,false);
                if(key2==null)return;
                Type(new Rect(216,y,77,27),key2,15,Honey);
                Type(new Rect(296,y,97,27),action2,16,Cream,false);
            }
        }

        void CityHud(float w,float h,bool invite)
        {
            float cx=w*.5f,cy=h*.5f;
            if(Cutscene){CityCinema(w,h);return;}
            if(!won)CityHeader(cx);

            if(won||starved>=0)
            {
                if(won)cy=h*.62f;
                string result=won?"다시 배달하러 출발!":$"{starved+1}P 산타가 0 kg이 됐어요";
                string record=won?$"선물 {GiftTotal}개 회수   ·   기록 {CityElapsed:0.0}초":"두 산타가 함께 다시 도전해요";
                Paint(new Rect(cx-228,cy-94,456,188),Ink);
                Type(new Rect(cx-226,cy-80,452,58),result,32,Honey);
                Type(new Rect(cx-226,cy-19,452,40),record,20,Cream);
                Type(new Rect(cx-226,cy+37,452,36),won?"R   처음부터      Esc   메뉴":"R   구간 재시도      Shift + R   처음부터",17,Cream);
                return;
            }
            if(Playing)
            {
                HeatBanner(cx);
                if(craneDriver!=focus)
                {
                    Paint(new Rect(cx-4,cy-4,8,8),Ink);
                    Paint(new Rect(cx-2,cy-2,4,4),Cream);
                }
                DrawCityMarkers(w,h,invite);
            }
            // Keep the two local seats fixed. The cream card follows the active player.
            bool local=!Remote;
            int left=local?0:focus;
            CityWeightCard(left,24,h,local);
            CityWeightCard(1-left,w-274,h,local);
            string message=CityToast(focus);
            if(!started&&Stage==0)
            {
                var task=new Rect(cx-232,h-116,464,42);
                Paint(task,Ink);
                GiftIcon(task.x+28,task.center.y,.85f);
                task.xMin+=41;
                FitCityText(task,Mission,20,Cream);
            }
            string clue=message.Length>0?message:!started?"클릭으로 시작     WASD 이동     Space 점프":CityHint(focus);
            if(!string.IsNullOrWhiteSpace(clue))
            {
                float width=Mathf.Min(630,CityTextWidth(clue,18)+40);
                var line=new Rect(cx-width*.5f,h-66,width,40);
                Paint(line,Ink);
                FitCityText(line,clue,18,message.Length>0?Mint:Honey);
            }
            if(help)CityControls();
        }
    }
}
