using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace TwoSantas.Game
{
    public sealed partial class OpeningMenu
    {
        internal const float FlightLength=10.45f;
        internal float FlightTime=>State==ScreenState.Story||State==ScreenState.Leaving&&!chooseStage?elapsed:-1;
        SnowRun city;
        bool recording;
        static readonly Color Night=new Color32(13,44,54,255);

        void DrawFlightTitle()
        {
            // A boarding pass edge frames the live flight, keeping text off the skyline.
            Fill(new Rect(0,0,620,H),Night);
            for(int i=0;i<16;i++)
            {
                Fill(new Rect(607,55*i+14,24,24),Night,12);
                Fill(new Rect(564,57*i,2,27),new Color(1,.91f,.63f,.23f));
            }
            Fill(new Rect(0,0,12,H),berry);
            Fill(new Rect(96,67,44,4),gold);
            Text(new Rect(157,44,369,49),"은하 특송    /    지구행    1224편",23,gold,true);
            Headline("우주 산타와",99,178,431,cream);
            Headline("여섯 개의 선물",87,276,438,gold);
            for(int i=0;i<6;i++)Star(99+i*18,345,5,i<2?gold:cream);
            Fill(new Rect(211,344,318,2),new Color(1,.94f,.75f,.33f));
            Text(new Rect(316,755,220,60),"2인 협동",23,cream,true,TextAnchor.MiddleRight);
        }
        void DrawFlight()
        {
            float t=elapsed;
            float bar=54*(1-Mathf.SmoothStep(0,1,(t-9.85f)/.6f));
            if(bar<1)return;
            Fill(new Rect(0,0,W,bar),Night);
            Fill(new Rect(0,H-bar,W,bar),Night);
            if(t<9.85f)
            {
                Text(new Rect(41,0,415,54),"은하 특송    /    지구행    1224편",20,cream,true);
                if(!recording)Text(new Rect(W-315,0,272,54),"Space   건너뛰기",19,cream,true,TextAnchor.MiddleRight);
            }
            if(t>10.05f)return;
            string speaker,line;
            Color color;
            if(t<1.47f){speaker="12월 24일";line="지구로 첫 배달을 온 두 외계인 산타";color=gold;}
            else if(t<2.77f){speaker="초록";line="빨간 게 브레이크지?";color=new Color32(119,248,179,255);}
            else if(t<4.6f){speaker="빨강";line="그거 선물 발사 버튼이야!";color=new Color32(255,140,117,255);}
            else if(t<5.82f)return;
            else if(t<7.36f){speaker="자동 항법";line="안전하게 착륙했습니다.";color=new Color32(136,231,255,255);}
            else{speaker="빨강";line="흩어진 선물 6개를 다 모아서 우주선으로 돌아오자!";color=new Color32(255,140,117,255);}
            label.fontStyle=FontStyle.Bold;
            label.fontSize=36;
            float width=label.CalcSize(new GUIContent(line)).x;
            label.fontSize=24;
            float tag=label.CalcSize(new GUIContent(speaker)).x;
            float left=(W-width-tag-41)*.5f;
            Fill(new Rect(left-32,748,W-left*2+64,73),new Color(.032f,.103f,.135f,.91f),14);
            Text(new Rect(left,749,tag+10,71),speaker,24,color,true);
            Fill(new Rect(left+tag+19,772,2,26),new Color(1,1,1,.49f));
            Text(new Rect(left+tag+41,749,width+10,71),line,36,cream,true);
        }

        // Exercise the same menu, real-time 3D sequence, replay and handoff as a player.
        void QueuePreview()
        {
            var args=Environment.GetCommandLineArgs();
            bool film=Array.IndexOf(args,"-flightFilm")>=0;
            if(film||Array.IndexOf(args,"-crashCheck")>=0)
            {
                recording=true;
                Application.runInBackground=true;
                city.StartCoroutine(RecordLanding(film));
            }
        }
        IEnumerator RecordLanding(bool film)
        {
            var folder=Path.Combine(Application.temporaryCachePath,film?"CourierFilm":"CourierCheck");
            Directory.CreateDirectory(folder);
            var frame=new WaitForEndOfFrame();
            Application.targetFrameRate=-1;
            Time.captureFramerate=30;
            yield return null;
            yield return frame;
            enterFade=0;
            for(int i=0;i<16;i++)yield return null;
            yield return frame;
            void Save(string file)
            {
                var capture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                capture.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                File.WriteAllBytes(Path.Combine(folder,file+".png"),capture.EncodeToPNG());
                Destroy(capture);
            }
            Save("title");
            BeginStory(true);
            int total=Mathf.CeilToInt(FlightLength*30);
            for(int i=0;i<total;i++)
            {
                if(!film&&i%12!=0&&i!=139&&i!=189)continue;
                elapsed=i/30f;
                yield return null;
                yield return frame;
                Save("flight"+i.ToString("000"));
            }
            if(film)city.DumpFlightAudio(folder);
            Finish();
            yield return null;
            if(State!=ScreenState.Title||city.FrontEnd!=this)Debug.LogError("Landing replay failed");
            BeginStory(false);
            elapsed=3;
            yield return null;
            Skip();
            Skip();
            yield return null;
            yield return null;
            yield return frame;
            Save("play");
            if(!city.FrontEnd&&city.Stage==0)Debug.Log("Landing check finished");
            else Debug.LogError("Landing handoff failed");
            Application.Quit();
        }
    }
}
