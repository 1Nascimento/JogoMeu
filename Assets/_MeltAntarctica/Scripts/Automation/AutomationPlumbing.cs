using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    public delegate bool MachineConnection(MachineState from,MachineState to,int slot,out Vector3[] points,out string reason);
    // One source of truth for simulation, sockets, meshes and obstruction tests.
    public static class AutomationPlumbing
    {
        // Longest gap a pipe bridges by itself, centre to centre.
        public const float MaxReach=12;
        public static bool Liquid(MachineState m)=>m.kind==MachineKind.WaterMelter||m.kind==MachineKind.Tank||m.kind==MachineKind.Purifier||m.kind==MachineKind.Pipe;
        public static bool Compatible(MachineState from,MachineState to){
            if(from==null||to==null||from.id==to.id)return false;
            if(from.kind==MachineKind.Splitter)return to.IsPlant||to.kind==MachineKind.WaterMelter;
            return Liquid(from)&&(to.kind==MachineKind.Pipe||to.kind==MachineKind.Tank||to.kind==MachineKind.Purifier||to.kind==MachineKind.Seller);
        }
        public static Vector3 OutletLocal(MachineKind kind,int slot=0){
            switch(kind){case MachineKind.Pipe:return new Vector3(0,.62f,2.5f);case MachineKind.Splitter:return new Vector3(slot==0?1.05f:-1.05f,.72f,.35f);case MachineKind.Tank:return new Vector3(1.03f,.62f,0);case MachineKind.Purifier:return new Vector3(.96f,.62f,0);default:return new Vector3(1.05f,.62f,0);}
        }
        public static Vector3 InputLocal(MachineState to,MachineState from){
            if(from.kind==MachineKind.Splitter)return to.IsPlant?new Vector3(0,.72f,to.kind==MachineKind.AdvancedPlant?-2.45f:-1.95f):new Vector3(0,.72f,-1.15f);
            if(to.kind==MachineKind.Pipe)return new Vector3(0,.62f,-2.5f);
            return new Vector3(to.kind==MachineKind.Tank?-1.03f:to.kind==MachineKind.Purifier?-.96f:-.85f,.62f,0);
        }
        static Vector3 Direction(Vector3 local){if(Mathf.Abs(local.z)>Mathf.Abs(local.x))return Vector3.forward*Mathf.Sign(local.z);return Vector3.right*Mathf.Sign(local.x);}
        public static Vector3 Outlet(MachineState m,int slot=0)=>m.Point(OutletLocal(m.kind,slot));
        public static Vector3 Input(MachineState to,MachineState from)=>to.Point(InputLocal(to,from));
        public static Vector3 Outward(MachineState m,Vector3 local)=>Quaternion.Euler(0,m.yaw,0)*Direction(local);
        public static bool TryPath(MachineState from,MachineState to,int slot,Func<Vector3[],int,int,bool> clear,out Vector3[] path,out string reason)
        {
            path=null;reason="Encaixe incompatível";if(!Compatible(from,to)||from.packed||to.packed)return false;
            reason="Longe demais · aproxime as máquinas";if(Vector3.Distance(from.position,to.position)>MaxReach+.001f)return false;
            Vector3 a=Outlet(from,slot),b=Input(to,from);if(Vector3.Distance(a,b)>MaxReach+2)return false;
            Vector3 first=a+Outward(from,OutletLocal(from.kind,slot))*.3f,last=b+Outward(to,InputLocal(to,from))*.3f;
            // Orthogonal routes, straightest first; the wide ones go around the machines, so facing the wrong way still connects.
            // End tangents always point out of the actual sockets.
            for(int route=0;route<12;route++){
                var raw=new List<Vector3>{a,first};
                if(Vector3.Distance(first,last)>.02f){float wide=route<6?.65f:route<8?1.6f:route<10?2.3f:3.2f;if(route==0||route==4||route==5){float x=route==4?Mathf.Min(first.x,last.x)-.65f:route==5?Mathf.Max(first.x,last.x)+.65f:(first.x+last.x)*.5f;raw.Add(new Vector3(x,first.y,first.z));raw.Add(new Vector3(x,last.y,last.z));}else{float z=route==1?(first.z+last.z)*.5f:route%2==0?Mathf.Min(first.z,last.z)-wide:Mathf.Max(first.z,last.z)+wide;raw.Add(new Vector3(first.x,first.y,z));raw.Add(new Vector3(last.x,last.y,z));}}
                raw.Add(last);raw.Add(b);var points=new List<Vector3>();foreach(var p in raw)if(points.Count==0||Vector3.Distance(points[points.Count-1],p)>.015f)points.Add(p);
                if(points.Count>2&&(Vector3.Dot((points[1]-points[0]).normalized,(points[2]-points[1]).normalized)<-.01f||Vector3.Dot((points[points.Count-1]-points[points.Count-2]).normalized,(points[points.Count-2]-points[points.Count-3]).normalized)<-.01f))continue;
                for(int i=1;i<points.Count-1;){var u=(points[i]-points[i-1]).normalized;var v=(points[i+1]-points[i]).normalized;if(Vector3.Dot(u,v)>.9999f)points.RemoveAt(i);else i++;}
                var rounded=new List<Vector3>{points[0]};
                for(int i=1;i<points.Count-1;i++){
                    Vector3 prev=points[i-1],p=points[i],next=points[i+1];float r=Mathf.Min(.18f,Mathf.Min(Vector3.Distance(prev,p),Vector3.Distance(p,next))*.35f);Vector3 enter=p+(prev-p).normalized*r,exit=p+(next-p).normalized*r;
                    rounded.Add(enter);for(int j=1;j<=4;j++){float t=j/4f;rounded.Add((1-t)*(1-t)*enter+2*(1-t)*t*p+t*t*exit);}
                }rounded.Add(points[points.Count-1]);var candidate=rounded.ToArray();
                if(clear==null||clear(candidate,from.id,to.id)){path=candidate;reason="Bocais conectados";return true;}
            }
            reason="Tubulação obstruída · reposicione os equipamentos";return false;
        }
    }
    public sealed class AutomationConnectionActor:MonoBehaviour {public int from,to;}
}
