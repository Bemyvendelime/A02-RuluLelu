using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        Transform brakeStation,brakePan,brakeHand;
        Renderer brakeRim,brakeLamp;
        readonly Transform[] pinHousings=new Transform[2],brakePins=new Transform[2];
        readonly Renderer[] pinLamps=new Renderer[2],pinBands=new Renderer[2],brakeTrace=new Renderer[8];
        float brakeReading,brakeSpeed,brakeStroke;

        // A flush, non-blocking pan. The same feather and arc as the high
        // rooftop station face the approach from the shaded side of the crest.
        void BuildBrake()
        {
            var station=brakeStation=Fixture("Downhill interlock",Brake);
            station.rotation=Quaternion.LookRotation(Downhill);
            Disk(station,Iron,V.up*.031f,2.2f,.056f).Rotate(90,0,0);
            brakePan=ClueRoot(station,"Tread",V.up*.094f);
            var rim=Disk(brakePan,Brass,V.down*.01f,2.097f,.059f);
            rim.Rotate(90,0,0);
            brakeRim=rim.GetComponent<Renderer>();
            Disk(brakePan,Gunmetal,V.zero,1.908f,.061f).Rotate(90,0,0);
            BootPrints(brakePan,Enamel,true);
            for(int i=0;i<16;i++)
            {
                var rot=Quaternion.Euler(0,i*22.5f,0);
                Bar(brakePan,Steel,rot*V.forward*.825f+V.up*.008f,new V(.075f,.019f,.157f))
                    .localRotation=rot*Quaternion.Euler(0,28,0);
            }

            var post=new V(-1.06f,0,.98f);
            Bar(station,Iron,post+V.up*.86f,new V(.15f,1.72f,.15f));
            Bar(station,Steel,post+V.up*.157f,new V(.235f,.313f,.221f));
            Bar(station,Brass,post+V.up*.31f,new V(.262f,.072f,.24f));
            var head=ClueRoot(station,"Feather dial",post+V.up*1.66f);
            head.localRotation=Quaternion.Euler(11,-19,0);
            Disk(head,Iron,V.zero,1.492f,.212f);
            Disk(head,Jade,V.back*.03f,1.4f,.051f);
            Disk(head,new Color32(255,252,227,255),V.back*.046f,1.256f,.031f);
            map.Art.Part(head,"Graduations",divisions,Iron,V.back*.058f,V.one);
            map.Art.Part(head,"Light",DialStrip("Release",0,100),Jade,V.back*.063f,V.one);
            map.Art.Part(head,"Heavy",DialStrip("Hold",100,200),Brass,V.back*.063f,V.one);
            var mark=Bar(head,Palette.Red,V.up*.52f+V.back*.081f,new V(.058f,.421f,.025f));
            LightCue(mark.GetComponent<Renderer>(),warning);
            brakeHand=ClueRoot(head,"Needle",V.back*.119f);
            Bar(brakeHand,Iron,V.up*.167f,new V(.052f,.66f,.028f));
            map.Art.Part(brakeHand,"Tip",map.Art.Cone,Iron,V.up*.451f,new V(.098f,.139f,.037f));
            Disk(head,Iron,V.back*.151f,.192f,.065f);
            Disk(head,Brass,V.back*.176f,.118f,.029f);
            BrakeFeather(head,new V(0,-.372f,-.087f),1);
            Bar(head,Iron,V.down*.824f,new V(.66f,.213f,.139f));
            brakeLamp=Bar(head,Brass,new V(0,-.824f,-.079f),new V(.57f,.132f,.033f)).GetComponent<Renderer>();

            // Stop short of the first painted downhill chevron.
            for(int k=0;k<brakeTrace.Length;k++)
            {
                float t=k/(brakeTrace.Length-1f);
                V at=Brake+Downhill*(.91f+1.48f*t)-Across*(.775f+1.38f*t);
                if(!Physics.Raycast(at+V.up,V.down,out var hit,3,1,QueryTriggerInteraction.Ignore))continue;
                var socket=ClueRoot(station,"Lane marker",station.InverseTransformPoint(hit.point));
                socket.rotation=Quaternion.LookRotation(V.ProjectOnPlane(Downhill,hit.normal),hit.normal);
                Disk(socket,Iron,V.up*.04f,.192f,.048f).Rotate(90,0,0);
                var lamp=Disk(socket,Brass,V.up*.053f,.129f,.028f);
                lamp.Rotate(90,0,0);
                brakeTrace[k]=lamp.GetComponent<Renderer>();
            }
            for(int i=0;i<2;i++)BuildBrakePin(i);
            station.gameObject.SetActive(false);
        }

        void BrakeFeather(Transform parent,V at,float size)
        {
            var seal=ClueRoot(parent,"Feather",at);
            seal.localScale=V.one*size;
            seal.Rotate(0,0,-35);
            Bar(seal,Iron,V.zero,new V(.037f,.369f,.025f));
            for(int s=-1;s<=1;s+=2)
            for(int k=0;k<3;k++)
                Bar(seal,Iron,new V(.053f*s,.073f*k-.046f,0),new V(k==2?.094f:.137f,.046f,.023f))
                    .Rotate(0,0,s*32);
        }

        // Downhill faces back towards the island, so local right is -Across.
        // Each pin sits on its own barrier and follows it when the pair scatters.
        void BuildBrakePin(int i)
        {
            int sign=2*i-1;
            var mount=pinHousings[i]=ClueRoot(barricades[i],"Lock cylinder",new V(sign*.78f,2.37f,-.174f));
            Bar(mount,Iron,V.down*.246f,new V(1.214f,.32f,.456f));
            Bar(mount,Gunmetal,V.zero,new V(1.06f,.535f,.506f));
            for(int end=-1;end<=1;end+=2)
                Bar(mount,Brass,V.right*(end*.467f),new V(.134f,.612f,.586f));
            Bar(mount,Iron,V.back*.264f,new V(.775f,.409f,.086f));
            pinLamps[i]=Bar(mount,Brass,V.back*.317f,new V(.711f,.342f,.04f)).GetComponent<Renderer>();
            BrakeFeather(mount,V.back*.363f,.87f);
            var pin=brakePins[i]=ClueRoot(mount,"Sliding bolt",V.zero);
            pin.localRotation=Quaternion.Euler(0,sign*90,0);
            Disk(pin,Silver,V.zero,.368f,.883f);
            Disk(pin,Iron,V.forward*.817f,.427f,.075f);
            pinBands[i]=Disk(pin,Brass,V.forward*.655f,.383f,.13f).GetComponent<Renderer>();
            mount.gameObject.SetActive(false);
        }

        void StepBrake()
        {
            bool active=Stage==Descent;
            if(brakeStation.gameObject.activeSelf!=active)
            {
                brakeStation.gameObject.SetActive(active);
                foreach(var mount in pinHousings)mount.gameObject.SetActive(active);
                brakeReading=brakeSpeed=brakeStroke=0;
            }
            if(!active)return;
            int rider=BrakeRider;
            bool open=BrakeHeld;
            float load=rider<0?0:Kg(rider);
            if(!RoadOpen)brakeReading=Mathf.SmoothDamp(brakeReading,load,ref brakeSpeed,.083f);
            brakeHand.localRotation=DialAngle(brakeReading);
            float top=.094f-.049f*(RoadOpen?1:Mathf.Clamp01(brakeReading/100));
            brakePan.localPosition=V.up*top;
            Material signal=open?mint:rider>=0?warning:amber;
            LightCue(brakeRim,signal);
            LightCue(brakeLamp,signal);
            brakeStroke=Mathf.MoveTowards(brakeStroke,open?1:0,Time.deltaTime*4.8f);
            float slide=Mathf.SmoothStep(0,.444f,brakeStroke);
            for(int i=0;i<2;i++)
            {
                brakePins[i].localPosition=V.right*((1-2*i)*slide);
                LightCue(pinLamps[i],open?mint:warning);
                LightCue(pinBands[i],open?mint:warning);
            }
            int pulse=(int)(Time.unscaledTime*10)%(brakeTrace.Length+3);
            for(int k=0;k<brakeTrace.Length;k++)
                if(brakeTrace[k])LightCue(brakeTrace[k],open||pulse==k||pulse==k+1?signal:plainPaint);
        }
    }
}
