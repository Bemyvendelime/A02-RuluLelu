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
            "분수 광장 · 희미한 소리","구덩이 탈출","두 지붕 사이",
            "전화 부스 · 배 점프","해안 검문소","폭염 속 대교",
            "시소와 크레인","내리막 · 마지막 저울"
        };
        bool stageMenu,pauseMenu,menuHadLock;
        float menuRate;
        int stageChoice,selectedStart=-1;
        Vector2 lastPointer;

        // A practice jump starts a new checkpoint with the inventory that would
        // have arrived here on the normal route. R keeps this choice.
        void SelectStage(int n)
        {
            if(n<0||n>=CityStageCount)return;
            ResetDeparture();
            ResetThrows();
            Stage=selectedStart=n;
            RoadOpen=roofCheckpoint=false;
            Caller=n==Inspection?0:-1;
            focus=0;
            won=expired=help=false;
            shake=clock=0;
            map.ResetFood();
            int picked=n>=Inspection?CookieTotal:n>=RelayStage?4:n>=PitStage?2:n>=FountainStage?1:0;
            for(int k=0;k<picked;k++)map.TakeFood(k);
            if(n==0||n==RelayStage)pool.Restore(100,100);
            else if(n>=HotBridge)pool.Restore(150,80);
            else pool.Restore(80,120);
            SaveCheckpoint();
            ResetRoom();
            started=true;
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
        void OpenStageMenu(bool pause=false)
        {
            if(stageMenu||Cutscene&&!pause)return;
            pauseMenu=pause;
            stageChoice=pause?0:Stage;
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
            PlayCitySound(clickSound,.36f);
        }
        void CloseStageMenu(bool jump)
        {
            if(!stageMenu)return;
            stageMenu=pauseMenu=false;
            Time.timeScale=menuRate;
            if(jump)SelectStage(stageChoice);
            else if(siren&&HeatActive)siren.UnPause();
            link?.SetCutscene(Cutscene);
            if(!tour&&(jump||menuHadLock))
            {
                Cursor.lockState=CursorLockMode.Locked;
                Cursor.visible=false;
            }
            PlayCitySound(jump?confirmSound:clickSound,jump?.5f:.3f);
        }

        bool ReadStageMenu()
        {
            var keys=Keyboard.current;
            Vector2 p=MenuPointer(out float w,out float h);
            bool clicked=Mouse.current?.leftButton.wasPressedThisFrame==true;
            bool toggle=keys?.mKey.wasPressedThisFrame==true;
            bool escape=keys?.escapeKey.wasPressedThisFrame==true;
            if(!stageMenu)
            {
                if(escape){OpenStageMenu(true);return true;}
                if(Cutscene)return false;
                if(!toggle&&!(clicked&&Cursor.lockState!=CursorLockMode.Locked&&StageButton(w).Contains(p)))return false;
                OpenStageMenu();
                return true;
            }
            if(escape||toggle&&!pauseMenu)
            {
                CloseStageMenu(false);
                return true;
            }
            if(pauseMenu)
            {
                ReadPauseMenu(keys,p,w,h,clicked);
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

        static Rect PauseCell(float w,float h,int row)
            =>new Rect(w*.5f-201,h*.5f-57+row*65,402,54);

        void ReadPauseMenu(Keyboard keys,Vector2 pointer,float w,float h,bool clicked)
        {
            bool confirm=false;
            int previous=stageChoice;
            if(keys!=null)
            {
                if(keys.upArrowKey.wasPressedThisFrame||keys.downArrowKey.wasPressedThisFrame||
                    keys.tabKey.wasPressedThisFrame)stageChoice=1-stageChoice;
                confirm=keys.enterKey.wasPressedThisFrame||keys.numpadEnterKey.wasPressedThisFrame;
            }
            if(clicked||pointer!=lastPointer)
            {
                lastPointer=pointer;
                for(int i=0;i<2;i++)
                {
                    if(!PauseCell(w,h,i).Contains(pointer))continue;
                    stageChoice=i;
                    confirm|=clicked;
                    break;
                }
            }
            if(stageChoice!=previous&&!confirm)PlayCitySound(clickSound,.3f);
            if(!confirm)return;
            if(stageChoice==0){CloseStageMenu(false);return;}

            // Reload the city to discard checkpoints, disconnect guests and recreate the title cast.
            menuRate=normalRate=1;
            FreeMouse();
            GetComponent<GameRoot>().ReturnToTitle();
        }

        void DrawPauseMenu(float w,float h)
        {
            float x=w*.5f,y=h*.5f;
            Paint(new Rect(x-230,y-158,460,316),Cream);
            Paint(new Rect(x-230,y-158,460,76),Ink);
            GiftIcon(x-183,y-120,1.12f);
            Type(new Rect(x-155,y-146,110,52),"일시정지",25,Cream);
            Type(new Rect(x+36,y-146,170,52),"Esc   계속하기",16,Honey);
            for(int i=0;i<2;i++)
            {
                Rect cell=PauseCell(w,h,i);
                bool selected=stageChoice==i;
                Paint(cell,selected?(i==0?Pine:Ruby):new Color32(231,225,204,255));
                Type(cell,i==0?"계속하기":"타이틀로 나가기",21,selected?Cream:Ink);
            }
            string note=link!=null?"나가면 진행 중인 게임과 친구 연결이 종료돼요":"타이틀로 나가면 현재 진행 상황은 저장되지 않아요";
            Type(new Rect(x-220,y+84,440,44),note,16,Pine,false);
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
            if(pauseMenu){DrawPauseMenu(w,h);return;}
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
