using UnityEditor;
using UnityEngine;
namespace MeltAntarctica.Editor
{
    public static class ThermalVehicleAssets
    {
        public static void Ensure(){var catalog=AssetDatabase.LoadAssetAtPath<AutomationCatalog>("Assets/_MeltAntarctica/Resources/Automation/Catalog.asset");if(catalog!=null){catalog.rules.Validate();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();}const string path="Assets/_MeltAntarctica/Resources/Automation/ThermalVehicleGlass.mat";if(AssetDatabase.LoadAssetAtPath<Material>(path)!=null)return;var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="ThermalVehicleGlass"};material.SetColor("_BaseColor",new Color(.3f,.63f,.72f,.09f));material.SetFloat("_Smoothness",.72f);material.SetFloat("_Metallic",0);material.SetFloat("_Surface",1);material.SetInt("_SrcBlend",5);material.SetInt("_DstBlend",10);material.SetFloat("_ZWrite",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;AssetDatabase.CreateAsset(material,path);AssetDatabase.SaveAssets();}
    }
}
