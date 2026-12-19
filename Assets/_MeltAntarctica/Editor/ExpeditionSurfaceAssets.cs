using System.IO;
using UnityEditor;
using UnityEngine;
namespace MeltAntarctica.Editor
{
    public static class ExpeditionSurfaceAssets
    {
        [MenuItem("Melt Antarctica/Refine Glacial Surface")]
        public static void Build(){
            FrozenSurfaceAssets.Ensure();const int size=512;const string folder="Assets/_MeltAntarctica/Resources/FrozenSurface";string path=folder+"/GlacialStress.png";
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,true);var pixels=new Color[size*size];var fractures=new float[size*size];var rng=new System.Random(73541);
            // Open, branching stress fractures. Their masks encode depth and
            // roughness rather than drawing closed polygonal plates.
            for(int crack=0;crack<12;crack++){
                float x=(float)rng.NextDouble()*size,y=(float)rng.NextDouble()*size,angle=(float)rng.NextDouble()*Mathf.PI*2;int length=55+rng.Next(210);
                for(int step=0;step<length;step++){angle+=((float)rng.NextDouble()-.5f)*.26f;x+=Mathf.Cos(angle);y+=Mathf.Sin(angle);for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){int px=((Mathf.RoundToInt(x)+dx)%size+size)%size,py=((Mathf.RoundToInt(y)+dy)%size+size)%size;float mask=Mathf.Exp(-(dx*dx+dy*dy)*.9f)*Mathf.Sin((step+1f)/(length+1)*Mathf.PI);fractures[py*size+px]=Mathf.Max(fractures[py*size+px],mask);}}
            }
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=x/(float)size,v=y/(float)size;float strata=.5f+.5f*Mathf.Sin(v*Mathf.PI*12+Mathf.Sin(u*Mathf.PI*4)*.55f);float compression=.5f+.5f*Mathf.Sin(v*Mathf.PI*4+u*Mathf.PI*2);float crack=fractures[y*size+x];float bubbles=Mathf.Pow(Mathf.Clamp01(Mathf.Sin(u*157.08f)*Mathf.Sin(v*194.78f)),28)*.22f;
                pixels[y*size+x]=new Color(crack,bubbles+Mathf.Pow(strata,12)*.09f,.2f+compression*.26f+crack*.3f,.6f-crack*.12f+strata*.008f);
            }
            texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.sRGBTexture=false;importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/FrozenLayers.mat");material.SetTexture("_IceDetail",AssetDatabase.LoadAssetAtPath<Texture2D>(path));material.SetColor("_IceColor",new Color(.12f,.49f,.72f));material.SetFloat("_SnowThreshold",.16f);material.SetFloat("_LayerBlend",.008f);material.SetFloat("_IceSmoothness",.61f);material.SetFloat("_IceRoughnessVariation",.3f);material.SetFloat("_FissureStrength",.8f);material.SetFloat("_IceRelief",.38f);material.SetFloat("_IceScale",.24f);EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();Debug.Log("EXPEDITION_SURFACE_BUILT "+material.GetTexture("_IceDetail").name);
        }
    }
}
