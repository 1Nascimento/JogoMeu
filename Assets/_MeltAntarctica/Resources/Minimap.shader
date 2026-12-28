Shader "Hidden/Melt Antarctica/Minimap"
{
    // Draws the minimap in one pass: live survey (snow, ice, bare ground) turned to the player, with zone borders.
    Properties { _MainTex("Survey",2D)="black"{} _Zones("Zones",2D)="black"{} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex,_Zones;
            float4 _Centre;   // player x, z, sin and cos of the turn
            float4 _Extent;   // half size in metres
            float4 _Map;      // min x, min z, width, depth
            float4 _State;    // current zone, pulse of its leftovers
            float _Cleared[40];
            float3 Srgb(float3 c){return pow(abs(c),2.2);}
            float2 MapUv(float2 p){return (p-_Map.xy)/_Map.zw;}
            float Zone(float2 p){float2 uv=MapUv(p);if(any(uv<0)||any(uv>1))return -1;return round(tex2Dlod(_Zones,float4(uv,0,0)).r*255)-1;}
            float3 Shade(float2 p)
            {
                float2 uv=MapUv(p);float zone=Zone(p);
                if(any(uv<0)||any(uv>1))return float3(.17,.23,.28);
                float4 info=tex2Dlod(_Zones,float4(uv,0,0));float relief=saturate(.25+info.g);
                if(info.b>.75)return float3(.15,.66,.69);           // the base
                if(zone<-.5)return float3(.24,.32,.37)*relief;      // the barrier around the map
                float3 s=tex2Dlod(_MainTex,float4(uv,0,0)).rgb;
                float snow=smoothstep(.42,.56,s.r),ice=smoothstep(.09,.2,s.b-s.r)*(1-snow);
                float3 ground=float3(.38,.36,.30);
                float3 c=lerp(ground,float3(.12,.48,.70)*relief,ice);c=lerp(c,float3(.90,.95,.96)*relief,snow);
                bool here=abs(zone-_State.x)<.5;
                if(_Cleared[(int)max(0,zone)]>.5)c=lerp(c,float3(.27,.78,.62),.45*(1-snow)*(1-ice));
                else if(here)c=lerp(c,float3(1,.55,.16),_State.y*max(snow,ice));
                const float w=.55;float other=zone,mine=here?1:0,edge=0;
                float2 d[4]={float2(w,0),float2(-w,0),float2(0,w),float2(0,-w)};
                for(int i=0;i<4;i++){float n=Zone(p+d[i]);if(n>-.5&&abs(n-zone)>.5){edge=1;if(abs(n-_State.x)<.5)mine=1;}}
                if(edge>0)c=mine>0?float3(.05,.52,.55):c*.70;
                return c;
            }
            float4 frag(v2f_img i):SV_Target
            {
                float3 sum=0;
                for(int k=0;k<4;k++){
                    float2 o=(float2(k%2,k/2)-.5)*.5;float2 uv=i.uv+float2(ddx(i.uv.x),ddy(i.uv.y))*o;
                    float2 q=(uv-.5)*2*_Extent.xy;
                    sum+=Shade(_Centre.xy+float2(q.x*_Centre.w+q.y*_Centre.z,-q.x*_Centre.z+q.y*_Centre.w));
                }
                sum*=.25;
                // The interface draws in linear light without converting, so the colours above are converted here.
                return float4(Srgb(sum),1);
            }
            ENDCG
        }
    }
}
