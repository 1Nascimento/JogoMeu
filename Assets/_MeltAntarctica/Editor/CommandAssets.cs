using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.TextCore.LowLevel;
namespace MeltAntarctica.Editor
{
    public static class CommandAssets
    {
        const string Root="Assets/_MeltAntarctica/Resources/CommandArt/";
        public static void Build()
        {
            AssetDatabase.Refresh();
            foreach(string file in System.IO.Directory.GetFiles(Root,"*.png")){
                var importer=(TextureImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));bool normal=file.Contains("-normal"),mask=file.Contains("-mask");
                importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!normal&&!mask;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.mipmapEnabled=!file.Contains("Screen");importer.wrapMode=file.Contains("Screen")?TextureWrapMode.Clamp:TextureWrapMode.Repeat;importer.anisoLevel=4;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            Color[] colors={new Color(.78f,.23f,.055f),new Color(.13f,.18f,.2f),new Color(.48f,.53f,.55f),new Color(.045f,.05f,.054f),new Color(.68f,.72f,.71f),new Color(.035f,.17f,.24f),new Color(.4f,.055f,.027f),new Color(.05f,.22f,.26f),new Color(.22f,.27f,.29f)};
            for(int id=0;id<colors.Length;id++){
                string path=Root+"Finish"+id+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
                string kind=id==2?"Steel":id==3?"Grip":id==8?"Deck":"Coating";m.color=colors[id];m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+kind+"-base.png"));m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+kind+"-normal.png"));m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+kind+"-mask.png"));m.SetFloat("_BumpScale",id==8?.5f:.25f);m.SetFloat("_Smoothness",1);m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_METALLICSPECGLOSSMAP");m.enableInstancing=true;EditorUtility.SetDirty(m);
            }
            string facadePath=Root+"FacadePanel.mat";var facade=AssetDatabase.LoadAssetAtPath<Material>(facadePath);
            if(facade==null){facade=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(facade,facadePath);}
            facade.color=new Color(.52f,.59f,.62f);facade.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Facade-base.png"));facade.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Facade-normal.png"));facade.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Facade-mask.png"));facade.SetFloat("_Smoothness",1);facade.SetFloat("_BumpScale",.65f);facade.EnableKeyword("_NORMALMAP");facade.EnableKeyword("_METALLICSPECGLOSSMAP");EditorUtility.SetDirty(facade);
            const string fontPath=Root+"StationSans SDF.asset";
            if(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath)==null){
                var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
                var sdf=TMP_FontAsset.CreateFontAsset(font,64,8,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
                string chars="";for(int c=32;c<256;c++)chars+=(char)c;
                sdf.TryAddCharacters(chars,out string missing);sdf.name="StationSans SDF";
                AssetDatabase.CreateAsset(sdf,fontPath);foreach(var atlas in sdf.atlasTextures)AssetDatabase.AddObjectToAsset(atlas,sdf);AssetDatabase.AddObjectToAsset(sdf.material,sdf);EditorUtility.SetDirty(sdf);AssetDatabase.SaveAssets();
            }
            if(AssetDatabase.LoadAssetAtPath<StationAudioSettings>(Root+"StationAudio.asset")==null)AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StationAudioSettings>(),Root+"StationAudio.asset");
            string screenPath=Root+"StationScreen.mat";var screen=AssetDatabase.LoadAssetAtPath<Material>(screenPath);if(screen==null){screen=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(screen,screenPath);}screen.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"StationScreen.png"));screen.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(screen);AssetDatabase.SaveAssets();
        }
    }
}
