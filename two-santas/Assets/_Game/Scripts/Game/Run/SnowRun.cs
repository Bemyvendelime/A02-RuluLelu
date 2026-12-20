using System;
using System.Collections;
using System.IO;
using TwoSantas.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    [DefaultExecutionOrder(-150)]
    public sealed partial class SnowRun : MonoBehaviour
    {
        readonly Santa[] actors=new Santa[2];
        readonly Controls[] controls=new Controls[2];
        readonly float[] yaw={0,0};
        readonly float[] pitch={2,2};
        readonly string[] locations={"별빛 승강기","빙하 협곡","굴뚝 위의 별"};
        readonly Camera[] cams=new Camera[2];
        const float FoodKg=20f;
        readonly float[] foodGain=new float[2],foodUntil=new float[2];
        readonly float[] checkpoint=new float[2];
        int starved=-1;
        float respawn;
        float Kg(int i)=>pool.Kg((SantaId)i);
        bool Moving(int i)
        {
            var santa=actors[i];
            var v=santa.Body.linearVelocity;
            return v.x*v.x+v.z*v.z>.04f || (Mathf.Abs(v.y)>.5f&&(IslandCity||!Riding(santa,map.LiftY)));
        }
        bool Playing => !FrontEnd&&!stageMenu&&!Cutscene&&!won&&!expired&&transition<=0&&starved<0;
        public int Stage {get; private set;}
        internal bool IslandCity { get; set; }
        WinterCourse map;
        PadWatcher pads;
        MassPool pool;
        float clock,held,shake,transition;
        bool won,expired,started,help=true;
        AudioSource music;
        AudioClip tap,ring,thump,alarm,fall;
        GuestLink link;
        string error="";
        bool Remote => link!=null && link.Active;
        string ScreenshotFolder;
        bool tour;
        sealed class Controls : ISantaInput
        {
            public DeviceSantaInput device;
            public InputFrame next;
            public InputFrame Read() => next;
        }

        void Start()
        {
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            PhysicsTuning.Apply(new PhysicsTuning {reach=2.55f,angle=54,push=.48f,rise=2.45f,move=1.24f});
            pads=gameObject.AddComponent<PadWatcher>();
            music=gameObject.AddComponent<AudioSource>();
            tap=Chime(540,.22f);ring=Chime(880,.72f);thump=Chime(124,.19f);
            alarm=Chime(330,.22f);
            fall=Chime(83,1.6f);
            var sun=new GameObject("Sunlight").AddComponent<Light>();
            sun.transform.SetParent(transform);
            sun.type=LightType.Directional;
            sun.transform.rotation=IslandCity?Quaternion.Euler(48,-28,0):Quaternion.Euler(48,-38,0);
            sun.color=IslandCity?new Color(1,.97f,.88f):new Color(1,.86f,.73f);
            sun.intensity=IslandCity?1.22f:.88f;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.62f;
            sun.shadowBias=.035f;
            if(!IslandCity)WinterSky();
            else help=false;
            RenderSettings.sun=sun;

            for(int i=0;i<2;i++)
            {
                controls[i]=new Controls{ device=new DeviceSantaInput((SantaId)i,pads.Slots) };
                var cam=cams[i]=new GameObject(i==0?"Main Camera":"Guest Camera").AddComponent<Camera>();
                cam.transform.SetParent(transform);
                cam.clearFlags=CameraClearFlags.Skybox;
                cam.backgroundColor=RenderSettings.fogColor;
                cam.nearClipPlane=.025f;
                cam.farClipPlane=IslandCity?640:80;
                cam.fieldOfView=66;
                cam.allowMSAA=true;
                cam.enabled=i==0;
            }
            cams[0].tag="MainCamera";
            cams[0].gameObject.AddComponent<AudioListener>();
            NewRun();
            var args=Environment.GetCommandLineArgs();
            if(IslandCity&&Array.IndexOf(args,"-pauseCheck")>=0)StartCoroutine(InspectPauseMenu());
            if(FrontEnd)return;
            bool startFountain=Array.IndexOf(args,"-fountain")>=0;
            if(IslandCity&&(startFountain||Array.IndexOf(args,"-seesaw")>=0))
            {
                // Flush parenting of newly created rigidbodies before the first
                // checkpoint warp. Otherwise the crossing wins on physics tick one.
                Physics.SyncTransforms();
                if(startFountain)SelectStage(CityRoute.FountainStage);
                else StartAtSeesaw();
            }
            if(IslandCity&&(OpeningMenu.TakeStageShortcut()||Array.IndexOf(args,"-stageMenu")>=0))OpenStageMenu();
            bool survival=Array.IndexOf(args,"-santaSurvival")>=0;
            if(survival||Array.IndexOf(args,"-santaCapture")>=0)
            {
                tour=true;
                Application.targetFrameRate=-1;
                ScreenshotFolder=Path.Combine(Application.temporaryCachePath,survival?"SnowWeight":"SnowMotion");
                Directory.CreateDirectory(ScreenshotFolder);
                Time.captureFramerate=30;
                StartCoroutine(Capture(IslandCity?(survival?6200:720):(survival?1500:660)));
                StartCoroutine(survival?DemoSurvival():DemoWalk());
            }
            if(Array.IndexOf(args,"-santaTour")>=0)
            {
                tour=true;
                Application.targetFrameRate=-1;
                ScreenshotFolder=Path.Combine(Application.temporaryCachePath,"TwoSantasTour");
                Directory.CreateDirectory(ScreenshotFolder);
                Debug.Log("Tour path "+ScreenshotFolder);
                StartCoroutine(Tour());
            }
            if(Array.IndexOf(args,"-santaLoopback")>=0)
            {
                ToggleLink(true);
                Debug.Log("Local test "+link?.Address+" "+link?.Code);
            }
        }
        void WinterSky()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.55f,.68f,.91f);
            RenderSettings.ambientEquatorColor=new Color(.42f,.5f,.72f);
            RenderSettings.ambientGroundColor=new Color(.32f,.27f,.48f);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=14;
            RenderSettings.fogEndDistance=66;
            RenderSettings.fogColor=new Color(.24f,.42f,.65f);
            sky=new Material(Resources.Load<Shader>("North"));
            RenderSettings.skybox=sky;
        }
        static AudioClip Chime(float hz,float length)
        {
            var data=new float[(int)(44100*length)];
            for(int i=0;i<data.Length;i++)
            {
                float t=i/44100f,a=2*Mathf.PI*hz*t;
                data[i]=(.33f*Mathf.Sin(a)+.12f*Mathf.Sin(a*2.01f)+.05f*Mathf.Sin(a*3))*Mathf.Exp(-6*t/length)*Mathf.Min(1,t*300);
            }
            var clip=AudioClip.Create("Bell",data.Length,1,44100,false);
            clip.SetData(data,0);
            return clip;
        }
        void NewRun()
        {
            selectedStart=-1;
            clock=IslandCity?0:300;
            started=expired=won=false;
            if(!map)BuildWorld();
            if(IslandCity){ResetDeparture();ResetThrows();}
            Stage=0;
            pool.Restore(MassPool.StartKg,MassPool.StartKg);
            map.ResetFood();
            SaveCheckpoint();
            ResetRoom();
        }
        Material sky;
        readonly float[] followFraction={1,1};
        int focus;
        public int LocalPlayerIndex=>focus;

        // Keep both bodies in the world. Switching only routes the main controls
        // and shoulder camera, preserving each Santa's pose and look angles.
        void SelectSanta(Keyboard keys,bool remote)
        {
            int next;
            if(keys.digit1Key.wasPressedThisFrame||keys.numpad1Key.wasPressedThisFrame)next=0;
            else if(keys.digit2Key.wasPressedThisFrame||keys.numpad2Key.wasPressedThisFrame)next=1;
            else if(keys.tabKey.wasPressedThisFrame)next=1-focus;
            else return;
            if(!Playing||next==focus)return;
            if(remote)
            {
                if(IslandCity)CityNotice(0,"친구가 접속 중이에요   ·   L로 연결을 닫으면 교대할 수 있어요",2);
                return;
            }
            focus=next;
            if(IslandCity)PlayCitySound(clickSound,.35f);
            else music.PlayOneShot(tap,.38f);
            if(IslandCity&&string.IsNullOrEmpty(CityMessage(focus)))
                CityNotice(focus,focus==0?"1P  빨강 산타":"2P  초록 산타",.88f);
        }

        float nextStep;
        void BuildWorld()
        {
            map=new GameObject(IslandCity?"Island Express":"North Village").AddComponent<WinterCourse>();
            map.transform.SetParent(transform);
            map.Build(IslandCity);
            pool=IslandCity?MassPool.City():MassPool.Survival();
            if(IslandCity)BuildCity();
            for(int i=0;i<2;i++)
            {
                var a=actors[i]=Santa.Create((SantaId)i,pool,controls[i],SpawnAt(i),i==1);
                a.RollingEnabled=true;
                a.transform.SetParent(map.transform);
                a.gameObject.layer=2;
                if(IslandCity)ListenForImpact(i);
                a.Body.interpolation=RigidbodyInterpolation.Interpolate;
                a.gameObject.AddComponent<SantaVisual>().Bind(a);
                foreach(var r in a.GetComponentsInChildren<Renderer>())r.gameObject.layer=8+i;
                a.Punch.Swung+=()=>music.PlayOneShot(thump,.64f);
                a.Punch.Landed+=b=>{shake=.12f;music.PlayOneShot(tap);};
            }
            if(IslandCity)
            {
                BuildCityAudio();
                BuildGifts();
                BuildLanding();
                BuildClues();
                BuildRelayArt();
                BuildCondenser();
                BuildBrake();
                BuildSeesawArt();
                BuildCrane();
                BuildWreckage();
                BuildBridgeEffects();
                BuildSignal();
                MakeHoist(CityRoute.HoistBase,V.forward,CityRoute.HighPad.y);
            }
        }
        // Only the new sunken chamber is a legal place below the street.
        bool AboveSunkenFloor(V p)=>Stage>=CityRoute.PitStage&&p.y>-1.25f&&
            Mathf.Abs(p.x-CityRoute.Burrow.x)<CityRoute.BurrowX+.14f&&
            Mathf.Abs(p.z-CityRoute.Burrow.z)<CityRoute.BurrowZ+.14f;
        int PitSlot(int i)=>checkpoint[0]>checkpoint[1]?1-i:i;
        V SpawnAt(int i)
        {
            if(!IslandCity)return map.start+new V(i==0?-.58f:.58f,0,i==0?0:1.55f);
            if(Returning)return CityRoute.BalancePad(i)+CityRoute.Downhill*3.6f+V.up*.12f;
            if(Stage==CityRoute.PitStage)return CityRoute.Spawn(Stage,PitSlot(i));
            if(Stage==selectedStart)
            {
                float side=i==0?1:-1;
                if(Stage==1)return CityRoute.Switch+new V(-2.65f,.1f,side*.95f);
                if(Stage==CityRoute.FountainStage)return CityRoute.Burrow+new V(-.65f,.1f,side*2.52f);
                if(Stage==CityRoute.PhoneStage)return CityRoute.Phone+new V(3.8f,-4.01f,side*.95f);
                if(Stage==CityRoute.Inspection)return CityRoute.Pad(1-i)-CityRoute.Forward*3.2f+V.up*.1f;
            }
            if(Stage==CityRoute.RelayStage&&roofCheckpoint)
                return new V(i==0?32.5f:33.95f,CityRoute.HighPad.y+.08f,68.45f);
            if(Stage==CityRoute.Descent&&RoadOpen)
                return CityRoute.BalancePad(i)+CityRoute.Forward*3.8f+V.up*.12f;
            return CityRoute.Spawn(Stage,i);
        }
        bool Riding(Santa a,float h)
        {
            var pos=a.Feet;
            return Mathf.Abs(pos.x-3.6f)<1.78f && Mathf.Abs(pos.z+6)<1.78f && Mathf.Abs(pos.y-h)<.3f;
        }
        void SaveCheckpoint()
        {
            // A checkpoint returns outstanding throws and cancels temporary heat loss.
            // A minimum grant in the city would change the solution to the two scales.
            for(int i=0;i<2;i++)
                checkpoint[i]=IslandCity?Mathf.Min(MassPool.MaximumKg,Kg(i)+PendingKg(i)+pool.HeatLoss((SantaId)i))
                                        :Mathf.Max(FoodKg,Kg(i));
            map.SaveFood();
        }
        void ResetRoom()
        {
            starved=-1;
            respawn=0;
            if(IslandCity)ResetCity();
            else map.Configure(Stage);
            map.RestoreFood();
            pool.Restore(checkpoint[0],checkpoint[1]);
            for(int i=0;i<2;i++)
            {
                foodGain[i]=foodUntil[i]=0;
                controls[i].next=default;
                followFraction[i]=1;
                yaw[i]=IslandCity?CityRoute.Heading(Stage):(i==0?6:-145);
                if(IslandCity&&Stage==selectedStart&&Stage==CityRoute.FountainStage)yaw[i]=i==0?159:24;
                if(IslandCity&&Stage==CityRoute.PitStage)yaw[i]=PitSlot(i)==0?159:0;
                pitch[i]=IslandCity?CityRoute.Tilt(Stage):(i==0?4:6);
                var a=actors[i];
                a.SetState(SantaState.Normal);
                a.Body.rotation=Quaternion.identity;
                landingSpeed[i]=nextRollSound[i]=0;
                rollingSoundActive[i]=false;
                a.Teleport(SpawnAt(i));
                a.GetComponent<SantaVisual>().ResetMotion();
                a.Face(Quaternion.Euler(0,yaw[i],0)*V.forward);
                map.lit[i]=false;
            }
            held=transition=0;
            if(IslandCity)SyncCityGuestView();
        }
        void FixedUpdate()
        {
            if(!map||FrontEnd||stageMenu||Cutscene||starved>=0||won||expired)return;
            if(IslandCity)
            {
                if(Playing&&started)
                {
                    StepHeat();
                    if(CheckDeath())return;
                    CollectCookies();
                    StepThrows();
                    StepBelly();
                    StepMotionAudio();
                }
                StepCity();
                return;
            }
            if(Playing&&started)
            {
                for(int i=0;i<2;i++)
                {
                    float before=Kg(i);
                    pool.Drain((SantaId)i,Moving(i),Time.fixedDeltaTime);
                    if(before>20&&Kg(i)<=20)music.PlayOneShot(alarm,.65f);
                }
                if(CheckDeath())return;
                CollectFood();
            }
            float h=map.LiftY;
            bool aboard=Riding(actors[0],h)||Riding(actors[1],h);
            float delta=map.MoveLift(Time.fixedDeltaTime,Stage>0||(map.lit[0]&&aboard)||transition>0);
            if(Mathf.Abs(delta)<.00001f)return;
            foreach(var a in actors)
            {
                V feet=a.Feet;
                if(Mathf.Abs(feet.x-3.6f)<1.9f&&Mathf.Abs(feet.z+6)<1.9f&&
                    Mathf.Abs(feet.y-h)<.18f&&a.Body.linearVelocity.y<.4f)
                    a.Body.position+=V.up*delta;
            }
        }
        void CollectFood()
        {
            for(int index=0;index<map.FoodCount;index++)
            {
                if(!map.HasFood(index))continue;
                int eater=-1;
                float closest=.95f*.95f;
                V spot=map.FoodAt(index);
                for(int i=0;i<2;i++)
                {
                    V d=actors[i].Feet-spot;
                    if(Mathf.Abs(d.y)>1.1f||Kg(i)>MassPool.MaximumKg-1f)continue;
                    float distance=d.x*d.x+d.z*d.z;
                    if(distance<closest){closest=distance;eater=i;}
                }
                if(eater<0)continue;
                float gain=pool.Eat((SantaId)eater,FoodKg);
                if(gain<=0)continue;
                foodGain[eater]=gain;
                foodUntil[eater]=Time.time+1.6f;
                map.TakeFood(index);
                music.PlayOneShot(ring,.8f);
            }
        }
        bool CheckDeath()
        {
            if(Kg(0)>0&&Kg(1)>0)return false;
            starved=Kg(0)<=0?0:1;
            respawn=3;
            held=0;
            controls[0].next=controls[1].next=default;
            for(int i=0;i<2;i++)
                actors[i].SetState(Kg(i)<=0?SantaState.Starved:SantaState.Parked);
            music.PlayOneShot(fall);
            return true;
        }
        void FreeMouse()
        {
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }
        void OnApplicationFocus(bool hasFocus){if(!hasFocus)FreeMouse();}
        void Update()
        {
            if(FrontEnd)return;
            if(IslandCity&&!tour&&ReadStageMenu())return;
            if(Cutscene){if(departing)TickDeparture();else TickShot();return;}
            // A punch can have depleted the target during the last physics tick.
            if(Playing)CheckDeath();
            var keys=Keyboard.current;
            if(keys!=null&&keys.lKey.wasPressedThisFrame){FreeMouse();ToggleLink(false);}
            // Take a single ownership snapshot for the whole frame. A guest
            // joining midway through Update cannot drive both characters.
            bool remote=Remote;
            if(remote)focus=0;
            if(keys!=null)
            {
                if(keys.hKey.wasPressedThisFrame)help=!help;
                if(!IslandCity&&keys.escapeKey.wasPressedThisFrame)FreeMouse();
                if(!tour)SelectSanta(keys,remote);
                if(keys.rKey.wasPressedThisFrame){if(won||expired||keys.leftShiftKey.isPressed||keys.rightShiftKey.isPressed)NewRun();else ResetRoom();}
                if(!tour)
                {
                    yaw[focus]+=((keys.eKey.isPressed?1:0)-(keys.qKey.isPressed?1:0))*125*Time.deltaTime;
                    if(keys.cKey.wasPressedThisFrame){yaw[focus]=IslandCity?CityBearing(focus):0;pitch[focus]=0;}
                }
            }
            for(int i=0;i<2;i++)
            {
                var f=controls[i==focus?0:1].device.Read();
                if(i==1 && remote) { f=link.Read(out var angle,out var tilt); yaw[1]=angle;pitch[1]=tilt; }
                if(i==focus&&!tour&&Mouse.current!=null)
                {
                    var mouse=Mouse.current;
                    if(Cursor.lockState!=CursorLockMode.Locked)
                    {
                        if(mouse.leftButton.wasPressedThisFrame)
                        { Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;if(Playing)started=true; }
                    }
                    else
                    {
                        yaw[i]+=mouse.delta.ReadValue().x*.12f;
                        pitch[i]=Mathf.Clamp(pitch[i]-mouse.delta.ReadValue().y*.12f,-84,84);
                        f.Punch|=mouse.leftButton.wasPressedThisFrame;
                        f.Grab|=mouse.rightButton.wasPressedThisFrame;
                    }
                }
                if(tour)f=demo[i];
                if(IslandCity&&Playing&&Stage==CityRoute.SeesawStage&&ReadCrane(i,f))
                {
                    controls[i].next=default;
                    continue;
                }
                var heading=Quaternion.Euler(0,yaw[i],0);
                V d=heading*new V(f.Move.x,0,f.Move.y);
                f.Move=new Vector2(d.x,d.z);
                actors[i].LookHeading=heading*V.forward;
                if(Playing)
                {
                    if(IslandCity&&f.Grab)ToggleBelly(i);
                    if(IslandCity && f.Share)Toss(i);
                    else if(f.Share&&pool.TryShare(actors[i].Id))
                    {
                        actors[i].GetComponent<SantaVisual>().Swing();
                        music.PlayOneShot(ring);
                    }
                    if(f.Move.sqrMagnitude>.01f||f.Jump||f.Punch||f.Grab||f.Share)started=true;
                    if(f.Jump&&!IslandCity)music.PlayOneShot(tap,.42f);
                    controls[i].next=f;
                } else controls[i].next=default;
            }
            if(won||expired||(IslandCity&&starved>=0))return;
            if(transition>0)
            {
                transition-=Time.deltaTime;
                if(transition<=0)
                {
                    if(Stage==2)won=true;
                    else
                    {
                        map.Configure(++Stage);
                        SaveCheckpoint();
                    }
                }
                return;
            }
            if(started)clock=IslandCity?clock+Time.deltaTime:Mathf.Max(0,clock-Time.deltaTime);
            if(!IslandCity&&clock<=0){expired=true;return;}
            if(starved>=0)
            {
                respawn-=Time.deltaTime;
                if(respawn<=0)ResetRoom();
                return;
            }

            if(IslandCity&&(Stage==CityRoute.SeesawStage||Stage==CityRoute.HotBridge))
                for(int i=0;i<2;i++)
                    if(actors[i].Feet.y<=SeaLevel&&BridgeFeet(i).z> -2)RescueSwimmer(i);
            foreach(var a in actors)
                if(IslandCity ? a.Feet.y<-.55f&&!AboveSunkenFloor(a.Feet) : a.Feet.y< -9f||Mathf.Abs(a.Feet.z)>35||Mathf.Abs(a.Feet.x)>35)
                {ResetRoom();music.PlayOneShot(thump);return;}
            if(IslandCity)return;
            for(int j=0;j<2;j++)
            {
                bool ok=false;
                for(int i=0;i<2;i++)
                {
                    V v=actors[i].Feet-map.goals[j];
                    float kg=ShownKg(i);
                    bool correct=j==0?kg>=map.need[j]:kg<=map.need[j];
                    if((Stage!=0||j==0||map.LiftY>3.28f)&&correct&&Mathf.Abs(v.y)<.29f&&v.x*v.x+v.z*v.z<1.08f)ok=true;
                }
                if(ok&&!map.lit[j])music.PlayOneShot(ring);
                map.lit[j]=ok;
            }
            held=map.lit[0]&&map.lit[1]?held+Time.deltaTime:0;
            if(held>.35f){transition=1.25f;music.PlayOneShot(ring); Debug.Log("Cleared room "+(Stage+1));}
        }
        // Keep the boots in view and look just over the right shoulder.
        static readonly V ShoulderOffset=new V(.86f,0,-3.05f);
        void Follow(Camera view,int who)
        {
            if(IslandCity&&who==craneDriver)
            {
                CraneView(view);
                return;
            }
            if(view.orthographic)view.orthographic=false;
            float pit=IslandCity?BurrowView(who):0;
            float tilt=pitch[who]+(11f+26f*pit)*Mathf.Cos(pitch[who]*Mathf.Deg2Rad);
            var rotation=Quaternion.Euler(tilt,yaw[who],0);
            float kick=shake*.32f*Mathf.Sin(Time.time*95);
            V pivot=actors[who].transform.position+V.up*(.63f+kick+.32f*pit);
            V offset=rotation*(ShoulderOffset+V.back*(1.26f*pit));
            float distance=offset.magnitude;
            float clear=1;
            if(Physics.SphereCast(pivot,.18f,offset/distance,out var hit,distance,1<<0,QueryTriggerInteraction.Ignore))
                clear=Mathf.Max(0,hit.distance-.04f)/distance;

            // Retract immediately at a wall, then ease back out as it clears.
            float fraction=followFraction[who];
            fraction=clear<fraction?clear:Mathf.Lerp(fraction,clear,1-Mathf.Exp(-12f*Time.deltaTime));
            followFraction[who]=fraction;
            view.cullingMask=fraction*distance<1.05f?~(1<<(8+who)):~0;
            V eye=pivot+offset*fraction;
            if(IslandCity)view.cullingMask&=VisibleDials(eye,pivot);
            view.transform.SetPositionAndRotation(eye,rotation);
        }
        void LateUpdate()
        {
            if(IslandCity)MixCityAudio();
            if(FrontEnd){FrameLanding(FrontEnd.FlightTime);return;}
            if(departing){FrameDeparture();return;}
            shake=Mathf.Max(0,shake-Time.deltaTime);
            if(IslandCity)
            {
                for(int i=0;i<2;i++)
                    actors[i].GetComponent<SantaVisual>().Warm(HeatActive && HeatSeconds>CityRoute.WarningSeconds && !InShade(i));
                StepClues();
                StepRelayArt();
                StepCondenser();
                StepBrake();
                StepSignal();
                UpdateBridgeSpray();
                AnimateGift();
            }
            if(Cutscene)FilmGift();
            else
            {
                if(!framingCity)Follow(cams[0],focus);
                if(link!=null&&cams[1].enabled)Follow(cams[1],1);
            }
            if(IslandCity&&!stageMenu)UpdateHeatSky();
            var me=actors[focus];
            if(Playing&&Time.time>nextStep&&me.FixedInput.Move.sqrMagnitude>.15f&&Mathf.Abs(me.Body.linearVelocity.y)<.15f)
            {
                nextStep=Time.time+(me.IsRolling?2.2f/Mathf.Max(5,me.RollSpeed):.31f);
                music.PlayOneShot(thump,me.IsRolling?.26f:.12f);
            }
        }
        void OnDestroy()
        {
            if(IslandCity){DisposeLanding();DisposeHeatSky();}
            FreeMouse(); if(sky)Destroy(sky); link?.Dispose();
            DisposeGuestCapture();
            if(tap)Destroy(tap); if(ring)Destroy(ring); if(thump)Destroy(thump);
            if(alarm)Destroy(alarm); if(fall)Destroy(fall);
            if(bellySpring)Destroy(bellySpring);
            if(gearMotor)Destroy(gearMotor.clip);
            if(collapseAudio)Destroy(collapseAudio);
            if(hollow)Destroy(hollow);
            if(splashAudio)Destroy(splashAudio);
            if(steelSpring)Destroy(steelSpring);
            if(IslandCity){ClearClues();DisposeDials();}
            if(springSound)Destroy(springSound);if(boltSound)Destroy(boltSound);
            if(pill)Destroy(pill); if(font)Destroy(font);
        }
        readonly InputFrame[] demo=new InputFrame[2];
        IEnumerator Snap(string name)
        {
            yield return new WaitForEndOfFrame();
            var img=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            img.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            File.WriteAllBytes(Path.Combine(ScreenshotFolder,name+".png"),img.EncodeToPNG());
            Destroy(img);
        }
    }
}
