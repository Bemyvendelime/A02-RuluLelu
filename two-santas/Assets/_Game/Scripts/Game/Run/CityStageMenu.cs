using UnityEngine;
using UnityEngine.InputSystem;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        static readonly string[] StageNames={
            "횡단보도 · 체중 나누기","공원 입구 · 쇠 발판","철문 통과",
            "분수대 · 높이 눈금","공원 벤치 · 저울","두 지붕 사이",
            "전화 부스 · 배 점프","해안 검문소","폭염 속 대교",
            "시소와 크레인","내리막 · 마지막 저울"
        };
        bool stageMenu,menuHadLock;
        float menuRate;
        int stageChoice,selectedStart=-1;
        Vector2 lastPointer;

        // A practice jump starts a new checkpoint with the inventory that would
        // have arrived here on the normal route. R keeps this choice.
        void SelectStage(int n)
        {
            if(n<0||n>=CityStageCount)return;
            ResetThrows();
            Stage=selectedStart=n;
            RoadOpen=roofCheckpoint=false;
            Caller=n==Inspection?0:-1;
            focus=0;
            won=expired=help=false;
            shake=clock=0;
            map.ResetFood();
            int picked=n>=Inspection?CookieTotal:n>=RelayStage?4:n>=BenchStage?2:0;
            for(int k=0;k<picked;k++)map.TakeFood(k);
            if(n==0||n==RelayStage)pool.Restore(100,100);
            else if(n>=HotBridge)pool.Restore(150,80);
            else pool.Restore(80,120);
            SaveCheckpoint();
            ResetRoom();
            started=true;
            if(n==FountainStage)yaw[0]=yaw[1]=90;
            if(n==PhoneStage)yaw[0]=yaw[1]=-90;
            SyncCityGuestView();
        }

        static Rect StageButton(float w)=>new Rect(w-406,22,117,46);
        static Rect StageCell(float w,float h,int i)
            =>new Rect(w*.5f-359+(i/6)*365,h*.5f-171+(i%6)*62,353,52);
        static Vector2 MenuPointer(out float w,out float h)
        {
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            w=Screen.width/scale;h=Screen.height/scale;
            if(Mouse.current==null)return new Vector2(-1,-1);
            Vector2 p=Mouse.current.position.ReadValue()/scale;
            return new Vector2(p.x,h-p.y);
        }
        void OpenStageMenu()
        {
            if(stageMenu||Cutscene)return;
            stageChoice=Stage;
            stageMenu=true;
            craneInput=default;
            if(gearMotor)gearMotor.Stop();
            menuRate=Time.timeScale;
            Time.timeScale=0;
            menuHadLock=Cursor.lockState==CursorLockMode.Locked;
            FreeMouse();
            lastPointer=MenuPointer(out _,out _);
            link?.SetCutscene(true);
            for(int i=0;i<2;i++)controls[i].next=default;
            if(siren&&siren.isPlaying)siren.Pause();
        }
        void CloseStageMenu(bool jump)
        {
            if(!stageMenu)return;
            stageMenu=false;
            Time.timeScale=menuRate;
            if(jump)SelectStage(stageChoice);
            else if(siren&&HeatActive)siren.UnPause();
            link?.SetCutscene(false);
            if(!tour&&(jump||menuHadLock))
            {
                Cursor.lockState=CursorLockMode.Locked;
                Cursor.visible=false;
            }
            music.PlayOneShot(tap,.43f);
        }

        bool ReadStageMenu()
        {
            var keys=Keyboard.current;
            Vector2 p=MenuPointer(out float w,out float h);
            bool clicked=Mouse.current?.leftButton.wasPressedThisFrame==true;
            bool toggle=keys?.mKey.wasPressedThisFrame==true;
            if(!stageMenu)
            {
                if(!toggle&&!(clicked&&Cursor.lockState!=CursorLockMode.Locked&&StageButton(w).Contains(p)))return false;
                OpenStageMenu();
                return true;
            }
            if(toggle||keys?.escapeKey.wasPressedThisFrame==true)
            {
                CloseStageMenu(false);
                return true;
            }
            if(keys!=null)
            {
                if(keys.upArrowKey.wasPressedThisFrame)stageChoice=(stageChoice+11)%12;
                if(keys.downArrowKey.wasPressedThisFrame)stageChoice=(stageChoice+1)%12;
                if(keys.leftArrowKey.wasPressedThisFrame||keys.rightArrowKey.wasPressedThisFrame)
                    stageChoice=(stageChoice+6)%12;
                if(keys.enterKey.wasPressedThisFrame||keys.numpadEnterKey.wasPressedThisFrame)
                {
                    CloseStageMenu(stageChoice<CityStageCount);
                    return true;
                }
            }
            if(clicked||p!=lastPointer)
            {
                lastPointer=p;
                for(int i=0;i<=CityStageCount;i++)
                {
                    if(!StageCell(w,h,i).Contains(p))continue;
                    stageChoice=i;
                    if(clicked)CloseStageMenu(i<CityStageCount);
                    break;
                }
            }
            return true;
        }

        void DrawStageButton(float w)
        {
            Rect b=StageButton(w);
            bool hover=Cursor.lockState!=CursorLockMode.Locked&&b.Contains(MenuPointer(out _,out _));
            if(hover)Paint(b,Honey);
            Type(b,"M   구간 선택",16,hover?Ink:Cream);
        }
        void DrawStageMenu(float w,float h)
        {
            float x=w*.5f,y=h*.5f;
            GUI.DrawTexture(new Rect(0,0,w,h),pill,ScaleMode.StretchToFill,true,0,
                new Color(.01f,.025f,.024f,.60f),0,0);
            Paint(new Rect(x-385,y-265,770,530),Cream);
            Paint(new Rect(x-385,y-265,770,80),Ink);
            GiftIcon(x-333,y-225,1.12f);
            Type(new Rect(x-305,y-252,133,54),"구간 선택",27,Cream);
            Type(new Rect(x+92,y-245,267,41),"방향키로 이동    ·    Enter로 시작",16,Honey,false);
            Color rule=new Color32(205,198,176,255);
            Paint(new Rect(x-.5f,y-160,1,340),rule);
            for(int i=0;i<=CityStageCount;i++)
            {
                bool active=stageChoice==i,back=i==CityStageCount;
                var r=StageCell(w,h,i);
                var fg=active?Cream:Ink;
                if(active)Paint(r,Ruby);
                if(i%6!=5)Paint(new Rect(r.x+12,r.yMax+5,r.width-24,1),rule);
                if(back)
                {
                    Type(r,"Esc   이어서 하기",18,active?Cream:Pine);
                    continue;
                }
                Type(new Rect(r.x+10,r.y+8,44,36),$"{i+1:00}",17,active?Honey:Pine);
                style.alignment=TextAnchor.MiddleLeft;
                Type(new Rect(r.x+68,r.y,226,52),StageNames[i],18,fg);
                style.alignment=TextAnchor.MiddleCenter;
                if(i==Stage)Type(new Rect(r.xMax-62,r.y,54,52),"현재",15,active?Cream:Ruby);
            }
            Type(new Rect(x-355,y+205,710,40),
                Remote?"선택한 구간에서 두 플레이어가 함께 다시 시작해요":"선택한 구간의 체중과 쿠키로 새로 시작해요",16,Pine,false);
        }
    }
}
