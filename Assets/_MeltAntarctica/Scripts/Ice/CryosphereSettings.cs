using System;
using UnityEngine;
namespace MeltAntarctica
{
    [Serializable] public class ThermalRules
    {
        public float snowResistance=1,iceResistance=4,heatPerCubicMeter=6,snowDepth=1.25f;
        public int maxFragments=48,maxFragmentCells=1024;
        public void Validate(){if(!Expedition.Finite(snowResistance)||snowResistance<.1f||snowResistance>100||!Expedition.Finite(iceResistance)||iceResistance<.1f||iceResistance>400||!Expedition.Finite(heatPerCubicMeter)||heatPerCubicMeter<.1f||heatPerCubicMeter>1000||!Expedition.Finite(snowDepth)||snowDepth<.1f||snowDepth>3||maxFragments<1||maxFragments>128||maxFragmentCells<8||maxFragmentCells>4096)throw new System.IO.InvalidDataException("Invalid thermal rules");}
    }
    [CreateAssetMenu(menuName="Melt Antarctica/Cryosphere settings")]
    public sealed class CryosphereSettings:ScriptableObject
    {
        public ThermalRules rules=new ThermalRules();
        public static ThermalRules LoadRules(){var asset=Resources.Load<CryosphereSettings>("Cryosphere");return asset==null?new ThermalRules():JsonUtility.FromJson<ThermalRules>(JsonUtility.ToJson(asset.rules));}
    }
    [Serializable] public struct FrozenMass
    {
        public float ice,snow;public float Total=>ice+snow;
        public FrozenMass(float core,float cover){ice=core;snow=cover;}
    }
    [Serializable] public class FrozenFragment
    {
        public int id,revision;public Vector3 pivot,position,velocity;public Quaternion rotation=Quaternion.identity;public bool sleeping;
        [NonSerialized]public System.Collections.Generic.Dictionary<int,FrozenMass> cells=new System.Collections.Generic.Dictionary<int,FrozenMass>();
        [NonSerialized]public string cached;[NonSerialized]public int cachedRevision=-1;[NonSerialized]int boundsRevision=-1;[NonSerialized]Bounds bounds;[NonSerialized]float radiusSquared;
        public bool Contains(Vector3 point){if(boundsRevision!=revision){bool first=true;foreach(int id in cells.Keys){var p=VolumeWorld.Center(id);if(first){bounds=new Bounds(p,Vector3.one*2);first=false;}else bounds.Encapsulate(new Bounds(p,Vector3.one*2));}radiusSquared=Mathf.Pow(bounds.extents.magnitude+Vector3.Distance(bounds.center,pivot),2);boundsRevision=revision;}return cells.Count>0&&(point-position).sqrMagnitude<=radiusSquared&&bounds.Contains(ToOriginal(point));}
        public string data;
        public float Mass {get{float sum=0;foreach(var v in cells.Values)sum+=v.Total;return sum;}}
        public Vector3 ToOriginal(Vector3 p)=>Quaternion.Inverse(rotation)*(p-position)+pivot;
        public Vector3 ToWorld(Vector3 p)=>position+rotation*(p-pivot);
        public FrozenMass Get(int id)=>cells.TryGetValue(id,out var v)?v:default;
    }
}
