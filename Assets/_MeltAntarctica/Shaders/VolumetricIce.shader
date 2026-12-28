Shader "Melt Antarctica/Volumetric Ice"
{
    Properties
    {
        [Header(Neve granulada fosca)]
        _SnowColor("Cor da neve",Color)=(.93,.95,.97,1)
        _SnowShade("Sombra fria da neve",Color)=(.72,.79,.88,1)
        _SnowDetail("Graos e poros (R relevo G poros)",2D)="gray"{}
        _SnowScale("Repeticao da neve por metro",Range(.5,5))=2
        _SnowRelief("Relevo dos graos",Range(0,.5))=.16
        _WindRipples("Ondulacoes de vento",Range(0,1))=.55
        _Sparkle("Brilho dos cristais",Range(0,2))=.9
        _SnowSmoothness("Suavidade da neve",Range(0,.3))=.1
        [Header(Gelo glacial)]
        _IceColor("Azul profundo",Color)=(.05,.36,.62,1)
        _IceShallow("Ciano raso",Color)=(.30,.72,.86,1)
        _IceFrostColor("Fissuras e bolhas",Color)=(.82,.93,.98,1)
        _IceDetail("R fissuras G ar B rugosidade A relevo",2D)="gray"{}
        _IceScale("Repeticao do gelo por metro",Range(.1,2))=.28
        _IceRelief("Relevo das fissuras",Range(0,1))=.3
        _IceSmoothness("Suavidade base do gelo",Range(.3,.92))=.8
        _IceRoughnessVariation("Variacao de rugosidade",Range(0,.6))=.22
        _FissureStrength("Visibilidade das fissuras",Range(0,1))=.7
        _BubbleAmount("Bolhas de ar",Range(0,1))=.6
        _IceDepth("Profundidade aparente",Range(0,2))=.9
        _Translucency("Translucidez aparente",Range(0,1))=.45
        [Header(Camada de neve sobre o gelo)]
        _SnowThreshold("Limiar da cobertura de neve",Range(.05,.9))=.45
        _LayerBlend("Largura da transicao de material",Range(.005,.2))=.06
        _RimFrost("Borda cristalina da camada",Range(0,1))=.7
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
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;float3 surface:TEXCOORD0;float2 layers:TEXCOORD1;float2 snowLine:TEXCOORD2;};
            struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 color:COLOR;float fog:TEXCOORD2;float3 surface:TEXCOORD3;float3 localNormal:TEXCOORD4;float coverage:TEXCOORD5;float2 snowLine:TEXCOORD6;};
            TEXTURE2D(_SnowDetail);SAMPLER(sampler_SnowDetail);
            TEXTURE2D(_IceDetail);SAMPLER(sampler_IceDetail);
            CBUFFER_START(UnityPerMaterial)
            float4 _SnowColor,_SnowShade,_IceColor,_IceShallow,_IceFrostColor;
            float _SnowScale,_SnowRelief,_WindRipples,_Sparkle,_SnowSmoothness,_IceScale,_IceRelief,_IceSmoothness,_IceRoughnessVariation,_FissureStrength,_BubbleAmount,_IceDepth,_Translucency,_SnowThreshold,_LayerBlend,_RimFrost;
            CBUFFER_END
            // Wet spots left by heat (MeltLook.cs): centre and radius, how wet each one is, and a sphere around them all.
            float4 _MeltWetSpots[16];float _MeltWetAmounts[16];float4 _MeltWetBounds;
            float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
            // Arithmetic hash (no sin): the cellular patterns call it 81 times per ice pixel.
            float3 hash3(float3 p){p=frac(p*float3(.1031,.1030,.0973));p+=dot(p,p.yxz+33.33);return frac((p.xxy+p.yxx)*p.zyx);}
            // Smooth value noise from one filtered lookup instead of eight hashes: _MeltNoise holds random values in R and the
            // same values shifted by (37,17) in G, so one bilinear sample returns two neighbouring z slices.
            TEXTURE2D(_MeltNoise);SAMPLER(sampler_MeltNoise);
            float noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);float2 uv=i.xy+float2(37,17)*i.z+f.xy;float2 rg=SAMPLE_TEXTURE2D_LOD(_MeltNoise,sampler_MeltNoise,(uv+.5)/256,0).rg;return lerp(rg.x,rg.y,f.z);}
            float Wetness(float3 world,float3 p)
            {
                float result=0;float3 away=world-_MeltWetBounds.xyz;
                [branch] if(dot(away,away)<_MeltWetBounds.w*_MeltWetBounds.w){
                    // An uneven edge, like damp soaking outwards, instead of a drawn circle.
                    float edge=(noise(p*1.3)*.65+noise(p*4.1+5.3)*.35-.5)*.5,dry=1;
                    [loop] for(int k=0;k<16;k++){float t=distance(world,_MeltWetSpots[k].xyz)/max(.01,_MeltWetSpots[k].w)+edge;dry*=1-_MeltWetAmounts[k]*(1-smoothstep(.15,1,t));}
                    result=1-dry;}
                return result;
            }
            float fbm(float3 p){return noise(p)*.55+noise(p*2.03+7.1)*.3+noise(p*4.07+3.7)*.15;}
            // Cellular distances: F1 for round air bubbles, F2-F1 for thin crack lines between cells.
            float2 cells(float3 p){float3 i=floor(p),f=frac(p);float f1=8,f2=8;
                [unroll]for(int z=-1;z<=1;z++)[unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++){float3 o=float3(x,y,z);float3 r=o+hash3(i+o)-f;float d=dot(r,r);if(d<f1){f2=f1;f1=d;}else if(d<f2)f2=d;}
                return float2(sqrt(f1),sqrt(f2));}
            V vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.localNormal=a.normalOS;o.surface=a.surface;o.color=a.color;o.coverage=a.layers.y>.5?a.layers.x:a.color.g;o.snowLine=a.snowLine;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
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
                float3 geometric=normalize(i.normal),p=i.surface,view=GetWorldSpaceNormalizeViewDir(i.world);
                float3 weights=pow(abs(normalize(i.localNormal)),4);weights/=max(.0001,weights.x+weights.y+weights.z);
                float4 powder=SnowData(p,weights);
                float blend=max(_LayerBlend,fwidth(i.coverage));
                // A ragged but continuous line between the snow band and the ice below it.
                float edgeNoise=(noise(p*float3(2.1,.7,2.1))-.5)*.18;
                float vertexSnow=smoothstep(_SnowThreshold-blend,_SnowThreshold+blend,i.coverage+edgeNoise);
                // Where the original layering is known, split snow from ice by height, per pixel: a curved, slightly
                // ragged line along the cavity wall. Vertex coverage still decides where snow is gone or was added.
                float above=p.y-i.snowLine.x+edgeNoise*1.2+(noise(p*float3(5,1.5,5))-.5)*.08;
                // The coverage gate is soft and broken up by noise: a narrow gate traced the triangles and the 1 m
                // cells along the rim of a melted hole as teeth and straight steps.
                float layered=smoothstep(-.04,.04,above)*smoothstep(.02,.42,i.coverage+edgeNoise*1.4);
                float snow=i.snowLine.y>.5?max(layered,smoothstep(.8,.92,i.coverage)):vertexSnow;
                float up=saturate(geometric.y),steep=1-up;
                float broad=fbm(p*.16);
                // Detail smaller than a pixel is skipped (it would only shimmer): fine snow grain, air bubbles, micro cracks.
                float footprint=length(fwidth(p));
                float grainFade=saturate(1.5-footprint*14),bubbleFade=saturate(2-footprint*30);

                // ---- Snow: matte, granular, cool variation, wind-packed ripples on open ground.
                // Fine grain fades out with distance so it never turns into shimmering noise.
                float3 snowAlbedo=_SnowColor.rgb;float snowHeight=0,rim=0;
                [branch] if(snow>.002)
                {
                float grains=.5,fine=.5;
                [branch] if(grainFade>0){grains=lerp(.5,noise(p*21),grainFade);fine=lerp(.5,noise(p*47),grainFade*grainFade);}
                float windPhase=dot(p.xz,float2(.83,.55))*3.1+fbm(p*.45)*5;
                float ripple=pow(.5+.5*sin(windPhase),3)*up*up*_WindRipples;
                float drift=smoothstep(.35,.75,fbm(p*float3(.35,.2,.6)));
                float strata=steep*(.5+.5*sin(p.y*9+noise(p*1.7)*3));
                float shade=saturate(broad*.45+(1-drift)*.2+strata*.25-ripple*.15);
                snowAlbedo=lerp(_SnowColor.rgb,_SnowShade.rgb,shade*.55)*(.95+.05*grains)*(1-.04*powder.g);
                snowHeight=(grains*.35+fine*.15+powder.r*.15*grainFade)*_SnowRelief*.012+ripple*.05+strata*.006;
                // Frosty crystalline rim where the snow layer ends against the ice.
                rim=snow*(1-smoothstep(0,.28,i.snowLine.y>.5?above:i.coverage-_SnowThreshold-blend))*_RimFrost;
                snowAlbedo=lerp(snowAlbedo,float3(.97,.99,1),rim*.6);
                }

                // ---- Ice: deep blue body with cracks, bubbles and striations that sit under the surface.
                float3 iceAlbedo=0;float iceHeight=0,cracksAll=0,iceEmit=0;
                [branch] if(snow<.995)
                {
                    float4 tex=IceData(p,weights);
                    float3 into=-view*_IceDepth;
                    float3 q1=p+into*.35,q2=p+into*1.1;
                    // Sparse, irregular fractures: only some cell borders crack, and the deep layer is soft.
                    float2 c0=cells(p*float3(.3,.45,.3)+fbm(p*.4)*.8),c1=cells(q1*.6);
                    float crackSurface=(1-smoothstep(0,.03,c0.y-c0.x))*smoothstep(.32,.5,noise(p*.55+4.2));
                    float crackDeep=(1-smoothstep(0,.07,c1.y-c1.x))*smoothstep(.4,.65,noise(q1*.4+9.1))*.45;
                    float micro=.023,bubbles=0;
                    [branch] if(bubbleFade>0){
                        float2 c2=cells(q2*9);
                        micro=lerp(.023,pow(1-abs(noise(float3(q1.x*7,q1.y*.8,q1.z*7))*2-1),14)*.35,bubbleFade);
                        bubbles=(1-smoothstep(.035,.09,c2.x))*step(.5,hash(floor(q2*9)))*_BubbleAmount*(.6+.4*noise(p*.9))*bubbleFade;}
                    float stria=smoothstep(.55,1,.5+.5*sin(p.y*5.5+fbm(p*float3(.6,.15,.6))*6))*.35;
                    cracksAll=saturate((crackSurface+crackDeep+micro)*_FissureStrength+tex.r*.1);
                    float ndv=saturate(dot(geometric,view));
                    float depthTone=saturate(.2+broad*.5+(1-ndv)*.2);
                    iceAlbedo=lerp(_IceColor.rgb,_IceShallow.rgb,saturate(.25+depthTone*.45+stria*.35));
                    iceAlbedo=lerp(iceAlbedo,_IceFrostColor.rgb,saturate(cracksAll*.7+bubbles*.65+tex.g*.08));
                    iceHeight=-crackSurface*_IceRelief*.03+broad*.04;
                    iceEmit=_Translucency*(.16+.4*pow(1-ndv,2))*(.7+.3*stria+.4*crackDeep);
                }

                // Meltwater fills the grain and lies smooth on the surface: less relief, darker, glossy.
                float wet=Wetness(i.world,p);snowHeight*=1-.8*wet;iceHeight*=1-.4*wet;
                float3 nSnow=ReliefNormal(i.world,geometric,snowHeight);
                float3 nIce=ReliefNormal(i.world,geometric,iceHeight);
                float3 n=normalize(lerp(nIce,nSnow,snow));
                // The film of water lies in soft uneven swells, so its shine breaks up like on real wet ground.
                float3 film=geometric;[branch] if(wet>.002){float3 w3=p*3.7;film=normalize(geometric+(float3(noise(w3),noise(w3+11.3),noise(w3+23.7))-.5)*lerp(.26,.42,snow)+(float3(noise(w3*3.1),0,noise(w3*3.1+7.9))-.5)*.1);n=normalize(lerp(n,film,wet*.85));}
                SurfaceData surface=(SurfaceData)0;
                surface.albedo=lerp(iceAlbedo,snowAlbedo,snow);
                surface.metallic=0;
                surface.smoothness=lerp(clamp(_IceSmoothness-cracksAll*.3-noise(p*.8)*_IceRoughnessVariation,.35,.9),_SnowSmoothness+rim*.12,snow);
                surface.normalTS=float3(0,0,1);surface.occlusion=lerp(1,.94-.06*powder.g,snow);surface.alpha=1;
                InputData lighting=(InputData)0;lighting.positionWS=i.world;lighting.positionCS=i.positionCS;lighting.normalWS=n;lighting.viewDirectionWS=view;
                lighting.shadowCoord=TransformWorldToShadowCoord(i.world);lighting.bakedGI=SampleSH(n);lighting.shadowMask=half4(1,1,1,1);lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);lighting.preExposureMultiplier=1;
                Light sun=GetMainLight(lighting.shadowCoord);float lit=sun.shadowAttenuation*sun.distanceAttenuation;
                // Glints: a few crystals per square metre catch the sun at the right angle.
                float3 cellId=floor(p*38);float3 facet=normalize(hash3(cellId)*2-1+n*1.5);float3 h=normalize(sun.direction+view);
                float glint=step(.93,hash(cellId+3.1))*pow(saturate(dot(facet,h)),60)*_Sparkle*(snow+rim)*(1-wet);
                // Light scattered inside the ice reads as depth instead of a flat plastic colour.
                float wrap=saturate(dot(n,sun.direction)*.5+.5);
                float3 scatter=_IceShallow.rgb*iceEmit*(1-snow)*(.35+.65*wrap*lit)*sun.color*(1-.3*wet);
                surface.albedo*=lerp(1,lerp(float3(.5,.7,.8),float3(.68,.72,.77),snow),wet);surface.smoothness=lerp(surface.smoothness,lerp(.93,.82,snow),wet);
                // The world has no reflection probe, so the film mirrors the sky colours itself.
                float3 mirror=reflect(-view,film);float graze=.1+.9*pow(1-saturate(dot(film,view)),5);
                float3 sheen=lerp(float3(.62,.72,.8),float3(.36,.5,.68),saturate(mirror.y))*graze*.8+sun.color*(pow(saturate(dot(film,h)),220)*.9+pow(saturate(dot(film,h)),28)*.16)*lit;
                surface.emission=wet*sheen+scatter+sun.color*glint*lit*.8;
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
