using System;
using System.Collections.Generic;
using UnityEngine;
namespace MeltAntarctica
{
    public static class VolumeMesher
    {
        public static Mesh Build(VolumeWorld world,Vector3Int start,int sx=8,int sy=8,int sz=8,Func<int,FrozenMass> fetch=null,Vector3 offset=default,Mesh destination=null)
            =>VolumeSurfaceNets.Build(world,start,sx,sy,sz,fetch,offset,destination);
    }
}
