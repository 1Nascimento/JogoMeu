using System;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    public sealed class ExosuitSpec
    {
        public readonly string name;public readonly int price;public readonly float capacity,heatPower,range,radius,speed,lift,boostDrain,fireDrain;
        public ExosuitSpec(string label,int cost,float battery,float heat,float reach,float brush,float movement,float thrust,float drain,float heatingDrain){name=label;price=cost;capacity=battery;heatPower=heat;range=reach;radius=brush;speed=movement;lift=thrust;boostDrain=drain;fireDrain=heatingDrain;}
    }
    public static class ExosuitRules
    {
        public static readonly ExosuitSpec Basic=new ExosuitSpec("EX-1 · Demolidor",45000,360,370,18,6f,4.8f,8,18,24);
        public static readonly ExosuitSpec Advanced=new ExosuitSpec("EX-2 · Colosso",110000,900,820,24,7.5f,6,11,25,36);
        public static ExosuitSpec Spec(int suit)=>suit==2?Advanced:Basic;
        public static readonly float[] HandSides={-1,1};
        public static Vector3 PalmOrigin(Worker w,float side)=>w.position+Vector3.up*.65f+Quaternion.Euler(w.pitch,w.yaw,0)*new Vector3(side*.26f,-.2f,.45f);
        public static bool CanBoost(Worker w)=>w.exosuit>0&&w.exoEnergy>.5f&&!w.reload&&!CentralLayout.Contains(w.position);
        public static void Validate(Worker w){if(w.exosuits<0||w.exosuits>3||w.exosuit<0||w.exosuit>2||w.exosuit>0&&(w.exosuits&(1<<(w.exosuit-1)))==0||!Expedition.Finite(w.exoEnergy)||w.exoEnergy<0||w.exoEnergy>Advanced.capacity||w.exoMode<0||w.exoMode>2)throw new InvalidDataException("Invalid exosuit");}
    }
    public sealed partial class Expedition
    {
        bool ApplyExosuit(Worker w,Command c){
            if(state.volume==null)return false;
            if(c.kind=="exo/buy"&&c.value>=1&&c.value<=2){
                if(!CentralLayout.CanUse(w.position,CentralStation.Shop))return false;int bit=1<<(c.value-1);var spec=ExosuitRules.Spec(c.value);
                if((w.exosuits&bit)!=0||!InfiniteMoney&&w.money<spec.price)return false;
                if(!InfiniteMoney)w.money-=spec.price;w.exosuits|=bit;w.exoEnergy=spec.capacity;return true;
            }
            if(c.kind=="exo/equip"&&c.value>=0&&c.value<=2){
                if(c.value>0&&(w.exosuits&(1<<(c.value-1)))==0)return false;
                // Switching never refills the shared battery; release thrust first.
                if(w.exoBoost)return false;w.exosuit=c.value;w.exoMode=0;w.exoBoost=false;w.heating=false;if(c.value>0)w.exoEnergy=Mathf.Min(w.exoEnergy,ExosuitRules.Spec(c.value).capacity);
                if(state.automation!=null)foreach(var m in state.automation.machines)if(m.IsCannon&&m.operatorSlot==w.id+1)m.operatorSlot=0;return true;
            }return false;
        }
        bool TickExosuit(Worker w,float dt){
            if(w.exosuit==0)return false;var spec=ExosuitRules.Spec(w.exosuit);
            bool boost=w.exoBoost&&ExosuitRules.CanBoost(w);if(boost)w.exoEnergy=Mathf.Max(0,w.exoEnergy-spec.boostDrain*dt);else w.exoBoost=false;
            if(w.reload||w.exoMode==0||CentralLayout.Contains(w.position)){
                if(!boost)w.exoEnergy=Mathf.Min(spec.capacity,w.exoEnergy+dt*spec.capacity*(w.reload?1f/6:1f/40));return true;
            }
            if(w.exoEnergy<=0)return true;Vector3 origin=w.position+Vector3.up*.65f,dir=Quaternion.Euler(w.pitch,w.yaw,0)*Vector3.forward;
            float drain=spec.fireDrain,active=Mathf.Min(dt,w.exoEnergy/drain);state.volume.heatingPlayer=w.id;float removed=0;
            Vector3 aim=state.volume.Trace(origin,dir,spec.range,out var target,out _)?target:origin+dir*spec.range;
            foreach(float side in ExosuitRules.HandSides){var palm=ExosuitRules.PalmOrigin(w,side);Vector3 offset=palm-origin;float length=offset.magnitude;if(state.volume.Trace(origin,offset/length,length,out _,out _)||HeatObstacle!=null&&HeatObstacle(origin,offset/length,length)<length-.02f)palm=origin;
                removed+=state.volume.Heat(palm,(aim-palm).normalized,spec.range,spec.radius,spec.heatPower*active*.5f,state.secondRegion,HeatObstacle);}
            w.meltedVolume+=removed;
            if(removed>0)w.exoEnergy=Mathf.Max(0,w.exoEnergy-drain*active);return true;
        }
    }
}
