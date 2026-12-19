using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace MeltAntarctica.Editor
{
    public static class BetaBuilder
    {
        const string Scene="Assets/_MeltAntarctica/Scenes/Beta.unity";
        [MenuItem("Melt Antarctica/Generate Beta World")]
        public static void Generate()
        {
            Directory.CreateDirectory("Assets/_MeltAntarctica/Scenes");Directory.CreateDirectory("Assets/_MeltAntarctica/ScriptableObjects");AssetDatabase.Refresh();
            if(AssetDatabase.LoadAssetAtPath<CryosphereSettings>("Assets/_MeltAntarctica/Resources/Cryosphere.asset")==null)AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CryosphereSettings>(),"Assets/_MeltAntarctica/Resources/Cryosphere.asset");
            CommandAssets.Build();FrozenSurfaceAssets.Ensure();AutomationAssets.Ensure();ThermalVehicleAssets.Ensure();
            var catalog=AssetDatabase.LoadAssetAtPath<EquipmentCatalog>("Assets/_MeltAntarctica/ScriptableObjects/Equipment.asset");
            if(catalog==null) {catalog=ScriptableObject.CreateInstance<EquipmentCatalog>();AssetDatabase.CreateAsset(catalog,"Assets/_MeltAntarctica/ScriptableObjects/Equipment.asset");}
            if(!File.Exists(Scene)) {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var game=new GameObject("Melt Antarctica — Beta").AddComponent<BetaGame>();game.catalog=catalog;
                EditorSceneManager.SaveScene(scene,Scene);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            var pipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if(pipeline==null) {foreach(string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset")) {var p=AssetDatabase.GUIDToAssetPath(guid);if(!p.Contains("Mobile")){pipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(p);break;}}}
            if(pipeline!=null)GraphicsSettings.defaultRenderPipeline=pipeline;
            PlayerSettings.companyName="Operation Thaw";PlayerSettings.productName="Melt Antarctica";PlayerSettings.bundleVersion="0.6.0";
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            AssetDatabase.SaveAssets();Debug.Log("BETA_GENERATED "+Scene);
        }
        [MenuItem("Melt Antarctica/Generate Main Menu")] public static void Menu()=>Generate();
        [MenuItem("Melt Antarctica/Generate Equipment")] public static void Equipment()=>Generate();
        [MenuItem("Melt Antarctica/Setup Multiplayer")] public static void Networking()=>Debug.Log("Built-in authoritative TCP LAN: port "+LanSession.Port+", max 4 players. No paid service required.");
        [MenuItem("Melt Antarctica/Validate Project")]
        public static void Validate()
        {
            if(Application.unityVersion!="6000.7.0f1")throw new Exception("Unity version mismatch");
            if(Shader.Find("Melt Antarctica/Glacial Ice")==null)throw new Exception("Missing ice shader");
            if(GraphicsSettings.defaultRenderPipeline==null)throw new Exception("URP not configured");
            Debug.Log("PROJECT_VALIDATED Unity="+Application.unityVersion);
        }
        [MenuItem("Melt Antarctica/Run Tests")] public static void Tests()=>BetaTests.Run();
        [MenuItem("Melt Antarctica/Build Windows Beta")]
        public static void Build()
        {
            Generate();Validate();BetaTests.Run();
            // Reference representative materials so URP can strip unused Lit variants.
            // Always-including the entire Lit shader would inflate builds drastically.
            Directory.CreateDirectory("Assets/_MeltAntarctica/Resources");AssetDatabase.Refresh();
            foreach(string shaderName in new[]{"Universal Render Pipeline/Lit","Universal Render Pipeline/Particles/Unlit"}) {
                string materialPath="Assets/_MeltAntarctica/Resources/"+(shaderName.EndsWith("Lit")?"WorldLit":"Vapor")+".mat";
                if(AssetDatabase.LoadAssetAtPath<Material>(materialPath)==null)AssetDatabase.CreateAsset(new Material(Shader.Find(shaderName)),materialPath);
                if(shaderName.EndsWith("Unlit")){var vapor=AssetDatabase.LoadAssetAtPath<Material>(materialPath);BetaWorld.ConfigureVapor(vapor);EditorUtility.SetDirty(vapor);}
            }
            const string industrialPath="Assets/_MeltAntarctica/Resources/IndustrialVariant.mat";
            var industrial=AssetDatabase.LoadAssetAtPath<Material>(industrialPath);
            if(industrial==null||industrial.GetTexture("_BumpMap")==null){
                var source=IndustrialArt.Mat(2);var properties=new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"};
                var textures=new Texture[properties.Length];for(int i=0;i<properties.Length;i++)textures[i]=UnityEngine.Object.Instantiate(source.GetTexture(properties[i]));
                if(industrial==null){industrial=new Material(source);AssetDatabase.CreateAsset(industrial,industrialPath);}else industrial.CopyPropertiesFromMaterial(source);
                for(int i=0;i<properties.Length;i++){textures[i].name=properties[i];AssetDatabase.AddObjectToAsset(textures[i],industrial);industrial.SetTexture(properties[i],textures[i]);}
                EditorUtility.SetDirty(industrial);AssetDatabase.SaveAssets();
            }
            var settings=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            var so=new SerializedObject(settings);var list=so.FindProperty("m_AlwaysIncludedShaders");
            for(int i=list.arraySize-1;i>=0;i--) {
                var shader=list.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if(shader!=null&&(shader.name=="Universal Render Pipeline/Lit"||shader.name=="Universal Render Pipeline/Particles/Unlit")) {list.GetArrayElementAtIndex(i).objectReferenceValue=null;list.DeleteArrayElementAtIndex(i);}
            }
            foreach(string name in new[]{"Melt Antarctica/Glacial Ice","Melt Antarctica/Polar Sky","Melt Antarctica/Frozen Landscape","Melt Antarctica/World Text","Melt Antarctica/Volumetric Ice"}) {
                var shader=Shader.Find(name);bool found=false;for(int i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).objectReferenceValue==shader)found=true;
                if(!found&&shader!=null){int i=list.arraySize;list.InsertArrayElementAtIndex(i);list.GetArrayElementAtIndex(i).objectReferenceValue=shader;}
            }
            so.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Builds/Windows");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {scenes=new[]{Scene},locationPathName="Builds/Windows/MeltAntarctica.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            Directory.CreateDirectory("TestResults");File.WriteAllText("TestResults/build.txt",report.summary.result+"\nErrors: "+report.summary.totalErrors+"\nBytes: "+report.summary.totalSize);
            if(report.summary.result!=BuildResult.Succeeded||report.summary.totalErrors>0)throw new Exception("Windows build contains errors (including shader compilation)");File.Copy("Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt","Builds/Windows/LiberationSans-OFL.txt",true);Debug.Log("WINDOWS_BUILD_SUCCEEDED");
        }
    }
}
