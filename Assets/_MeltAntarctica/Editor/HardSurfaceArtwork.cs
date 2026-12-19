using System.IO;
using UnityEditor;
using UnityEngine;

namespace MeltAntarctica.Editor
{
    // Bakes the worn industrial finishes used by machines, robots, drones, vehicles and hand tools.
    // One tile covers 2 m of surface (HardSurface.UV): pressed panels with seams and rivets, access hatches,
    // chipped paint showing bare steel, scratches, grime streaks running down from seams, orange-peel paint.
    // Colour is baked into the albedo (materials stay white), metallic/AO/smoothness share one mask.
    public static class HardSurfaceArtwork
    {
        const string Folder="Assets/_MeltAntarctica/Resources/Automation/";
        enum Kind{Paint,Steel,Rubber}
        struct Finish{public string name;public Color paint;public Kind kind;public float wear;public int size;public Finish(string n,Color c,Kind k,float w,int s){name=n;paint=c;kind=k;wear=w;size=s;}}
        static readonly Finish[] finishes={
            new Finish("Yellow",new Color(.88f,.43f,.06f),Kind.Paint,1f,1024),
            new Finish("White",new Color(.78f,.8f,.79f),Kind.Paint,.8f,1024),
            new Finish("Teal",new Color(.05f,.25f,.3f),Kind.Paint,.9f,1024),
            new Finish("Dark",new Color(.1f,.12f,.135f),Kind.Paint,1.25f,1024),
            new Finish("Red",new Color(.52f,.07f,.04f),Kind.Paint,1f,1024),
            new Finish("Steel",new Color(.6f,.62f,.64f),Kind.Steel,1f,1024),
            new Finish("Rubber",new Color(.052f,.054f,.058f),Kind.Rubber,1f,512)};

        [MenuItem("Melt Antarctica/Bake Hard Surface Artwork")]
        public static void Bake()
        {
            foreach(var f in finishes)Bake(f);
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();Debug.Log("HARD_SURFACE_ARTWORK baked "+finishes.Length);
        }

        // ---- noise -------------------------------------------------------------------------------------------
        static float Hash(int x,int y,int seed){unchecked{uint a=(uint)(x*73856093^y*19349663^seed*83492791);a=(a^(a>>13))*1274126177;a^=a>>16;return a/4294967295f;}}
        static float Value(float x,float y,int periodX,int periodY,int seed)
        {
            int x0=Mathf.FloorToInt(x),y0=Mathf.FloorToInt(y);float fx=x-x0,fy=y-y0;fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy);
            int WX(int i)=>((i%periodX)+periodX)%periodX;int WY(int i)=>((i%periodY)+periodY)%periodY;
            float a=Hash(WX(x0),WY(y0),seed),b=Hash(WX(x0+1),WY(y0),seed),c=Hash(WX(x0),WY(y0+1),seed),d=Hash(WX(x0+1),WY(y0+1),seed);
            return Mathf.Lerp(Mathf.Lerp(a,b,fx),Mathf.Lerp(c,d,fx),fy);
        }
        // Tileable fractal noise in [0,1]; u,v in [0,1), base = cells across the tile.
        static float Fbm(float u,float v,int baseCells,int octaves,int seed,float stretchV=1)
        {
            float sum=0,amp=.5f,norm=0;int cu=baseCells,cv=Mathf.Max(1,Mathf.RoundToInt(baseCells*stretchV));
            for(int o=0;o<octaves;o++){sum+=amp*Value(u*cu,v*cv,cu,cv,seed+o*31);norm+=amp;amp*=.5f;cu*=2;cv*=2;}
            return sum/norm;
        }

        // ---- panel layout (fractions of the 2 m tile) ---------------------------------------------------------
        static readonly float[] rows={0f,.27f,.58f,.8f};
        static readonly float[][] columns={new[]{0f,.42f,.71f},new[]{.15f,.55f,.9f},new[]{0f,.33f,.64f},new[]{.22f,.6f,.83f}};
        static readonly Vector4[] hatches={new Vector4(.22f,.33f,.36f,.47f),new Vector4(.47f,.06f,.63f,.2f),new Vector4(.4f,.85f,.56f,.96f)};
        static float Wrapped(float d)=>Mathf.Min(Mathf.Abs(d),1-Mathf.Abs(d));
        static int Row(float v){int r=0;for(int i=0;i<rows.Length;i++)if(v>=rows[i])r=i;return r;}
        // Distance (tile units) to the nearest seam, the seam's orientation, and distance below the seam above.
        static float Seam(float u,float v,out bool horizontal,out float below)
        {
            float best=1;horizontal=true;below=1;
            foreach(float r in rows){float d=Wrapped(v-r);if(d<best){best=d;horizontal=true;}float dv=Mathf.Repeat(r-v,1);if(dv<below)below=dv;}
            foreach(float c in columns[Row(v)]){float d=Wrapped(u-c);if(d<best){best=d;horizontal=false;}}
            return best;
        }

