Shader "TwoSantas/Crumb"
{
    Properties
    {
        [MainTexture] _BaseMap("Swatches",2D)="white"{}
        _Crust("Crust, relief, toast",2D)="gray"{}
        _GrainScale("Grain density",Float)=1.18
        _Strength("Surface strength",Range(0,1.4))=1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Baked crumb"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Crust); SAMPLER(sampler_Crust);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _GrainScale, _Strength;
            CBUFFER_END
            struct A {float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0;};
            struct V {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 obj:TEXCOORD1;
                float3 norm:TEXCOORD2;
                float3 localNormal:TEXCOORD3;
                float2 uv:TEXCOORD4;
                float fog:TEXCOORD5;
            };
            V vert(A a)
            {
                V o;
                o.world=TransformObjectToWorld(a.pos.xyz);
                o.clip=TransformWorldToHClip(o.world);
                o.obj=float3(a.pos.x,-a.pos.z,a.pos.y)*_GrainScale;
                o.norm=TransformObjectToWorldNormal(a.normal);
                o.localNormal=float3(a.normal.x,-a.normal.z,a.normal.y);
                o.uv=a.uv;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            float3 baked(float3 p,float3 n)
            {
                float3 w=pow(abs(n),6);
                w/=max(w.x+w.y+w.z,.0001);
                return SAMPLE_TEXTURE2D(_Crust,sampler_Crust,p.yz).rgb*w.x+
                    SAMPLE_TEXTURE2D(_Crust,sampler_Crust,p.xz).rgb*w.y+
                    SAMPLE_TEXTURE2D(_Crust,sampler_Crust,p.xy).rgb*w.z;
            }
            half4 frag(V i):SV_Target
            {
                half3 tone=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                float3 grain=baked(i.obj,i.localNormal);
                int k=(int)floor(i.uv.x*32);
                float amount=(k<=2 || k==13 || k==24) ? 1 : (k>=9&&k<=15) ? .71 :
                             (k==3||k==4||k==5||k==28) ? .34 : 0;
                amount*=_Strength;
                float3 crust=tone*max(.075,grain.r*2.04-.065)+float3(1,.54,.18)*
                    (.009+.145*grain.b+.19*max(0.,grain.r-.56));
                tone=lerp(tone,crust,amount);
                float3 n=normalize(i.norm);
                float3 dpx=ddx(i.world),dpy=ddy(i.world);
                float3 a=cross(dpy,n),b=cross(n,dpx);
                float det=dot(dpx,a);
                float3 slope=(ddx(grain.g)*a+ddy(grain.g)*b)*(sign(det)/max(abs(det),1e-9));
                n=normalize(n - .0085*amount*slope);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 lighting=SampleSH(n)+sun.color*saturate(dot(n,sun.direction))*
                    sun.distanceAttenuation*sun.shadowAttenuation;
                float3 h=SafeNormalize(sun.direction+GetWorldSpaceNormalizeViewDir(i.world));
                half sheen=pow(saturate(dot(h,n)),32)*(.012+(1-amount)*.092)*sun.shadowAttenuation;
                return half4(MixFog(tone*lighting+sheen*sun.color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
