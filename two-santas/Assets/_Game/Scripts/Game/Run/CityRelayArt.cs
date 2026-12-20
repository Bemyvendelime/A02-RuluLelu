using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // The roof boxes already support both players. These thin maintenance
        // decks dress the gap between the flat collision tops and the eaves.
        sealed class RelayInstrument
        {
            public Transform pan,needle;
            public Renderer rim;
            public float reading,load;
        }
        readonly RelayInstrument[] relayScales=new RelayInstrument[2];
        readonly Renderer[] relayDots=new Renderer[19];
        Transform relayTrail;

        void BuildRelayArt()
        {
            float height=StairwellTop.y-HighPad.y;
            var stairwell=Fixture("Rooftop stairwell",StairwellTop-V.up*(height*.5f));
            stairwell.gameObject.AddComponent<BoxCollider>().size=new V(4.95f,height,4.95f);
            for(int lane=0;lane<2;lane++)
            {
                bool high=lane==0;
                int side=high?1:-1;
                var station=Fixture(high?"Feather station":"Weight station",high?HighPad:LowPad);
                var deck=ClueRoot(station,"Eave grating",V.right*(high?.09f:-.24f));
                float span=high?3.18f:3.76f;
                Bar(deck,Iron,V.down*.088f,new V(span,.198f,2.86f));
                Bar(deck,Gunmetal,V.up*.011f,new V(span-.09f,.016f,2.71f));
                for(int s=-1;s<=1;s+=2)
                {
                    Bar(deck,Brass,V.forward*(s*1.352f),new V(span,.062f,.092f));
                    Bar(deck,Steel,new V(0,-.19f,1.18f*s),new V(span,.14f,.12f));
                    Bar(deck,Iron,new V(side*.26f,-.7f,1.18f*s),new V(2.21f,.139f,.12f))
                        .Rotate(0,0,side*26);
                }
                for(int k=-4;k<=4;k++)
                    Bar(deck,Brass,new V(side*(span*.5f-.15f),.027f,.292f*k),new V(.232f,.019f,.136f))
                        .Rotate(0,side*28,0);

                var scale=relayScales[lane]=new RelayInstrument();
                Disk(station,Iron,V.up*.043f,2.19f,.047f).Rotate(90,0,0);
                scale.pan=ClueRoot(station,"Spring pan",V.up*.112f);
                scale.pan.localRotation=Quaternion.Euler(0,side*90,0);
                var rim=Disk(scale.pan,Brass,V.down*.009f,2.078f,.055f);
                rim.Rotate(90,0,0);
                scale.rim=rim.GetComponent<Renderer>();
                Disk(scale.pan,Gunmetal,V.zero,1.86f,.047f).Rotate(90,0,0);
                BootPrints(scale.pan,Enamel,true);
                BuildRelayDial(station,scale,side);
            }

            // Space the lamps by distance, including the steep descent.
            relayTrail=Fixture("Parcel trajectory",V.zero);
            const int steps=64;
            var lengths=new float[steps+1];
            V previous=RelayArc(0);
            for(int k=1;k<=steps;k++)
            {
                V next=RelayArc(k/(float)steps);
                lengths[k]=lengths[k-1]+V.Distance(previous,next);
                previous=next;
            }
            int sample=1;
            for(int i=0;i<relayDots.Length;i++)
            {
                float length=lengths[steps]*(i+1)/(relayDots.Length+1);
                while(sample<steps&&lengths[sample]<length)sample++;
                float t=(sample-1+Mathf.InverseLerp(lengths[sample-1],lengths[sample],length))/steps;
                var bead=map.Art.Part(relayTrail,"Signal",map.Art.Ball,Brass,RelayArc(t),V.one*.1f);
                relayDots[i]=bead.GetComponent<Renderer>();
            }
            relayTrail.gameObject.SetActive(false);
        }

        void BuildRelayDial(Transform station,RelayInstrument scale,int side)
        {
            bool high=side==1;
            float target=high?LightLoad:120;
            var foot=new V(side*.84f,0,1.13f);
            Bar(station,Iron,foot+V.up*.61f,new V(.103f,1.22f,.115f));
            Bar(station,Brass,foot+V.up*.178f,new V(.15f,.19f,.17f));
            var face=ClueRoot(station,high?"Feather":"Weight",foot+V.up*1.28f);
            face.localRotation=Quaternion.Euler(18,side*22,0);
            face.localScale=V.one*.84f;
            Disk(face,Iron,V.zero,1.492f,.212f);
            Disk(face,high?Jade:Brass,V.back*.03f,1.4f,.051f);
            Disk(face,Enamel,V.back*.046f,1.256f,.031f);
            map.Art.Part(face,"Graduations",divisions,Iron,V.back*.058f,V.one);
            var band=DialStrip("Safe range",high?0:target,high?target:200);
            map.Art.Part(face,"Safe range",band,Jade,V.back*.063f,V.one);
            Quaternion index=DialAngle(target);
            Bar(face,Palette.Red,index*V.up*.514f+V.back*.082f,new V(.062f,.345f,.027f))
                .localRotation=index;
            scale.needle=ClueRoot(face,"Needle",V.back*.115f);
            scale.needle.localRotation=DialAngle(0);
            Bar(scale.needle,Iron,V.up*.188f,new V(.05f,.562f,.027f));
            map.Art.Part(scale.needle,"Point",map.Art.Cone,Iron,V.up*.458f,new V(.082f,.13f,.034f));
            Disk(face,Brass,V.back*.157f,.178f,.056f);

            var seal=ClueRoot(face,"Seal",new V(0,-.355f,-.087f));
            if(high)
            {
                seal.Rotate(0,0,-35);
                Bar(seal,Iron,V.zero,new V(.032f,.365f,.02f));
                for(int s=-1;s<=1;s+=2)
                for(int k=0;k<3;k++)
                    Bar(seal,Iron,new V(.053f*s,.073f*k-.046f,0),new V(k==2?.094f:.137f,.048f,.019f))
                        .Rotate(0,0,s*32);
            }
            else
            {
                Disk(seal,Iron,V.up*.083f,.202f,.02f);
                Disk(seal,Enamel,V.up*.083f+V.back*.01f,.104f,.019f);
                Bar(seal,Iron,V.down*.053f,new V(.32f,.174f,.032f));
                Bar(seal,Iron,V.down*.137f,new V(.38f,.042f,.032f));
            }
        }

        void StepRelayArt()
        {
            if(!relayTrail)return;
            bool active=Stage==RelayStage;
            if(relayTrail.gameObject.activeSelf!=active)relayTrail.gameObject.SetActive(active);
            if(!active)return;
            for(int lane=0;lane<2;lane++)
            {
                int rider=RoofRider(lane);
                float kg=rider<0?0:Kg(rider);
                var scale=relayScales[lane];
                bool correct=lane==0?kg<=LightLoad:kg>=120;
                LightCue(scale.rim,GiftReady?mint:rider<0?amber:correct?mint:warning);
                float top=(rider>=0||GiftReady) ? .058f : .112f;
                scale.pan.localPosition=V.MoveTowards(scale.pan.localPosition,V.up*top,Time.deltaTime*.44f);
                if(!GiftReady||rider>=0)scale.load=kg;
                scale.reading=Mathf.MoveTowards(scale.reading,scale.load,Time.deltaTime*355);
                scale.needle.localRotation=DialAngle(Mathf.Clamp(scale.reading,0,200));
            }

            // Demonstrate both directions, then follow the parcel itself.
            float pulse=Mathf.PingPong(Time.unscaledTime*.68f,1)*(relayDots.Length-1);
            bool inFlight=Relaying;
            for(int k=0;k<relayDots.Length;k++)
            {
                var dot=relayDots[k];
                float glow=Mathf.Clamp01(1-Mathf.Abs(pulse-k)*.39f);
                Material ink=RelayCaught||GiftReady?mint:amber;
                if(inFlight)
                {
                    glow=0;
                    V spot=dot.transform.position;
                    foreach(var parcel in parcels)
                        if(parcel.relay)glow=Mathf.Max(glow,1-(parcel.flight.Position-spot).sqrMagnitude*.28f);
                    ink=glow>.08f?mint:plainPaint;
                }
                LightCue(dot,ink);
                dot.transform.localScale=V.one*((inFlight?.056f:.095f)+.121f*glow);
            }
        }
    }
}
