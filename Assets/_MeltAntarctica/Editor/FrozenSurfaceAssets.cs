using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MeltAntarctica.Editor
{
    // Original, tileable surface data. No downloaded artwork or random-noise albedo.
    public static class FrozenSurfaceAssets
    {
        const string Folder="Assets/_MeltAntarctica/Resources/FrozenSurface";
        static float Hash(int x,int y,int seed){unchecked{uint n=(uint)(x*374761393+y*668265263+seed*144269);n=(n^(n>>13))*1274126177;return (n^(n>>16))/4294967295f;}}
        static int Wrap(int x,int size)=>(x%size+size)%size;
        static Vector2 Site(int x,int y,int size,int seed)=>new Vector2(x+.18f+.64f*Hash(Wrap(x,size),Wrap(y,size),seed),y+.18f+.64f*Hash(Wrap(x,size),Wrap(y,size),seed+1));
        static void Cells(Vector2 p,int size,int seed,out float nearest,out float edge)
        {
            int x=Mathf.FloorToInt(p.x),y=Mathf.FloorToInt(p.y);Vector2 closest=default;nearest=float.MaxValue;
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){Vector2 a=Site(x+i,y+j,size,seed)-p;float d=a.sqrMagnitude;if(d<nearest){nearest=d;closest=a;}}
            edge=float.MaxValue;
            for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++){Vector2 a=Site(x+i,y+j,size,seed)-p,b=a-closest;if(b.sqrMagnitude>.00001f)edge=Mathf.Min(edge,Vector2.Dot((closest+a)*.5f,b.normalized));}
            nearest=Mathf.Sqrt(nearest);
        }
        static float Smooth(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
        static void Write(string name,Func<Vector2,Color> sample,int size)
        {
            string path=Folder+"/"+name+".png";if(File.Exists(path))return;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true);var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)pixels[y*size+x]=sample(new Vector2((x+.5f)/size,(y+.5f)/size));
            texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=false;importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        [MenuItem("Melt Antarctica/Create Frozen Surface Materials")]
        public static void Ensure()
        {
            Directory.CreateDirectory(Folder);
            Write("SnowGrains",uv=>{Cells(uv*24,24,17,out float grain,out float edge);float pore=1-Smooth(.06f,.27f,grain);float height=Smooth(0,.36f,edge)*(.8f+.2f*Mathf.Cos(grain*9));return new Color(height,pore,1,1);},512);
            Write("IceFissures",uv=>{
                // Jittered fracture plates, hairline scratches and sparse trapped frost.
                Vector2 warp=uv+new Vector2(Mathf.Sin(uv.y*Mathf.PI*6)*.012f,Mathf.Sin(uv.x*Mathf.PI*4)*.014f);
                Cells(warp*5,5,71,out float plate,out float edge);
                float stressField=.5f+.25f*Mathf.Sin(uv.x*Mathf.PI*6+Mathf.Sin(uv.y*Mathf.PI*4)*1.7f)+.25f*Mathf.Sin(uv.y*Mathf.PI*8+uv.x*Mathf.PI*4);
                // Discontinuous fractures instead of a closed cobblestone/mosaic network.
                float fissure=(1-Smooth(.003f,.024f,edge))*Smooth(.55f,.8f,stressField);
                float scratch=0;for(int i=0;i<14;i++){float y=Hash(i,0,311),x=Hash(i,1,311),length=.04f+Hash(i,2,311)*.12f;float dx=Mathf.Repeat(uv.x-x+.5f,1)-.5f,dy=Mathf.Repeat(uv.y-y+.5f,1)-.5f;float line=Mathf.Abs(dy-dx*.28f);scratch=Mathf.Max(scratch,(1-Smooth(.0007f,.002f,line))*(1-Smooth(length*.7f,length,Mathf.Abs(dx))));}
                Cells(uv*13,13,83,out float bubble,out float ignored);
                float band=.5f+.5f*Mathf.Sin(uv.y*Mathf.PI*6+Mathf.Sin(uv.x*Mathf.PI*4)*.7f);
                float cloud=Smooth(.68f,.98f,band)*(.5f+.5f*Mathf.Sin(uv.x*Mathf.PI*2+Mathf.Sin(uv.y*Mathf.PI*4)));
                float frost=(1-Smooth(.02f,.10f,bubble))*.38f+cloud*.28f;float stress=1-Smooth(.025f,.14f,edge);
                return new Color(Mathf.Max(fissure,scratch*.45f),frost,Mathf.Clamp01(.24f+plate*.24f+stress*.25f+frost*.3f),Mathf.Clamp01(.65f-fissure*.2f-scratch*.07f+frost*.06f+band*.015f));
            },512);
            const string path=Folder+"/FrozenLayers.mat";
            if(AssetDatabase.LoadAssetAtPath<Material>(path)==null){
                var material=new Material(Shader.Find("Melt Antarctica/Volumetric Ice")){name="FrozenLayers"};
                material.SetTexture("_SnowDetail",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/SnowGrains.png"));
                material.SetTexture("_IceDetail",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/IceFissures.png"));
                AssetDatabase.CreateAsset(material,path);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
