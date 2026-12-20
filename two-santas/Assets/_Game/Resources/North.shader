Shader "TwoSantas/North"{
SubShader{
Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
Cull Off ZWrite Off
Pass{
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
V vert(float4 p:POSITION){ V o; o.pos=UnityObjectToClipPos(p);o.ray=p.xyz;return o; }
float hash(float2 p){float3 q=frac(p.xyx*float3(.1031,.103,.0973));q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
float4 frag(V i):SV_Target{
float3 r=normalize(i.ray);
float h=max(r.y,0.);
float3 c=lerp(float3(.13,.31,.52),float3(.009,.018,.09),smoothstep(0,.65,h));
float wave=.38+.085*sin(r.x*5+r.z*4+_Time.y*.13)+.025*sin(r.z*18+r.x*9);
float arc=h-wave;
float band=exp(-abs(arc)*10)*smoothstep(-.05,.03,arc)*(.6+.25*sin(r.x*115+r.z*80)+.15*sin(r.x*43));
c+=lerp(float3(.12,.03,.39),float3(.01,.52,.45),r.x*.5+.5)*band;
float moon=distance(r,normalize(float3(-.33,.46,.91)));
c+=float3(1,.91,.56)*(1-smoothstep(.073,.075,moon)+.22*exp(-moon*9));
float2 uv=r.xz/(h+1)*180;
float2 tile=floor(uv);float a=hash(tile);
c+=step(.91,a)*smoothstep(.19,.02,length(frac(uv)-.5))*(.4+.3*sin(a*180+_Time.y*2));
return float4(c,1);
}
ENDCG
}
}
}
