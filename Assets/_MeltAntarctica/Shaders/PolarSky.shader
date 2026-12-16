Shader "Melt Antarctica/Polar Sky"
{
    SubShader
    {
        Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V {float4 position:SV_POSITION;float3 dir:TEXCOORD0;};
            V vert(float4 vertex:POSITION) {V o;o.position=UnityObjectToClipPos(vertex);o.dir=vertex.xyz;return o;}
            half4 frag(V i):SV_Target
            {
                float3 d=normalize(i.dir);float horizon=saturate(d.y);
                float3 color=lerp(float3(.36,.53,.64),float3(.015,.05,.14),pow(horizon,.45));
                float sun=pow(saturate(dot(d,normalize(float3(-.5,.2,.65)))),180);
                color+=float3(1,.58,.25)*sun*.7;
                float arc=.32+.075*sin(d.x*8+d.z*3)+.025*sin(d.x*23+_Time.y*.08);
                float band=exp(-abs(d.y-arc)*42)*smoothstep(-.3,.6,d.z);
                float folds=.45+.55*pow(sin(d.x*65+d.z*12)*.5+.5,3);
                color+=lerp(float3(.04,.55,.32),float3(.22,.12,.5),saturate((d.y-arc)*13))*band*folds*.55;
                float stars=step(.9988,frac(sin(dot(floor(d.xz*700),float2(12.9898,78.233)))*43758.5453))*smoothstep(.25,.7,d.y);
                return half4(color+stars*.5,1);
            }
            ENDHLSL
        }
    }
}
