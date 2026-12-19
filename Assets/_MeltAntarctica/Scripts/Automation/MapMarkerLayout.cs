using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class MapMarkerGroup
    {
        public readonly List<MachineState> machines=new List<MachineState>();public Vector2 anchor,screen;public Vector3 world;public bool selected;
    }
    public sealed class MapMarkerLayout
    {
        readonly List<MapMarkerGroup> pool=new List<MapMarkerGroup>();public readonly List<MapMarkerGroup> groups=new List<MapMarkerGroup>();
        public void Build(IList<MachineState> machines,AutomationMapView view,Rect viewport,int selectedId){
            groups.Clear();foreach(var m in machines){if(m.packed)continue;var point=view.WorldToGui(m.position,viewport);if(!viewport.Contains(point))continue;MapMarkerGroup group=null;
                if(m.id!=selectedId)foreach(var candidate in groups)if(!candidate.selected&&Vector2.Distance(candidate.anchor,point)<25){group=candidate;break;}
                if(group==null){int index=groups.Count;if(index>=pool.Count)pool.Add(new MapMarkerGroup());group=pool[index];group.machines.Clear();group.anchor=point;group.world=m.position;group.selected=m.id==selectedId;groups.Add(group);}else{int n=group.machines.Count;group.anchor=(group.anchor*n+point)/(n+1);group.world=(group.world*n+m.position)/(n+1);}group.machines.Add(m);
            }
            bool merged;do{merged=false;for(int i=0;i<groups.Count&&!merged;i++)for(int j=i+1;j<groups.Count;j++){var a=groups[i];var b=groups[j];if(a.selected||b.selected||Vector2.Distance(a.anchor,b.anchor)>=25)continue;int count=a.machines.Count+b.machines.Count;a.anchor=(a.anchor*a.machines.Count+b.anchor*b.machines.Count)/count;a.world=(a.world*a.machines.Count+b.world*b.machines.Count)/count;a.machines.AddRange(b.machines);groups.RemoveAt(j);merged=true;break;}}while(merged);
            MapMarkerGroup selected=null;foreach(var group in groups){group.screen=group.anchor;if(group.selected)selected=group;}
            if(selected!=null)foreach(var group in groups)if(!group.selected&&Vector2.Distance(group.screen,selected.screen)<34){var delta=group.screen-selected.screen;if(delta.sqrMagnitude<.01f)delta=Vector2.right;group.screen=selected.screen+delta.normalized*34;}
        }
    }
    public sealed class MapLabelLayout
    {
        static readonly float[] offsets={0f,-26f,26f,-52f,52f};readonly List<Rect> occupied=new List<Rect>();public void Clear()=>occupied.Clear();public void Reserve(Rect rect)=>occupied.Add(rect);
        public bool Place(Rect desired,Rect bounds,out Rect result){
            foreach(float offset in offsets){var candidate=desired;candidate.y+=offset;candidate.x=Mathf.Clamp(candidate.x,bounds.xMin,bounds.xMax-candidate.width);candidate.y=Mathf.Clamp(candidate.y,bounds.yMin,bounds.yMax-candidate.height);bool blocked=false;foreach(var rect in occupied)if(rect.Overlaps(candidate)){blocked=true;break;}if(blocked)continue;result=candidate;occupied.Add(candidate);return true;}result=default;return false;
        }
    }
}
