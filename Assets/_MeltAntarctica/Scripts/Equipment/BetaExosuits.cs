using UnityEngine;
using UnityEngine.InputSystem;
namespace MeltAntarctica
{
    public sealed partial class BetaGame
    {
        ExosuitVisual localSuit;int visibleSuit;bool exoThrustRequest,exoLiveRunning,exoSpectator;int exoWorkRequest;string exoTestStatus;
        void DrawExosuitSpectator(){
            Box(new Rect(14,14,1252,105),new Color(.018f,.04f,.06f,.9f));
            GUI.Label(new Rect(30,22,1200,24),"● AO VIVO · TESTE AUTOMÁTICO · SOMENTE OBSERVAÇÃO",new GUIStyle(small){fontSize=20,normal={textColor=new Color(.3f,.95f,.78f)}});
            GUI.Label(new Rect(30,53,1200,65),exoTestStatus??"Conferindo a tela de compra dos exoesqueletos.",new GUIStyle(bodyStyle){fontSize=22});
            if(Me!=null){Box(new Rect(14,663,1252,43),new Color(.018f,.04f,.06f,.9f));var ship=session.snapshot.automation?.Find(liveThermalVehicle);string telemetry=ship!=null?"Bateria: "+ship.battery.ToString("F2")+" kWh · Alt: "+ship.position.y.ToString("F1")+" m · "+ship.driveVelocity.magnitude.ToString("F1")+" m/s · "+Me.meltedVolume.ToString("F2")+" m³ derretidos":"Bateria: "+Me.exoEnergy.ToString("F0")+"  ·  Gelo coletado: "+Me.iceCargo.ToString("F2")+" m³  ·  Derretido: "+Me.meltedVolume.ToString("F2")+" m³";GUI.Label(new Rect(30,670,1200,32),telemetry,new GUIStyle(bodyStyle){fontSize=21});}
            if(panel=="exosuits"){bool enabled=GUI.enabled;GUI.enabled=false;Box(new Rect(390,120,830,520),new Color(.025f,.055f,.085f,.98f));DrawExosuitShop();GUI.enabled=enabled;}
        }
        void ExosuitInput(Worker w,bool active){
            exoWorkRequest=0;exoThrustRequest=false;var k=Keyboard.current;var m=Mouse.current;if(!active||AutomationBusy||k==null||m==null)return;
            int selection=k.digit6Key.wasPressedThisFrame?1:k.digit7Key.wasPressedThisFrame?2:-1;
            if(selection>0){if((w.exosuits&(1<<(selection-1)))!=0)session.Send(new Command{kind="exo/equip",value=selection});else Notify(Text("Compre este exoesqueleto no computador de equipamentos da base.","Buy this exosuit at mission central's equipment counter."));}
            if(k.xKey.wasPressedThisFrame&&w.exosuit>0)session.Send(new Command{kind="exo/equip",value=0});
            if(w.exosuit==0)return;
            exoWorkRequest=m.leftButton.isPressed||m.rightButton.isPressed?2:0;exoThrustRequest=k.spaceKey.isPressed&&ExosuitRules.CanBoost(w);
        }
        public static Vector3 ExosuitMotion(Worker w,Vector3 axis,bool sprint,bool jump,bool thrust,bool grounded,float dt,ref float vertical){
            var spec=ExosuitRules.Spec(w.exosuit);bool boost=thrust&&ExosuitRules.CanBoost(w);
            if(grounded){vertical=-2;if(jump)vertical=6;}
            vertical=boost?Mathf.MoveTowards(vertical,spec.lift,dt*25):Mathf.Max(-10,vertical-18*dt);
            Vector3 motion=axis*spec.speed*(boost?1.4f:sprint?1.25f:1);motion.y=vertical;return motion;
        }
        void UpdateExosuitVisual(Worker w,Vector3 aim){
            if(visibleSuit!=w.exosuit||w.exosuit>0&&localSuit==null){if(localSuit!=null){localSuit.gameObject.SetActive(false);Destroy(localSuit.gameObject);}localSuit=null;visibleSuit=w.exosuit;
                body.radius=w.exosuit==2?.54f:w.exosuit==1?.46f:.32f;
                if(w.exosuit>0){var g=new GameObject("Piloted industrial exosuit");g.transform.SetParent(view.transform,false);localSuit=g.AddComponent<ExosuitVisual>();localSuit.Configure(w.exosuit,true);}}
            if(toolRoot!=null)toolRoot.gameObject.SetActive(w.exosuit==0&&!exoSpectator&&OperatedCannon()==null);
            if(w.exosuit>0){localSuit.Animate(w,new Vector2(body.velocity.x,body.velocity.z).magnitude/8,aim,settings.effects);ToolAir.For(motor).Drive(localSuit.Heating,ToolAir.ExosuitVoice(w.exosuit),settings.effects);}
            UpdateMeltContact(w,aim);
        }
        // Sounds, wet surface and vapor only while the local heat really lands on snow or ice.
        void UpdateMeltContact(Worker w,Vector3 aim){
            var sounds=world.meltSounds;Vector3 eye=view.transform.position;sounds.Listen(eye,settings.effects);
            // MeltLook draws the vapor now; the old puffs in BetaGame stay switched off.
            if(steam.gameObject.activeSelf)steam.gameObject.SetActive(false);
            bool heating=w.exosuit>0?localSuit.Heating:rig!=null&&rig.InUse;
            float radius=w.exosuit>0?ExosuitRules.Spec(w.exosuit).radius:ToolRules.Radius((catalog==null?fallbackTools:catalog.tools)[w.tool],w.Level(2));
            world.MeltContact(w.id,heating&&aimedCell>=0&&(session.snapshot.volume!=null||IceLandscape.MeltableAt(session.snapshot,aim.x,aim.z))&&MeltSounds.Reaches(session.snapshot,eye,aim),aim,radius);
        }
        void DrawExosuitShop(){
            var w=Me;if(w==null)return;Label(420,117,650,CentralLayout.Title(CentralStation.Shop,settings.english),heading);EquipmentTabs();
            bool here=CentralLayout.CanUse(w.position,CentralStation.Shop);
            for(int i=1;i<=2;i++){var spec=ExosuitRules.Spec(i);float y=222+(i-1)*140;bool owned=(w.exosuits&(1<<(i-1)))!=0;Box(new Rect(420,y,740,124),new Color(.055f,.12f,.15f));
                GUI.Label(new Rect(438,y+8,500,35),spec.name,heading);
                GUI.Label(new Rect(438,y+43,490,34),i==1?Text("Armadura pilotável com luvas térmicas e propulsores para alcançar pontos altos.","Pilotable suit with thermal gauntlets and thrusters to reach high places."):Text("Armadura mais potente, com maior alcance, bateria e impulso para grandes degelos.","More powerful suit with greater range, battery and thrust for large melting operations."),small);
                ForceBar(438,y+79,spec.heatPower,Mathf.Max(ExosuitRules.Basic.heatPower,ExosuitRules.Advanced.heatPower),220,95);
                GUI.Label(new Rect(438,y+99,490,22),Text("Alcance ","Range ")+Number(spec.range)+Text(" m  ·  Raio "," m  ·  Radius ")+Number(spec.radius)+Text(" m  ·  Bateria "," m  ·  Battery ")+Number(spec.capacity/spec.fireDrain)+" s",small);
                GUI.enabled=!exoSpectator&&(owned||here);if(Button(965,y+51,175,w.exosuit==i?Text("Em uso","Equipped"):owned?Text("Pilotar [", "Pilot [")+(i+5)+"]":"$ "+spec.price))session.Send(new Command{kind=owned?"exo/equip":"exo/buy",value=i});GUI.enabled=!exoSpectator;
            }
            if(Button(420,515,350,Text("Guardar exoesqueleto [X]","Store exosuit [X]")))session.Send(new Command{kind="exo/equip",value=0});
            GUI.Label(new Rect(420,572,740,46),Text("6 / 7 pilotar · X guardar · segure o mouse: fogo nas duas mãos\nSegure Espaço: propulsores · R: recarregar · derretido: ","6 / 7 equip · X store · hold mouse: fire from both hands\nHold Space: thrust · R: recharge · melted: ")+w.meltedVolume.ToString("F1")+" m³",small);
        }
    }
}
