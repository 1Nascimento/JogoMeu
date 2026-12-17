Shader "Melt Antarctica/Frozen Landscape"
{
    Properties { _BaseColor("Tint",Color)=(1,1,1,1) _HeatSpot("Heat spot",Vector)=(0,0,0,1) _HeatAmount("Heat",Float)=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;};
            struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 color:COLOR;float fog:TEXCOORD2;};
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor,_HeatSpot;float _HeatAmount;
            CBUFFER_END
            float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
            float noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+float3(1,1,1)),f.x),f.y),f.z);}
            V vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos-i.world);
                float broad=noise(i.world*.18),grain=noise(i.world*3.4),fine=hash(floor(i.world*65));
                // Wind-packed ripples and powder grains remain readable without a white wash.
                float drift=sin(i.world.x*7.5+i.world.z*2.1+noise(i.world*.7)*5);
                float powder=noise(i.world*27),ripple=drift*.5+.5;
                float detail=grain*.5+broad*.18+powder*.17+ripple*.15;
                float3 tangent=normalize(abs(n.y)>.9?float3(1,0,0):cross(float3(0,1,0),n));
                float3 bitangent=cross(n,tangent);
                n=normalize(n+tangent*(noise((i.world+float3(.025,0,0))*27)-powder)*.24+bitangent*drift*.025);
                float snow=smoothstep(.38,.87,n.y+(broad-.5)*.27);
                float3 snowColor=lerp(float3(.44,.59,.69),float3(.82,.89,.92),detail);
                float3 iceColor=lerp(float3(.09,.28,.36),float3(.3,.58,.65),broad);
                float veins=pow(1-abs(noise(i.world*float3(.6,2.5,.6))*2-1),18)*.05;
                float3 frozen=lerp(iceColor+veins,snowColor,snow);
                float3 stone=lerp(float3(.09,.085,.075),float3(.24,.22,.18),broad*.65+grain*.35);
                float pebbles=smoothstep(.62,.8,noise(i.world*16));
                stone=lerp(stone,float3(.32,.26,.17),pebbles*.55);
                stone*=.62+grain*.48;
                frozen*=.88+broad*.16;
                float coverage=saturate(i.color.r),wet=(1-coverage);
                float3 albedo=lerp(stone,frozen,coverage);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                float direct=saturate(dot(n,sun.direction));
                float3 ambient=max(SampleSH(n),float3(.18,.22,.27));
                float3 color=albedo*(ambient*.75+sun.color*direct*sun.shadowAttenuation*.72);
                float sparkle=pow(saturate(dot(n,normalize(sun.direction+v))),snow>.5?85:42);
                color+=sparkle*(.07+wet*.18+step(.995,fine)*.7*snow)*sun.color*sun.shadowAttenuation;
                float rim=pow(1-saturate(dot(n,v)),5)*.055*coverage;color+=float3(.32,.65,.73)*rim;
                float heat=saturate(1-distance(i.world,_HeatSpot.xyz)/max(.2,_HeatSpot.w))*_HeatAmount*coverage;
                float shimmer=.8+.2*sin(_Time.y*22+grain*8);color+=float3(.65,.25,.06)*heat*.22*shimmer;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags {"LightMode"="ShadowCaster"}
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            float4 vertShadow(float4 position:POSITION,float3 normal:NORMAL):SV_POSITION
            {
                float3 p=TransformObjectToWorld(position.xyz),n=TransformObjectToWorldNormal(normal);float4 clip=TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection));
                #if UNITY_REVERSED_Z
                clip.z=min(clip.z,UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z=max(clip.z,UNITY_NEAR_CLIP_VALUE);
                #endif
                return clip;
            }
            half4 fragShadow():SV_Target{return 0;}
            ENDHLSL
        }
    }
}
