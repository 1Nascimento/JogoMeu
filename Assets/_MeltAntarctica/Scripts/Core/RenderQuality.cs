using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MeltAntarctica
{
    // The Quality option (Low, Medium, High, Ultra) changes the render pipeline itself: resolution scale, shadow
    // cascades and resolution, shadow distance and ambient occlusion. The settings go to a private copy of the
    // pipeline asset (and of its renderer and features), so the project's assets are never changed at runtime.
    public static class RenderQuality
    {
        public static readonly string[] Names={"Low","Medium","High","Ultra"};
        public static int Applied{get;private set;}=-1;
        static RenderPipelineAsset source,copy,original;static bool hooked;
        public static void Restore(){if(copy!=null&&QualitySettings.renderPipeline==copy)QualitySettings.renderPipeline=original;source=copy=null;Applied=-1;}
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;

        public static void Apply(int level)
        {
            level=Mathf.Clamp(level,0,3);
            var current=QualitySettings.renderPipeline??GraphicsSettings.defaultRenderPipeline;if(current==null)return;
            if(current!=copy){if(source==null)original=QualitySettings.renderPipeline;source=current;copy=Clone(current);
#if UNITY_EDITOR
                // Play mode in the editor must leave the quality settings pointing at the project's own asset.
                if(!hooked){hooked=true;UnityEditor.EditorApplication.playModeStateChanged+=state=>{if(state==UnityEditor.PlayModeStateChange.ExitingPlayMode||state==UnityEditor.PlayModeStateChange.EnteredEditMode)Restore();};}
#endif
            }
            float[] scale={.7f,.85f,1,1},distance={30,40,50,60};int[] cascades={1,2,2,4},resolution={1024,2048,2048,2048};
            Set(copy,"renderScale",scale[level]);
            if(scale[level]<1)SetEnum(copy,"upscalingFilter","FSR");else SetEnum(copy,"upscalingFilter","Auto");
            Set(copy,"shadowDistance",distance[level]);Set(copy,"shadowCascadeCount",cascades[level]);Set(copy,"mainLightShadowmapResolution",resolution[level]);
            // Screen-space ambient occlusion costs about a tenth of the frame on a mid-range card: Ultra only.
            foreach(var feature in Features(copy))if(feature!=null&&feature.GetType().Name.Contains("AmbientOcclusion"))feature.SetActive(level>=3);
            if(QualitySettings.renderPipeline!=copy)QualitySettings.renderPipeline=copy;
            Applied=level;
        }

        static RenderPipelineAsset Clone(RenderPipelineAsset asset)
        {
            var clone=UnityEngine.Object.Instantiate(asset);clone.name=asset.name+" (runtime quality)";
            if(clone.GetType().GetField("m_RendererDataList",Flags)?.GetValue(clone) is ScriptableRendererData[] list)
                for(int i=0;i<list.Length;i++){if(list[i]==null)continue;var data=UnityEngine.Object.Instantiate(list[i]);data.name=list[i].name;
                    for(int f=0;f<data.rendererFeatures.Count;f++)if(data.rendererFeatures[f]!=null){var feature=UnityEngine.Object.Instantiate(data.rendererFeatures[f]);feature.name=data.rendererFeatures[f].name;data.rendererFeatures[f]=feature;}
                    list[i]=data;}
            return clone;
        }
        static IEnumerable<ScriptableRendererFeature> Features(RenderPipelineAsset asset)
        {
            if(asset.GetType().GetField("m_RendererDataList",Flags)?.GetValue(asset) is ScriptableRendererData[] list)
                foreach(var data in list)if(data!=null)foreach(var feature in data.rendererFeatures)yield return feature;
        }
        static void Set(object target,string property,object value)
        {
            var p=target.GetType().GetProperty(property,Flags);if(p==null||!p.CanWrite)return;
            try{p.SetValue(target,Convert.ChangeType(value,p.PropertyType));}catch(Exception e){Debug.LogWarning("Quality: "+property+" "+e.Message);}
        }
        static void SetEnum(object target,string property,string value)
        {
            var p=target.GetType().GetProperty(property,Flags);if(p==null||!p.CanWrite||!p.PropertyType.IsEnum)return;
            if(Enum.IsDefined(p.PropertyType,value))p.SetValue(target,Enum.Parse(p.PropertyType,value));
        }
    }
}
