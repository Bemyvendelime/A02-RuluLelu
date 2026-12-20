using System.Collections;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        IEnumerator ReturnToShip(bool check)
        {
            while(Cutscene)yield return null;
            VerifyCity(!won&&GiftCount==GiftTotal&&Kg(0)==115&&Kg(1)==115,
                "six gifts leave both players in control at the weighbridge");
            if(won)yield break;

            focus=0;
            V lane=V.right*.85f;
            for(int k=0;k<HomeRoute.Length-1;k++)
            {
                V point=HomeRoute[k];
                float heading=k==0?135:180;
                yaw[1]=heading;
                pitch[1]=5;
                yield return Look(heading,5,.36f);
                float length=Mathf.Max(Distance(actors[0].Feet,point),Distance(actors[1].Feet,point));
                yield return Pair(point-lane,point+lane,length/3f+2);
                VerifyCity(!Cutscene&&!won&&Distance(actors[0].Feet,point-lane)<.5f&&
                    Distance(actors[1].Feet,point+lane)<.5f,"walk home past marker "+k);
                if(check)yield return Snap("home-road"+k);
            }

            V arrival=HomeRoute[HomeRoute.Length-1];
            yield return Walk(0,arrival-lane,4);
            yield return new WaitForSeconds(.65f);
            VerifyCity(!Cutscene&&!won&&Distance(actors[0].Feet,Skid)<=5.5f&&
                Distance(actors[1].Feet,Skid)>5.5f,"one pilot at the ship must wait for the other");
            if(check)yield return Snap("home-waiting");

            // Stop the second walk on the boarding frame. The sequence can
            // freeze physics before the walker reaches its exact target.
            focus=1;
            int fps=Time.captureFramerate>0?Time.captureFramerate:30;
            int deadline=Time.frameCount+4*fps;
            var approaching=StartCoroutine(Walk(1,arrival+lane,4));
            while(!Cutscene&&!won&&Time.frameCount<deadline)yield return null;
            if(approaching!=null)StopCoroutine(approaching);
            demo[1]=default;
            VerifyCity(Cutscene&&!won&&GiftCount==GiftTotal,"second pilot starts takeoff");
            if(!Cutscene)yield break;

            bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-homeFilm")>=0;
            if(film){ExportClip(flyby);ExportClip(eject);}
            int start=Time.frameCount;
            while(!won&&Time.frameCount-start<12*fps)
            {
                int frame=Time.frameCount-start;
                if(film||check&&frame%fps==0)StartCoroutine(Snap($"takeoff-{frame:000}"));
                yield return null;
            }
            VerifyCity(won&&GiftCount==GiftTotal&&Time.frameCount-start>=6*fps,
                "departure finishes before showing the six-gift ending");
            Debug.Log($"City home complete {won} after {Time.frameCount-start} frames");
            if(check||film)yield return Snap("home-complete");
        }
    }
}
