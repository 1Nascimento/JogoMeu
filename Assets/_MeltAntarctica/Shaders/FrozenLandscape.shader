Shader "Melt Antarctica/Frozen Landscape"
{
    Properties { _BaseColor("Ice tint",Color)=(.3,.65,.8,1) }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;};
            struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 color:COLOR;float fog:TEXCOORD2;};
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            V vert(A a) {V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal);float3 v=normalize(_WorldSpaceCameraPos-i.world);
                float light=.42+.58*saturate(dot(n,normalize(float3(-.45,.8,-.3))));
                float ripple=sin(i.world.x*.7+sin(i.world.z*.24)*3)*sin(i.world.z*.6)*.025;
                float snow=smoothstep(.45,.9,n.y)*(.68+.15*sin(i.world.x*.15+i.world.z*.11));
                float3 ice=lerp(float3(.12,.37,.54),float3(.78,.89,.94),snow)+ripple;
                float layers=pow(saturate(sin(i.world.y*2.8+sin(i.world.x*.08))),14)*.045*(1-snow);
                ice+=layers+pow(1-saturate(dot(n,v)),4)*.09;
                float3 rock=float3(.085,.13,.16)+ripple;
                float3 color=lerp(rock,ice,i.color.r)*light;
                float spec=pow(saturate(dot(reflect(-normalize(float3(-.45,.8,-.3)),n),v)),55)*.18*i.color.r;
                return half4(MixFog(color+spec,i.fog),1);
            }
            ENDHLSL
        }
    }
}
