Shader "Melt Antarctica/Glacial Ice"
{
    Properties { _BaseColor("Ice tint",Color)=(.2,.7,.9,.8) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            struct V { float4 positionCS:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            V vert(A a) { V o; o.world=TransformObjectToWorld(a.positionOS.xyz); o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);return o; }
            half4 frag(V i):SV_Target {
                float3 n=normalize(i.normal);float rim=pow(1-saturate(dot(n,normalize(_WorldSpaceCameraPos-i.world))),3);
                float light=saturate(dot(n,normalize(float3(-.4,.8,.2))));
                float vein=pow(saturate(sin(i.world.y*21+i.world.x*3)),22)*.14;
                return half4(_BaseColor.rgb*(.55+light*.6)+rim*.5+vein,_BaseColor.a+rim*.15);
            }
            ENDHLSL
        }
    }
}
