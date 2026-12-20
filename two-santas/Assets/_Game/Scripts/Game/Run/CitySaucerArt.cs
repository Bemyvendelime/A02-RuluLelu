using UnityEngine;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        Transform saucerRotor;

        // Local +Z is the nose. Leave the deck clear for two pilots at (+/- .67, .53, .3).
        Transform BuildSaucer(Transform parent)
        {
            var ship=ClueRoot(parent,"North Pole Express",V.zero);
            saucerRotor=ClueRoot(ship,"Navigation lights",V.zero);
            var teal=new Fragments();
            var ivory=new Fragments();
            var red=new Fragments();
            var trim=new Fragments();
            var gold=new Fragments();
            var glass=new Fragments();
            var light=new Fragments();
            var rotor=new Fragments();
            V Radial(float turn)
            {
                float theta=turn*(2*Mathf.PI);
                return new V(Mathf.Sin(theta),0,Mathf.Cos(theta));
            }

            const int sides=32;
            for(int i=0;i<sides;i++)
            {
                V a=Radial((float)i/sides),b=Radial((float)(i+1)/sides);
                void Band(Fragments f,float r,float y,float s,float h)
                {
                    f.Quad(a*r+V.up*y,a*s+V.up*h,b*s+V.up*h,b*r+V.up*y);
                }

                // A swept windscreen falls away at the nose. Return the inside to
                // the floor so the cockpit also reads as a hollow from overhead.
                V Lip(V d)
                {
                    float rear=.5f*(1-d.z);
                    return d*(1.48f-.22f*rear)+V.up*(.84f+.56f*rear);
                }
                V crownA=Lip(a),crownB=Lip(b);
                V innerA=crownA-a*.064f,innerB=crownB-b*.064f;
                V deck=V.up*.53f,footA=deck+a*1.49f,footB=deck+b*1.49f;
                trim.Tri(deck,footA,footB);
                trim.Quad(footA,innerA,innerB,footB);
                ivory.Quad(innerA,crownA,crownB,innerB);
                V topA=crownA-V.up*.036f,topB=crownB-V.up*.036f;
                trim.Quad(crownA,topA,topB,crownB);
                V baseA=a*1.60f+V.up*.65f,baseB=b*1.60f+V.up*.65f;
                glass.Quad(topA,baseA,baseB,topB);
                // Two pairs of glints on the curved glass, clear of the pilots.
                if(i==3||i==4||i==19||i==20)
                {
                    V Glint(float u,float v)=>V.Lerp(V.Lerp(baseA,baseB,u),V.Lerp(topA,topB,u),v)
                        +(a+b+V.up)*.006f;
                    float w=i%2==1?.38f:.15f;
                    light.Quad(Glint(.11f,.13f),Glint(.11f+w,.13f),Glint(.47f+w,.88f),Glint(.47f,.88f));
                }

                // A parcel ribbon runs across both halves of the hull.
                int panel=i%(sides/2);
                bool stripe=panel==0||panel==15;
                bool wing=panel>=5&&panel<=10;
                Band(gold,1.60f,.65f,1.67f,.63f);
                Band(trim,1.67f,.63f,1.71f,.585f);
                Band(stripe?red:wing?ivory:teal,1.71f,.585f,2.55f,.285f);
                Band(stripe?red:teal,2.55f,.285f,2.68f,.21f);
                Band(teal,2.68f,.21f,2.88f,.21f);
                Band(ivory,2.88f,.21f,3,.115f);
                Band(ivory,3,.115f,3,.073f);
                Band(teal,3,.073f,2.86f,.064f);
                Band(trim,2.86f,.064f,2.86f,-.126f);
                Band(teal,2.86f,-.126f,2.98f,-.14f);
                Band(teal,2.98f,-.14f,2.91f,-.23f);
                Band(gold,2.91f,-.23f,2.82f,-.258f);
                Band(stripe?red:ivory,2.82f,-.258f,2.14f,-.45f);
                Band(stripe?red:teal,2.14f,-.45f,1.08f,-.64f);
                Band(trim,1.08f,-.64f,.85f,-.70f);
                Band(light,.85f,-.70f,.77f,-.70f);
                Band(trim,.77f,-.70f,.62f,-.60f);
                light.Tri(a*.62f-V.up*.60f,V.down*.60f,b*.62f-V.up*.60f);

                // Three recessed-looking slats on each ivory shoulder.
                if(panel==7||panel==8)
                {
                    for(int k=0;k<3;k++)
                    {
                        float r=1.90f+k*.16f,y=.597f-(r-1.71f)*(.30f/.84f);
                        Band(trim,r,y,r+.074f,y-.026f);
                    }
                }
            }

            // A raised, five-point brass star and wing insignia on the nose.
            V up=new V(0,.30f,-.84f).normalized;
            V normal=V.Cross(V.right,up);
            V badge=new V(0,.452f,2.13f);
            V Point(int k)
            {
                float theta=k*Mathf.PI*.2f;
                return badge+(V.right*Mathf.Sin(theta)+up*Mathf.Cos(theta))*(k%2==0?.333f:.158f);
            }
            for(int i=0;i<10;i++)
            {
                V p=Point(i),q=Point(i+1);
                gold.Tri(badge+normal*.115f,q,p);
                gold.Quad(p,q,q-normal*.05f,p-normal*.05f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                // Follow the facet slope around either side of the ribbon.
                for(int k=0;k<3;k++)
                {
                    float r=1.96f+.146f*k,h=.596f-(r-1.71f)*(.3f/.84f);
                    for(int j=1;j<=2;j++)
                    {
                        V left=Radial((float)s*j/sides),right=Radial((float)s*(j+1)/sides);
                        V a=j==1?V.Lerp(left,right,.20f):left;
                        V b=j==2?V.Lerp(left,right,.98f-k*.4f):right;
                        V p=a*r+V.up*h,q=a*(r+.075f)+V.up*(h-.027f);
                        V t=b*r+V.up*h,u=b*(r+.075f)+V.up*(h-.027f);
                        if(s>0)ivory.Quad(p,q,u,t);
                        else ivory.Quad(t,u,q,p);
                    }
                }
            }

            // Four short, flared engine bells. The luminous cores sit inside the nozzle rims.
            for(int j=0;j<4;j++)
            {
                V axis=Radial((j+.5f)*.25f)*1.72f;
                for(int i=0;i<10;i++)
                {
                    V a=Radial(i*.1f),b=Radial((i+1)*.1f);
                    void Shell(Fragments f,float r,float y,float s,float h)
                    {
                        f.Quad(axis+a*r+V.up*y,axis+a*s+V.up*h,axis+b*s+V.up*h,axis+b*r+V.up*y);
                    }
                    Shell(trim,.365f,-.40f,.32f,-.66f);
                    Shell(red,.32f,-.66f,.272f,-.74f);
                    Shell(trim,.272f,-.74f,.345f,-.91f);
                    Shell(gold,.345f,-.91f,.345f,-.97f);
                    Shell(trim,.345f,-.97f,.259f,-.97f);
                    Shell(light,.259f,-.97f,.22f,-.845f);
                    V core=axis-V.up*.845f;
                    light.Tri(core+b*.22f,core+a*.22f,core);
                }
            }

            // Both illuminated tracks turn as one mesh. Paired dots trail each long lamp.
            for(int j=0;j<12;j++)
            {
                float start=j/12f;
                void Lamp(float offset,float span,float halfHeight)
                {
                    V a=Radial(start+offset),b=Radial(start+offset+span);
                    V y=V.up*halfHeight,center=V.down*.031f;
                    V p=center+a*2.915f,q=center+b*2.915f;
                    V innerP=center+a*2.83f,innerQ=center+b*2.83f;
                    rotor.Quad(p+y,p-y,q-y,q+y);
                    rotor.Quad(p+y,q+y,innerQ+y,innerP+y);
                    rotor.Quad(q-y,p-y,innerP-y,innerQ-y);
                    rotor.Quad(p+y,innerP+y,innerP-y,p-y);
                    rotor.Quad(q-y,innerQ-y,innerQ+y,q+y);
                    V shelf=V.up*.216f;
                    rotor.Quad(shelf+a*2.73f,shelf+a*2.83f,shelf+b*2.83f,shelf+b*2.73f);
                }
                Lamp(0,.028f,.059f);
                Lamp(.036f,.007f,.048f);
                Lamp(.050f,.005f,.036f);
            }

            // These tints have dedicated entries in the map's material cache.
            void Finish(Fragments f,string label,Color32 tint,float metal,float gloss)
            {
                var m=f.Install(this,ship,label,tint).sharedMaterial;
                if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
                if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",gloss);
                if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",gloss);
            }
            Finish(teal,"Lagoon enamel",new Color32(18,149,151,255),.32f,.53f);
            Finish(ivory,"Porcelain fairing",new Color32(255,238,203,255),.13f,.41f);
            Finish(trim,"Midnight undercarriage",new Color32(20,43,62,255),.32f,.39f);
            Finish(red,"Express stripe",new Color32(224,39,55,255),.19f,.49f);
            Finish(gold,"Brass star",new Color32(255,185,44,255),.37f,.51f);
            Finish(glass,"Polarized windscreen",new Color32(21,88,125,255),.43f,.83f);
            var lamps=new Color32(128,250,255,255);
            var lens=light.Install(this,ship,"Ion cores",lamps);
            rotor.Install(this,saucerRotor,"Running lights",lamps);
            Backlight(lens.transform,1.15f);
            return ship;
        }
    }
}
