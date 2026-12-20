using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        Transform mailSignals,callerMail,stationMail,mailMismatch;

        // Each side carries the same envelope fold, so both cameras see
        // the same mark even when the players face opposite directions.
        Transform MailMark(Transform parent)
        {
            var mark=ClueRoot(parent,"Dispatch parcel",V.zero);
            Bar(mark,Iron,V.zero,new V(.486f,.347f,.486f));
            Bar(mark,Brass,V.up*.18f,new V(.441f,.019f,.441f));
            for(int n=0;n<4;n++)
            {
                var side=ClueRoot(mark,"Mail",V.zero);
                side.localRotation=Quaternion.Euler(0,n*90,0);
                var stamp=Bar(side,Brass,V.back*.247f,new V(.43f,.29f,.012f));
                LightCue(stamp.GetComponent<Renderer>(),amber);
                for(int s=-1;s<=1;s+=2)
                    Bar(side,Iron,new V(s*.102f,.046f,-.259f),new V(.264f,.04f,.02f))
                        .Rotate(0,0,s*37);
            }
            return mark;
        }

        void BuildSignal()
        {
            mailSignals=Fixture("Cookie dispatch",V.zero);
            callerMail=MailMark(mailSignals);
            callerMail.localScale=V.one*.88f;

            // The right balance stands just outside the pan. Leave the
            // entire scale, including the red index, in view below the mail.
            V crown=Pad(1)+Across*1.24f+Forward*1.02f+V.up*3.19f;
            var post=ClueRoot(mailSignals,"Receiving station",crown);
            post.rotation=Quaternion.LookRotation(Forward);
            stationMail=MailMark(post);
            stationMail.localScale=V.one*1.42f;
            mailMismatch=ClueRoot(post,"Wrong carrier",V.right*.81f);
            for(int s=-1;s<=1;s+=2)
            {
                Bar(mailMismatch,Iron,V.zero,new V(.662f,.165f,.098f)).Rotate(0,0,s*45);
                var stroke=Bar(mailMismatch,Palette.Red,V.back*.06f,new V(.565f,.095f,.036f));
                stroke.Rotate(0,0,s*45);
                LightCue(stroke.GetComponent<Renderer>(),warning);
            }
            mailSignals.gameObject.SetActive(false);
        }

        void StepSignal()
        {
            if(!mailSignals)return;
            bool show=Stage==Inspection&&!CargoLoaded&&Caller>=0;
            if(mailSignals.gameObject.activeSelf!=show)mailSignals.gameObject.SetActive(show);
            if(!show)return;

            float time=Time.unscaledTime;
            float lift=.058f*Mathf.Sin(time*3.9f);
            var turn=Quaternion.Euler(0,12*Mathf.Sin(time*2.2f),0);
            callerMail.position=actors[Caller].transform.position+V.up*((IsBelly(Caller)?1.04f:1.59f)+lift);
            callerMail.rotation=Quaternion.LookRotation(Forward)*turn;
            stationMail.localPosition=V.up*lift;
            stationMail.localRotation=turn;
            bool wrong=occupant[1]>=0&&occupant[1]!=Caller;
            if(mailMismatch.gameObject.activeSelf!=wrong)mailMismatch.gameObject.SetActive(wrong);
            if(wrong)mailMismatch.localScale=V.one*(1+.135f*Mathf.Sin(time*9));
        }
    }
}