        static void Bake(Finish f)
        {
            int n=f.size;float px=1f/n;var albedo=new Color[n*n];var height=new float[n*n];var mask=new Color[n*n];
            var rng=new System.Random(f.name.GetHashCode());
            // Scratches: short straight strokes, mostly horizontal, rasterised once.
            var scratch=new float[n*n];int strokes=f.kind==Kind.Rubber?40:f.kind==Kind.Steel?260:Mathf.RoundToInt(150*f.wear);
            for(int s=0;s<strokes;s++){float x=(float)rng.NextDouble()*n,y=(float)rng.NextDouble()*n,len=12+(float)rng.NextDouble()*(f.kind==Kind.Steel?160:90),ang=((float)rng.NextDouble()-.5f)*(rng.NextDouble()<.7?.9f:3.1f),power=.35f+(float)rng.NextDouble()*.65f;
                for(float t=0;t<len;t+=.5f){int ix=((int)(x+Mathf.Cos(ang)*t)%n+n)%n,iy=((int)(y+Mathf.Sin(ang)*t)%n+n)%n;float fade=Mathf.Sin(t/len*Mathf.PI);scratch[iy*n+ix]=Mathf.Max(scratch[iy*n+ix],power*fade);}}
            Color bare=new Color(.5f,.52f,.53f);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=x*px,v=y*px;int i=y*n+x;
                float grain=Hash(x,y,7)-.5f;
                float mottle=Fbm(u,v,4,4,11)-.5f,dirt=Fbm(u,v,6,5,23),micro=Fbm(u,v,128,2,41)-.5f;
                Color col;float metallic,smooth,h=0,ao=1;
                if(f.kind==Kind.Rubber){
                    float pores=Fbm(u,v,96,3,5);h=pores*.6f+micro*.4f;
                    float dust=Mathf.Clamp01((dirt-.45f)*2.2f)*.5f,scuff=scratch[i]*.6f;
                    col=f.paint*(.92f+mottle*.25f+grain*.06f);col=Color.Lerp(col,new Color(.34f,.32f,.3f),dust*.45f);col=Color.Lerp(col,new Color(.11f,.11f,.115f),scuff);
                    metallic=0;smooth=Mathf.Clamp01(.2f+scuff*.25f-dust*.12f+grain*.04f);
                    albedo[i]=col;height[i]=h;mask[i]=new Color(metallic,1,0,smooth);continue;
                }
                float seam=Seam(u,v,out bool horizontal,out float below)*n; // pixels
                float groove=Mathf.Clamp01(1-seam/1.6f),bevel=Mathf.Clamp01(1-(seam-1.6f)/4f);
                h-=groove*1.2f+bevel*.25f;ao*=1-.42f*Mathf.Exp(-seam/5f);
                // Rivets along horizontal seams of rows 1 and 3, 9 px each side, every 36 px.
                float rivet=0;
                foreach(int r in new[]{1,3}){float rv=rows[r];foreach(float side in new[]{-1f,1f}){float cy=(rv*n+side*10);float dy=Wrapped((y-cy)/n)*n;float cx=Mathf.Round(x/36f)*36f;float dx=x-cx;float d=Mathf.Sqrt(dx*dx+dy*dy);if(d<4.2f)rivet=Mathf.Max(rivet,Mathf.Sqrt(1-(d/4.2f)*(d/4.2f)));}}
                // Access hatches: inset groove outline and four hex screws.
                float hatch=0,screw=0;
                foreach(var hz in hatches){float dl=(u-hz.x)*n,dr=(hz.z-u)*n,db=(v-hz.y)*n,dt=(hz.w-v)*n;if(dl>-2&&dr>-2&&db>-2&&dt>-2){float edge=Mathf.Min(Mathf.Min(Mathf.Abs(dl),Mathf.Abs(dr)),Mathf.Min(Mathf.Abs(db),Mathf.Abs(dt)));hatch=Mathf.Max(hatch,Mathf.Clamp01(1-edge/1.4f));
                        foreach(float cx in new[]{hz.x*n+9,hz.z*n-9})foreach(float cy in new[]{hz.y*n+9,hz.w*n-9}){float d=Mathf.Max(Mathf.Abs(x-cx),Mathf.Abs(y-cy)*.87f+Mathf.Abs(x-cx)*.5f);if(d<5)screw=Mathf.Max(screw,1-d/5);}}}
                h-=hatch*1.1f;h+=rivet*1.3f+screw*1.1f;ao*=1-.3f*hatch-.25f*Mathf.Clamp01(screw*3)*(1-screw);
                // Chipped paint: strongest along seams, hatch edges and fasteners.
                float edgeWear=Mathf.Exp(-seam/9f)+hatch*.8f+rivet*.6f+screw*.5f;
                float chipNoise=Fbm(u,v,24,4,61);
                float chip=f.kind==Kind.Steel?0:Mathf.Clamp01((edgeWear*.55f*f.wear+chipNoise*.9f+(Fbm(u,v,7,3,77)-.5f)*.5f-.98f)*9f);
                float rim=f.kind==Kind.Steel?0:Mathf.Clamp01((edgeWear*.55f*f.wear+chipNoise*.9f+(Fbm(u,v,7,3,77)-.5f)*.5f-.9f)*9f)*(1-chip);
                // Grime runs down from seams and fasteners (v grows upwards on walls).
                float streak=Fbm(u,v,48,3,91,.12f);float run=Mathf.Exp(-below*n/120f)*Mathf.Clamp01((streak-.42f)*2.6f);
                float grime=Mathf.Clamp01(run*.8f+Mathf.Clamp01((dirt-.55f)*2f)*.5f+(1-ao)*.6f);
                if(f.kind==Kind.Steel){
                    float brush=Fbm(u,v,6,6,101,24f)-.5f,heat=Mathf.Clamp01((Fbm(u,v,5,3,113)-.62f)*4f);
                    col=f.paint*(1+brush*.18f+mottle*.12f+grain*.05f);col=Color.Lerp(col,new Color(.4f,.37f,.36f),heat*.25f);
                    col=Color.Lerp(col,col*1.25f,scratch[i]*.6f);col=Color.Lerp(col,new Color(.2f,.19f,.18f),grime*.45f);
                    metallic=.95f;smooth=Mathf.Clamp01(.58f+brush*.25f+scratch[i]*.1f-grime*.3f+grain*.03f);h+=brush*.15f+micro*.08f;
                }else{
                    col=f.paint*(1+mottle*.09f+grain*.025f+micro*.04f);
                    Color primer=f.paint*.55f+new Color(.05f,.05f,.05f)*.45f;
                    col=Color.Lerp(col,primer,rim*.8f);
                    Color metal=bare*(.85f+chipNoise*.3f);col=Color.Lerp(col,metal,chip);
                    float scr=scratch[i]*(1-chip);col=Color.Lerp(col,Color.Lerp(col*1.35f,bare,.4f),scr*.55f);
                    col=Color.Lerp(col,new Color(.16f,.14f,.12f),grime*.5f);
                    metallic=Mathf.Lerp(0,.9f,chip)+scr*.25f;
                    smooth=Mathf.Clamp01(.5f+micro*.12f-grime*.28f+chip*.05f+grain*.03f);
                    h+=micro*.18f-chip*.35f-rim*.12f;
                }
                col=col*Mathf.Lerp(1,ao,.55f);col.a=1;albedo[i]=col;height[i]=h;mask[i]=new Color(Mathf.Clamp01(metallic),ao,0,smooth);
            }
            var normals=new Color[n*n];float strength=f.kind==Kind.Rubber?1.2f:1.6f;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){int xl=(x+n-1)%n,xr=(x+1)%n,yd=(y+n-1)%n,yu=(y+1)%n;
                float dx=(height[y*n+xl]-height[y*n+xr])*strength,dy=(height[yd*n+x]-height[yu*n+x])*strength;var nn=new Vector3(dx,dy,1).normalized;normals[y*n+x]=new Color(nn.x*.5f+.5f,nn.y*.5f+.5f,nn.z*.5f+.5f,1);}
            string prefix=Folder+f.name;
            Write(prefix+"-base.png",albedo,n,false,false);Write(prefix+"-normal.png",normals,n,true,true);Write(prefix+"-mask.png",mask,n,true,false);
            var material=AssetDatabase.LoadAssetAtPath<Material>(prefix+".mat");
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Polar automation "+f.name,enableInstancing=true};AssetDatabase.CreateAsset(material,prefix+".mat");}
            material.color=Color.white;material.SetColor("_BaseColor",Color.white);
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"-base.png"));
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"-normal.png"));material.SetFloat("_BumpScale",1);material.EnableKeyword("_NORMALMAP");
            var maskTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"-mask.png");
            material.SetTexture("_MetallicGlossMap",maskTexture);material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",1);material.SetFloat("_Metallic",1);
            material.SetTexture("_OcclusionMap",maskTexture);material.SetFloat("_OcclusionStrength",1);material.EnableKeyword("_OCCLUSIONMAP");
            material.SetTextureScale("_BaseMap",Vector2.one);material.enableInstancing=true;EditorUtility.SetDirty(material);
        }
        static void Write(string path,Color[] pixels,int n,bool linear,bool normal)
        {
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,false,linear);texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!linear;importer.alphaSource=normal?TextureImporterAlphaSource.None:TextureImporterAlphaSource.FromInput;
            importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=8;importer.mipmapEnabled=true;importer.maxTextureSize=n;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
        }
    }
}
