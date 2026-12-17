using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MeltAntarctica.Editor
{
    public static class AutomationAssets
    {
        const string Folder="Assets/_MeltAntarctica/Resources/Automation";
        static bool rebakeBelt;
        static void Image(string path,Color[] pixels,int n,bool linear,bool normal=false)
        {
            if(File.Exists(path)&&!(rebakeBelt&&path.EndsWith("Belt-base.png")))return;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false,linear);texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=!linear;importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.mipmapEnabled=true;if(normal){importer.textureType=TextureImporterType.NormalMap;importer.sRGBTexture=false;}importer.SaveAndReimport();
        }
        static float Hash(int x,int y){unchecked{uint a=(uint)(x*73856093^y*19349663);a=(a^(a>>13))*1274126177;return (a^(a>>16))/4294967295f;}}
        [MenuItem("Melt Antarctica/Create Automation Artwork")]
        public static void Ensure()
        {
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            if(AssetDatabase.LoadAssetAtPath<AutomationCatalog>(Folder+"/Catalog.asset")==null)AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AutomationCatalog>(),Folder+"/Catalog.asset");
            string[] names={"White","Yellow","Teal","Steel","Rubber","Dark","Glass","Ice","Signal","Hot","Belt"};
            Color[] colors={new Color(.76f,.82f,.83f),new Color(.92f,.49f,.065f),new Color(.035f,.25f,.31f),new Color(.56f,.62f,.65f),new Color(.045f,.055f,.061f),new Color(.09f,.135f,.17f),new Color(.055f,.19f,.26f),new Color(.16f,.56f,.78f),new Color(.12f,.76f,.88f),new Color(.86f,.2f,.045f),Color.white};
            const int n=256;
            for(int k=0;k<names.Length;k++){
                string name=names[k],prefix=Folder+"/"+name;bool metal=name=="Steel",rubber=name=="Rubber"||name=="Belt",glass=name=="Glass",signal=name=="Signal"||name=="Hot";
                var basePixels=new Color[n*n];var heights=new float[n*n];var mask=new Color[n*n];var normals=new Color[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    float u=x/(float)n,v=y/(float)n,grain=(Hash(x,y)-.5f)*.016f,joint=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                    float seam=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.002f,.012f,joint)),wear=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.01f,.027f,joint));
                    float tread=Mathf.Abs(Mathf.Repeat(v*8+Mathf.Abs(u-.5f)*3,1)-.5f),groove=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.16f,tread));
                    float brushed=metal?Mathf.Sin(y*2.3f)*.018f:0,tone=.94f+grain+brushed-seam*.13f+wear*.055f;
                    if(rubber)tone=.8f+groove*.15f+grain;
                    bool arrow=name=="Belt"&&Mathf.Abs(u-.5f)<.22f&&Mathf.Abs(Mathf.Repeat(v*3-Mathf.Abs(u-.5f)*2+.5f,1)-.5f)<.035f;
                    basePixels[y*n+x]=name=="Belt"?(arrow?new Color(.85f,.51f,.11f):new Color(.045f*tone,.055f*tone,.065f*tone)):new Color(tone,tone,tone,1);
                    heights[y*n+x]=rubber?groove*.6f:seam*-.22f+grain*.6f;
                    float smooth=glass?.63f:metal?.42f:rubber?.15f:.3f;mask[y*n+x]=new Color(metal?.82f:0,0,0,smooth+grain*.3f);
                }
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){float dx=(heights[y*n+(x+n-1)%n]-heights[y*n+(x+1)%n])*.7f,dy=(heights[((y+n-1)%n)*n+x]-heights[((y+1)%n)*n+x])*.7f;Vector3 normal=new Vector3(dx,dy,1).normalized;normals[y*n+x]=new Color(normal.x*.5f+.5f,normal.y*.5f+.5f,normal.z*.5f+.5f,1);}
                Image(prefix+"-base.png",basePixels,n,false);Image(prefix+"-normal.png",normals,n,true,true);Image(prefix+"-mask.png",mask,n,true);
                if(AssetDatabase.LoadAssetAtPath<Material>(prefix+".mat")==null){
                    var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Polar automation "+name,color=colors[k],enableInstancing=true};
                    material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"-base.png"));material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"-normal.png"));material.SetFloat("_BumpScale",rubber?.65f:.3f);material.EnableKeyword("_NORMALMAP");material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"-mask.png"));material.EnableKeyword("_METALLICSPECGLOSSMAP");
                    if(signal){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",colors[k]*.7f);}AssetDatabase.CreateAsset(material,prefix+".mat");
                }
            }
            var radial=new Color[64*64];for(int y=0;y<64;y++)for(int x=0;x<64;x++){float a=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/31.5f);radial[y*64+x]=new Color(1,1,1,a*a);}
            Image(Folder+"/HotAir.png",radial,64,false);
            if(AssetDatabase.LoadAssetAtPath<Material>(Folder+"/ThermalVapor.mat")==null){var vapor=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));BetaWorld.ConfigureVapor(vapor);vapor.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/HotAir.png"));AssetDatabase.CreateAsset(vapor,Folder+"/ThermalVapor.mat");}
            for(int kind=0;kind<6;kind++)Icon(kind);AssetDatabase.SaveAssets();
        }
        [MenuItem("Melt Antarctica/Rebake Original Conveyor Artwork")]
        public static void RefineBelt(){rebakeBelt=true;try{Ensure();var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Belt.mat");material.color=Color.white;EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();}finally{rebakeBelt=false;}}
        static void Icon(int kind)
        {
            const int n=128;var pixels=new Color[n*n];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color(.035f,.075f,.1f,1);Color line=new Color(.65f,.87f,.89f),accent=new Color(.95f,.55f,.15f);
            void Stroke(int x0,int y0,int x1,int y1,Color color,int width=2){float length=Vector2.Distance(new Vector2(x0,y0),new Vector2(x1,y1));for(int j=0;j<=length*2;j++){float t=length==0?0:j/(length*2);int x=Mathf.RoundToInt(Mathf.Lerp(x0,x1,t)),y=Mathf.RoundToInt(Mathf.Lerp(y0,y1,t));for(int dy=-width;dy<=width;dy++)for(int dx=-width;dx<=width;dx++)if(x+dx>=0&&x+dx<n&&y+dy>=0&&y+dy<n)pixels[(y+dy)*n+x+dx]=color;}}
            void Rect(int x,int y,int w,int h,Color c){Stroke(x,y,x+w,y,c);Stroke(x+w,y,x+w,y+h,c);Stroke(x+w,y+h,x,y+h,c);Stroke(x,y+h,x,y,c);}
            void Circle(int x,int y,int r,Color c){for(int i=0;i<24;i++){float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;Stroke(x+Mathf.RoundToInt(Mathf.Cos(a)*r),y+Mathf.RoundToInt(Mathf.Sin(a)*r),x+Mathf.RoundToInt(Mathf.Cos(b)*r),y+Mathf.RoundToInt(Mathf.Sin(b)*r),c,1);}}
            if(kind<2){Rect(20,25,88,12,line);int count=kind==0?1:2;for(int i=0;i<count;i++){int x=kind==0?42:27+i*38;Rect(x,40,28,60,line);Stroke(x,74,x+28,74,accent);Stroke(x+14,48,x+8,61,accent);Stroke(x+8,61,x+20,61,accent);Stroke(x+20,61,x+13,70,accent);}Rect(91,42,18,28,accent);Stroke(18,50,38,50,line);}
            else if(kind==4){Stroke(16,39,112,70,line,3);Stroke(16,53,112,84,line,3);for(int i=0;i<5;i++)Circle(24+i*20,48+i*6,4,accent);Stroke(30,26,30,39,line);Stroke(99,39,99,66,line);Stroke(52,82,77,92,accent);Stroke(77,92,69,78,accent);}
            else {Rect(20,38,77,25,line);int wheels=kind==3?3:2;for(int i=0;i<wheels;i++)Circle(30+i*(wheels==3?26:52),32,10,line);if(kind==5){Rect(36,67,32,20,line);Stroke(68,76,100,84,accent,4);for(int i=0;i<3;i++)Stroke(103,76+i*10,115,79+i*10,accent,1);}else{Stroke(18,65,22,91,line);Stroke(22,91,65,91,line);Stroke(65,91,76,66,line);Stroke(87,64,104,75,accent,4);Circle(110,76,9,accent);}}
            Image(Folder+"/Icon"+kind+".png",pixels,n,false);
        }
    }
}
