using System.Collections.Generic;
using UnityEngine;

namespace MeltAntarctica
{
    // Thermal drones fly over the terrain, melt it from the top down and return to
    // their station to recharge. Melting pays like manual melting (report volume) and
    // never yields ice or water resources.
    public sealed partial class AutomationEngine
    {
        sealed class Flight {public bool hasTarget;public Vector3 target;public float nextSearch,heat;}
        readonly Dictionary<int,Flight> flights=new Dictionary<int,Flight>();
        Flight FlightOf(MachineState m){if(!flights.TryGetValue(m.id,out var f)){f=new Flight();flights[m.id]=f;}return f;}
        public static Vector3 StationPad(MachineState station,int pad)=>station.Point(new Vector3(pad%2==0?-1.05f:1.05f,.34f,pad<2?-1.05f:1.05f));
        public int PadOf(MachineState drone)
        {
            var station=State.Find(drone.plant);if(station==null)return -1;int index=0;
            foreach(var other in State.machines)if(other.IsDrone&&other.plant==station.id&&other.id<drone.id)index++;
            return index<Spec(station).docks?index:-1;
        }
        bool LinkDrone(Worker w,MachineState drone,MachineState station)
        {
            if(station==null||!station.IsDroneStation||station.packed||!Own(w,station))return false;int used=0;
            foreach(var other in State.machines)if(other.IsDrone&&other.id!=drone.id&&other.plant==station.id)used++;
            if(used>=Spec(station).docks)return false;
            drone.plant=station.id;flights.Remove(drone.id);Status(drone,MachineMode.Idle,"Associado à estação #"+station.id);return true;
        }
        void Station(MachineState st,float dt)
        {
            var s=Spec(st);st.generatedKW=st.consumedKW=0;if(!st.on){Status(st,MachineMode.Idle,"Pausada");return;}
            var power=State.Find(st.plant);if(power==null||!power.IsPlant||power.packed||!power.on){Status(st,MachineMode.Waiting,"Conecte a estação a uma usina");return;}
            // Extraction has priority: drones only take energy above a quarter of the plant's storage,
            // so conveyors and breakers keep running.
            float surplus=Mathf.Max(0,power.energy-EnergyFloor(power,st));int docked=0,charging=0;bool waiting=false;
            foreach(var d in State.machines){if(!d.IsDrone||d.packed||d.plant!=st.id)continue;int pad=PadOf(d);if(pad<0||Vector3.Distance(d.position,StationPad(st,pad))>.2f)continue;docked++;
                if(d.battery>=Spec(d).battery-.000001f)continue;float need=Mathf.Min(Spec(d).battery-d.battery,Mathf.Min(s.chargeKW*dt/3600,surplus));if(need<=0){waiting=true;continue;}
                surplus-=need;power.energy-=need;d.battery+=need;power.consumedKW+=need*3600/dt;st.consumedKW+=need*3600/dt;charging++;}
            Status(st,charging>0?MachineMode.Working:MachineMode.Idle,charging>0?"Recarregando "+charging+" drone(s)":waiting?"Aguardando energia · prioridade "+MachineState.PriorityName(st.EffectivePriority).ToLowerInvariant():docked>0?docked+" drone(s) na base":"Aguardando drones");
            st.animation=(st.animation+dt*(charging>0?1:0))%10000;
        }
        float DroneReserve(MachineState m,Vector3 home){var s=Spec(m);return Mathf.Max(s.battery*.15f,Vector3.Distance(m.position,home)/s.speed*s.driveKW/3600*1.6f+.006f);}
        // Required altitude over a horizontal point: terrain (or the central building) plus clearance.
        float FlightFloor(Vector3 p,float clearance)
        {
            float ground=game.state.volume.SurfaceHeight(p.x,p.z);if(CentralLayout.Contains(new Vector3(p.x,1,p.z)))ground=Mathf.Max(ground,6);
            return ground+clearance;
        }
        // Flies toward a point: climbs first, never descends below terrain clearance on the way.
        bool Fly(MachineState m,Vector3 destination,float dt,bool landing)
        {
            var s=Spec(m);if(m.battery<=.000001f){Status(m,MachineMode.NoEnergy,"Bateria esgotada · recolha o drone");return false;}
            Vector3 flat=destination-m.position;flat.y=0;float distance=flat.magnitude,clearance=Mathf.Max(4.5f,s.hoverHeight);
            float required=FlightFloor(m.position,landing&&distance<1.5f?.2f:clearance*.6f);
            if(distance>.05f){Vector3 dir=flat/distance;for(float a=1;a<=8;a+=1.75f)required=Mathf.Max(required,FlightFloor(m.position+dir*Mathf.Min(a,distance),distance<1.5f?.2f:clearance));}
            float cruise=distance>1.5f?Mathf.Max(required,destination.y):Mathf.Max(destination.y,FlightFloor(m.position,landing?0:.6f));
            float climb=s.speed*.7f*dt;float dy=Mathf.Clamp(cruise-m.position.y,-climb,climb);m.position.y+=dy;
            if(distance>.05f&&m.position.y>=required-.35f){float step=Mathf.Min(distance,s.speed*dt);m.position+=flat/distance*step;m.yaw=Mathf.Repeat(Mathf.Atan2(flat.x,flat.z)*Mathf.Rad2Deg,360);m.animation=(m.animation+step)%10000;}
            Use(m,s.driveKW*dt/3600);
            flat=destination-m.position;flat.y=0;return flat.magnitude<.15f&&Mathf.Abs(destination.y-m.position.y)<.15f;
        }
        // Highest remaining material inside the area, skipping columns another drone is melting.
        bool FindDroneTarget(MachineState m,Flight f)
        {
            var v=game.state.volume;float best=-1;Vector3 chosen=default;float spacing=Spec(m).beamRadius*2.2f;
            int minX=Mathf.Clamp(Mathf.FloorToInt(m.area.x-m.areaRadius-IceLandscape.MinX),0,VolumeWorld.NX-1),maxX=Mathf.Clamp(Mathf.CeilToInt(m.area.x+m.areaRadius-IceLandscape.MinX),0,VolumeWorld.NX-1),minZ=Mathf.Clamp(Mathf.FloorToInt(m.area.z-m.areaRadius-IceLandscape.Front),0,VolumeWorld.NZ-1),maxZ=Mathf.Clamp(Mathf.CeilToInt(m.area.z+m.areaRadius-IceLandscape.Front),0,VolumeWorld.NZ-1);
            for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++){
                var c=VolumeWorld.Center(VolumeWorld.Id(x,0,z));if(FlatDistance(c,m.area)>m.areaRadius)continue;if(!game.state.secondRegion&&c.z>=IceLandscape.Border-7)continue;
                int top=-1;for(int y=VolumeWorld.NY-1;y>=0;y--)if(v.Get(x,y,z).Total>0){top=y;break;}if(top<0)continue;
                bool taken=false;foreach(var pair in flights)if(pair.Key!=m.id&&pair.Value.hasTarget){var other=State.Find(pair.Key);if(other!=null&&!other.packed&&other.IsDrone&&FlatDistance(pair.Value.target,c)<spacing){taken=true;break;}}if(taken)continue;
                float score=top*4-FlatDistance(c,m.position)*.05f;if(score>best){best=score;chosen=new Vector3(c.x,top+1,c.z);}
            }
            f.hasTarget=best>-1;if(f.hasTarget)f.target=chosen;return f.hasTarget;
        }
        void Drone(MachineState m,float dt)
        {
            m.airborne=false;m.fallSpeed=0;var f=FlightOf(m);var s=Spec(m);
            var station=State.Find(m.plant);if(station==null||station.packed||!station.IsDroneStation){f.hasTarget=false;Status(m,MachineMode.Waiting,"Associe uma estação de drones");return;}
            int pad=PadOf(m);if(pad<0){Status(m,MachineMode.Waiting,"Estação cheia · associe outra estação");return;}
            Vector3 home=StationPad(station,pad);bool docked=Vector3.Distance(m.position,home)<.2f;
            if(docked&&m.battery>=s.battery*.98f&&(m.returning||m.chargeRequested)){m.returning=false;m.chargeRequested=false;}
            if(!m.on){if(!docked){f.hasTarget=false;if(Fly(m,home,dt,true))Status(m,MachineMode.Idle,"Pausado na base");else m.message="Pausado · voltando à base";}else Status(m,MachineMode.Idle,"Pausado");return;}
            if(!docked&&m.battery<DroneReserve(m,home))m.returning=true;
            if(m.returning||m.chargeRequested){f.hasTarget=false;
                if(!docked){if(m.mode!=MachineMode.NoEnergy)Status(m,MachineMode.Returning,"Retornando para recarga");Fly(m,home,dt,true);return;}
                Status(m,MachineMode.Charging,Spec(station).chargeKW>0&&station.mode==MachineMode.Waiting?"Estação sem usina conectada":"Recarregando na estação");return;}
            if(!m.hasArea||m.taskComplete){f.hasTarget=false;string idle=!m.hasArea?"Defina uma área no mapa":"Área concluída";
                if(!docked){Status(m,MachineMode.Travel,idle+" · voltando à base");Fly(m,home,dt,true);}else Status(m,m.hasArea?MachineMode.Empty:MachineMode.Idle,idle);return;}
            if(docked&&m.battery<s.battery*.5f){Status(m,MachineMode.Charging,"Recarregando antes de decolar");return;}
            if(!f.hasTarget){if(clock<f.nextSearch)return;if(!FindDroneTarget(m,f)){f.nextSearch=clock+2;if(TaskMass(m)<=.0005){m.taskComplete=true;Status(m,MachineMode.Empty,"Área concluída");}else Status(m,MachineMode.Waiting,"Aguardando espaço livre na área");return;}}
            Vector3 hover=f.target+Vector3.up*s.hoverHeight;
            Vector3 flat=hover-m.position;flat.y=0;
            if(flat.magnitude>.25f||Mathf.Abs(m.position.y-hover.y)>.8f){Status(m,MachineMode.Travel,"Voando até a área");Fly(m,hover,dt,false);return;}
            Use(m,s.driveKW*dt/3600);
            float available=Mathf.Max(0,m.battery-DroneReserve(m,home)),active=Mathf.Min(dt,available*3600/s.workKW);if(active<=0){m.returning=true;f.heat=0;return;}
            // The beam melts in steps of at least 1/30 s: the same heat in total, but the voxel work no longer grows
            // with the frame rate.
            f.heat+=active;if(f.heat<1/30f)return;active=f.heat;f.heat=0;
            game.state.volume.heatingPlayer=m.owner;
            float removed=game.state.volume.Heat(m.position,Vector3.down,s.hoverHeight+2.5f,s.beamRadius,s.workPower*active,game.state.secondRegion,game.HeatObstacle,WorkMask(m),false);
            if(removed>0){Use(m,s.workKW*active/3600);var owner=game.Player(m.owner)??game.Player(0);if(owner!=null)owner.meltedVolume+=removed;m.target=f.target;Status(m,MachineMode.Working,"Derretendo de cima para baixo");
                // Follow the surface down as it melts; retarget when the column is gone.
                int top=-1;int x=Mathf.FloorToInt(f.target.x-IceLandscape.MinX),z=Mathf.FloorToInt(f.target.z-IceLandscape.Front);for(int y=Mathf.Min(VolumeWorld.NY-1,Mathf.FloorToInt(f.target.y));y>=0;y--)if(game.state.volume.Get(x,y,z).Total>0){top=y;break;}
                if(top<0)f.hasTarget=false;else if(top+1<f.target.y-.5f)f.target.y=top+1;}
            else{f.hasTarget=false;f.nextSearch=clock+.3f;Status(m,MachineMode.Idle,"Reposicionando feixe");}
        }
    }
}
