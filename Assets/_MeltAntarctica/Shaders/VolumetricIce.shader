Shader "Melt Antarctica/Volumetric Ice"
{
    Properties
    {
        [Header(Neve branca fosca)]
        _SnowColor("Cor da neve",Color)=(.9,.94,.96,1)
        _SnowDetail("Graos e poros (R relevo G poros)",2D)="gray"{}
        _SnowScale("Repeticao da neve por metro",Range(.5,5))=2
        _SnowRelief("Relevo suave da neve",Range(0,.5))=.12
        _SnowSmoothness("Suavidade da neve",Range(0,.3))=.08
        [Header(Gelo glacial opaco nao metalico)]
        _IceColor("Cor do nucleo glacial",Color)=(.065,.43,.66,1)
        _IceFrostColor("Cor das fissuras e ar aprisionado",Color)=(.57,.8,.91,1)
        _IceDetail("R fissuras G ar B rugosidade A relevo",2D)="gray"{}
        _IceScale("Repeticao do gelo por metro",Range(.1,2))=.28
        _IceRelief("Relevo das fissuras",Range(0,1))=.32
        _IceSmoothness("Suavidade base do gelo",Range(.3,.85))=.68
        _IceRoughnessVariation("Variacao de rugosidade",Range(0,.6))=.28
        _FissureStrength("Visibilidade das fissuras",Range(0,1))=.55
        [Header(Borda fisica neve gelo)]
        _SnowThreshold("Limiar da cobertura de neve",Range(.005,.2))=.025
        _LayerBlend("Largura da transicao de material",Range(.005,.08))=.012
        [HideInInspector] _HeatSpot("Heat spot",Vector)=(0,0,0,1)
        [HideInInspector] _HeatAmount("Heat",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;float3 surface:TEXCOORD0;float2 layers:TEXCOORD1;};
            struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 color:COLOR;float fog:TEXCOORD2;float3 surface:TEXCOORD3;float3 localNormal:TEXCOORD4;float coverage:TEXCOORD5;};
            TEXTURE2D(_SnowDetail);SAMPLER(sampler_SnowDetail);
            TEXTURE2D(_IceDetail);SAMPLER(sampler_IceDetail);
            CBUFFER_START(UnityPerMaterial)
            float4 _SnowColor,_IceColor,_IceFrostColor,_HeatSpot;
            float _SnowScale,_SnowRelief,_SnowSmoothness,_IceScale,_IceRelief,_IceSmoothness,_IceRoughnessVariation,_FissureStrength,_SnowThreshold,_LayerBlend,_HeatAmount;
            CBUFFER_END
            float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
            float noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+float3(1,1,1)),f.x),f.y),f.z);}
            V vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.localNormal=a.normalOS;o.surface=a.surface;o.color=a.color;o.coverage=a.layers.y>.5?a.layers.x:a.color.g;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            // Original mass coordinates follow a fragment through translation/rotation.
            // Triplanar data works on roofs, vertical cuts and cave ceilings without UV seams.
            float4 SnowData(float3 p,float3 w){return SAMPLE_TEXTURE2D(_SnowDetail,sampler_SnowDetail,p.yz*_SnowScale)*w.x+SAMPLE_TEXTURE2D(_SnowDetail,sampler_SnowDetail,p.xz*_SnowScale)*w.y+SAMPLE_TEXTURE2D(_SnowDetail,sampler_SnowDetail,p.xy*_SnowScale)*w.z;}
            float4 IceData(float3 p,float3 w){return SAMPLE_TEXTURE2D(_IceDetail,sampler_IceDetail,p.yz*_IceScale)*w.x+SAMPLE_TEXTURE2D(_IceDetail,sampler_IceDetail,p.xz*_IceScale)*w.y+SAMPLE_TEXTURE2D(_IceDetail,sampler_IceDetail,p.xy*_IceScale)*w.z;}
            float3 ReliefNormal(float3 p,float3 normal,float height)
            {
                float3 dx=ddx(p),dy=ddy(p),r1=cross(dy,normal),r2=cross(normal,dx);float determinant=dot(dx,r1);
                float3 gradient=sign(determinant)*(ddx(height)*r1+ddy(height)*r2);
                return normalize(abs(determinant)*normal-gradient+normal*1e-7);
            }
            half4 frag(V i):SV_Target
            {
                float3 geometric=normalize(i.normal),p=i.surface;
                float3 weights=pow(abs(normalize(i.localNormal)),4);weights/=max(.0001,weights.x+weights.y+weights.z);
                float4 powder=SnowData(p,weights),ice=IceData(p,weights);
                // Coverage is sampled from the remaining snow caps; thin snow is not diluted by the ice volume.
                float blend=max(_LayerBlend,clamp(fwidth(i.coverage)*.35,.002,.02));
                float snow=smoothstep(_SnowThreshold-blend,_SnowThreshold+blend,i.coverage);
                float broad=noise(p*.18),drift=powder.r;
                float3 snowAlbedo=_SnowColor.rgb*(.86+.075*broad+.035*drift+.03*powder.r-.025*powder.g);
                float compression=noise(p*float3(.23,1.2,.31));
                float3 iceAlbedo=_IceColor.rgb*(.78+broad*.22+compression*.12)*(1-ice.r*_FissureStrength*.25);
                float frost=min(.36,saturate(ice.r*_FissureStrength*.38+ice.g*.45));
                iceAlbedo=lerp(iceAlbedo,_IceFrostColor.rgb,frost);
                float3 nSnow=ReliefNormal(i.world,geometric,(powder.r-.35*powder.g)*_SnowRelief*.015);
                float3 nIce=ReliefNormal(i.world,geometric,ice.a*_IceRelief*.19);
                float3 n=normalize(lerp(nIce,nSnow,snow));
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=lerp(iceAlbedo,snowAlbedo,snow);
                surface.metallic=0; // Dielectric opaque ice, never metal, water or clear coat.
                surface.smoothness=lerp(clamp(_IceSmoothness-ice.b*_IceRoughnessVariation,.3,.8),_SnowSmoothness,snow);
                surface.normalTS=float3(0,0,1);surface.occlusion=lerp(1,.96-.05*powder.g,snow);surface.alpha=1;
                float heat=saturate(1-distance(i.world,_HeatSpot.xyz)/max(.2,_HeatSpot.w))*_HeatAmount;
                surface.emission=float3(.65,.25,.06)*heat*.18*(.8+.2*sin(_Time.y*22+broad*8));
                InputData lighting=(InputData)0;lighting.positionWS=i.world;lighting.positionCS=i.positionCS;lighting.normalWS=n;lighting.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
                lighting.shadowCoord=TransformWorldToShadowCoord(i.world);lighting.bakedGI=SampleSH(n);lighting.shadowMask=half4(1,1,1,1);lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);lighting.preExposureMultiplier=1;
                half4 result=UniversalFragmentPBR(lighting,surface,false,true,false,false,true,false,true);result.rgb=MixFog(result.rgb,i.fog);result.a=1;return result;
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
