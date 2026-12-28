using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    [Serializable]public sealed class VolumeSnapshot
    {
        public ThermalRules rules;public int revision;public string cells;public FrozenFragment[] fragments;public double[] removed,removedCells;public bool infiniteMoney;
        public int fallSerial;public Vector3 fallFrom,fallTo;public float fallMass;
        public static VolumeSnapshot From(ExpeditionState state){var v=state.volume;var list=new List<FrozenFragment>();foreach(var f in v.fragments){if(f.cachedRevision!=f.revision){f.cached=VolumeCodec.Encode(f.cells);f.cachedRevision=f.revision;}list.Add(new FrozenFragment{id=f.id,revision=f.revision,pivot=f.pivot,position=f.position,rotation=f.rotation,velocity=f.velocity,sleeping=f.sleeping,data=f.cached});}return new VolumeSnapshot{rules=v.rules,revision=v.revision,cells=v.Encode(),fragments=list.ToArray(),removed=(double[])v.removedByRegion.Clone(),removedCells=(double[])v.removedByCell.Clone(),infiniteMoney=state.infiniteMoney,fallSerial=v.fallSerial,fallFrom=v.fallFrom,fallTo=v.fallTo,fallMass=v.fallMass};}
        public void Apply(ExpeditionState state)
        {
            if(rules==null||fragments==null||fragments.Length>rules.maxFragments||revision<0||removed==null||removed.Length!=2||removedCells==null||removedCells.Length!=IceLandscape.Count)throw new InvalidDataException("Invalid volume snapshot");rules.Validate();
            foreach(double d in removed)if(double.IsNaN(d)||double.IsInfinity(d)||d<0||d>3000000)throw new InvalidDataException("Invalid removed volume");foreach(double d in removedCells)if(double.IsNaN(d)||double.IsInfinity(d)||d<0||d>1000)throw new InvalidDataException("Invalid cell progress");
            if(!Point(fallFrom)||!Point(fallTo)||!Expedition.Finite(fallMass)||fallMass<0)throw new InvalidDataException("Invalid falling piece");
            var world=state.volume;bool fresh=world==null||JsonUtility.ToJson(world.rules)!=JsonUtility.ToJson(rules);world=fresh?new VolumeWorld(rules):world;
            Dictionary<int,FrozenMass> decoded=null;if(fresh||revision!=world.revision)decoded=VolumeCodec.Decode(cells);
            var ids=new HashSet<int>();var ownership=new HashSet<int>();foreach(var f in fragments){
                if(f.id<=0||!ids.Add(f.id)||f.revision<0||!Point(f.pivot)||!Point(f.position)||!Point(f.velocity)||!QuaternionValid(f.rotation))throw new InvalidDataException("Invalid fragment pose");
                var previous=world.fragments.Find(v=>v.id==f.id&&v.revision==f.revision);f.cells=previous==null?VolumeCodec.Decode(f.data):previous.cells;
                if(f.cells.Count>rules.maxFragmentCells)throw new InvalidDataException("Fragment complexity");foreach(int cell in f.cells.Keys){if(!ownership.Add(cell))throw new InvalidDataException("Duplicated frozen matter");var stat=decoded==null?world.Get(cell):decoded.TryGetValue(cell,out var m)?m:world.Initial(cell);if(stat.Total>.00001f)throw new InvalidDataException("Static/fragment matter overlap");}
            }
            if(decoded!=null)world.ApplyEdits(decoded,revision);world.fragments.Clear();world.fragments.AddRange(fragments);foreach(var f in fragments)world.nextFragment=Math.Max(world.nextFragment,f.id+1);Array.Copy(removed,world.removedByRegion,2);Array.Copy(removedCells,world.removedByCell,IceLandscape.Count);world.fallSerial=fallSerial;world.fallFrom=fallFrom;world.fallTo=fallTo;world.fallMass=fallMass;state.volume=world;state.thermalRules=rules;state.infiniteMoney=infiniteMoney;state.version=5;
        }
        static bool Point(Vector3 p)=>Expedition.Finite(p.x)&&Expedition.Finite(p.y)&&Expedition.Finite(p.z)&&Mathf.Abs(p.x)<10000&&Mathf.Abs(p.y)<10000&&Mathf.Abs(p.z)<10000;
        static bool QuaternionValid(Quaternion q){float length=q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w;return Expedition.Finite(length)&&length>.99f&&length<1.01f;}
    }
}
