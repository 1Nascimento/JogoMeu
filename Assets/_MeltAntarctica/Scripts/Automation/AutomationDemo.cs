using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeltAntarctica
{
    // A prepared, disposable expedition, using the same simulation as normal play.
    public static class AutomationDemo
    {
        public static Vector3 Floor(float x,float z)=>new Vector3(x,IceLandscape.Bedrock(x,z),z);
        public static Vector3 Viewpoint(int index)
        {
            switch(index){
                case 0:return Floor(-12,0)+Vector3.up*1.02f;
                case 1:return Floor(20,3)+Vector3.up*1.02f;
                case 3:return SnowLab.Viewpoint;
                default:return Floor(0,24)+Vector3.up*1.02f;
            }
        }

        public static void Prepare(Expedition game)
        {
            if(game==null||game.state.volume==null)throw new ArgumentException("Create a fresh expedition first");
            var state=game.Automation.State;
            if(state.machines.Count!=0||state.lots.Count!=0)throw new InvalidOperationException("Demo needs an empty expedition");
            var volume=game.state.volume;
            // Clear only the demonstration yard, leaving all mountains and the rest of the coast intact.
            // A wide yard (x -38..76, z -6..40) so every machine, the cars and the giant saucer sit on bare rock
            // with room around them; the snow lab keeps its own plot to the west.
            for(int z=72;z<=118;z++)for(int x=58;x<=172;x++)for(int y=0;y<VolumeWorld.NY;y++){
                int id=VolumeWorld.Id(x,y,z);
                if(volume.Get(id).Total>0)volume.Set(id,default,false);
            }
            SnowLab.Build(volume);

            MachineState Add(MachineKind kind,Vector3 pos,float yaw=0)
            {
                var m=new MachineState{id=state.nextId++,owner=0,kind=kind,position=pos,yaw=yaw,
                    packed=false,on=true,autoSell=false,splitFallback=true,message="Preparado para demonstracao"};
                var spec=game.Automation.Spec(m);
                if(m.IsPlant){m.seedGranted=true;m.energy=spec.energy*.7f;m.stock=spec.stock*.55;}
                if(m.IsMobile)m.battery=spec.battery*.85f;
                state.machines.Add(m);return m;
            }
            MachineState Belt(MachineState destination)
            {
                // Both receivers face south; the conveyor outlet matches the receiver inlet.
                var pos=AutomationPorts.Inlet(destination)-Quaternion.Euler(0,destination.yaw,0)*AutomationPorts.BeltLocal(1,0);
                var belt=Add(MachineKind.Belt,pos,destination.yaw);belt.next=destination.id;
                for(int i=0;i<3;i++)state.lots.Add(new IceLot{id=state.nextLot++,belt=belt.id,ice=state.rules.lotSize,progress=.12f+i*.28f});
                return belt;
            }
            void Connect(MachineState from,MachineState to,MachineState power)
            {
                if(Vector3.Distance(from.position,to.position)>7)throw new InvalidOperationException("Demo output too far apart");
                from.output=to.id;from.plant=power.id;
            }
            MachineState Water(MachineKind kind,float x,float z,MachineState power,float yaw=0)
            {var m=Add(kind,Floor(x,z),yaw);m.plant=power.id;return m;}
            MachineState Robot(MachineKind kind,Vector3 start,MachineState power,MachineState receiver,float areaX)
            {
                var m=Add(kind,start);m.plant=power.id;m.belt=receiver?.id??0;m.area=Floor(areaX,48);m.areaRadius=6;
                m.hasArea=true;m.automaticArea=true;return m;
            }
            void Loaded(MachineState robot)
            {robot.cargo=game.Automation.Spec(robot).cargo;robot.returning=true;robot.mode=MachineMode.Returning;}

            // Energy: direct ice delivery, plus an independent splitter feeding power and water.
            var basic=Add(MachineKind.Plant,Floor(-19,5),180);
            var advanced=Add(MachineKind.AdvancedPlant,Floor(-4,5),180);
            var splitter=Water(MachineKind.Splitter,0,10.2f,advanced,180);splitter.stock=1.5;
            var direct=Belt(basic);var divided=Belt(splitter);

            // Purified-water line, fed only with solid ice from the splitter. Every stock is finite.
            var melter=Water(MachineKind.WaterMelter,5.5f,10.2f,advanced);melter.stock=4;melter.rawWater=160;
            var pipe=Water(MachineKind.Pipe,11,10.2f,advanced,90);
            var tank=Water(MachineKind.Tank,16.5f,10.2f,advanced);tank.rawWater=180;
            var purifier=Water(MachineKind.Purifier,22,10.2f,advanced);purifier.rawWater=200;purifier.pureWater=80;
            var cleanPipe=Water(MachineKind.Pipe,27.5f,10.2f,advanced,90);
            var cleanTank=Water(MachineKind.Tank,33,10.2f,advanced);cleanTank.pureWater=240;
            var seller=Water(MachineKind.Seller,38.5f,10.2f,advanced);seller.pureWater=320;
            Connect(melter,pipe,advanced);Connect(pipe,tank,advanced);
            Connect(tank,purifier,advanced);Connect(purifier,cleanPipe,advanced);Connect(cleanPipe,cleanTank,advanced);Connect(cleanTank,seller,advanced);
            Connect(splitter,advanced,advanced);splitter.alternate=melter.id;splitter.splitPercent=50;

            // A second line sells raw water so the player can compare the two revenues.
            // Its melter starts with a full, finite ice stock; there is no snow-only feed any more.
            var rawMelter=Water(MachineKind.WaterMelter,22,20,advanced);rawMelter.stock=game.Automation.Spec(rawMelter).stock;rawMelter.rawWater=160;
            var rawPipe=Water(MachineKind.Pipe,27.5f,20,advanced,90);
            var rawSeller=Water(MachineKind.Seller,33,20,advanced);rawSeller.rawWater=320;
            Connect(rawMelter,rawPipe,advanced);Connect(rawPipe,rawSeller,advanced);

            var breaker=Robot(MachineKind.Breaker,AutomationPorts.Dump(direct),basic,direct,-19);Loaded(breaker);
            var heavy=Robot(MachineKind.AdvancedBreaker,AutomationPorts.Dump(divided),advanced,divided,-4);Loaded(heavy);
            // Thermal drones: each station draws power from a plant and serves its drones.
            MachineState Drone(MachineKind kind,MachineState station,int pad,float areaX)
            {
                var m=Add(kind,AutomationEngine.StationPad(station,pad));m.plant=station.id;m.area=Floor(areaX,50);m.areaRadius=7;m.hasArea=true;return m;
            }
            var westPad=Add(MachineKind.DroneStation,Floor(-31,22));westPad.plant=basic.id;
            var eastPad=Add(MachineKind.DroneStation,Floor(37,22));eastPad.plant=advanced.id;
            Drone(MachineKind.ThermalDrone,westPad,0,-32);Drone(MachineKind.ThermalDrone,westPad,1,-26);
            Drone(MachineKind.AdvancedThermalDrone,eastPad,0,36);
            // The car with the autopilot starts with a work area beyond the cleared yard.
            var westMooring=Add(MachineKind.VehicleDock,Floor(-27,16));westMooring.plant=basic.id;
            var eastMooring=Add(MachineKind.VehicleDock,Floor(0,25));eastMooring.plant=advanced.id;
            foreach(var pair in new[]{(true,westMooring),(false,eastMooring)}){var ship=Add(MachineKind.AdvancedThermalCannon,AutomationEngine.ThermalVehicleBerth(pair.Item2));ship.autopilot=ship.autoMode=pair.Item1;ship.chargeStation=pair.Item2.id;ship.docked=true;ship.vehicleVersion=1;ship.battery=game.Automation.Spec(ship).battery*.75f;ship.aimPitch=70;}
            // The thermal saucer waits on its own pad, ready to fly over the mountains.
            var saucerPad=Add(MachineKind.VehicleDock,Floor(58,22));saucerPad.plant=advanced.id;var saucer=Add(MachineKind.ThermalSaucer,AutomationEngine.ThermalVehicleBerth(saucerPad)+Vector3.up*AutomationEngine.SaucerRest);saucer.chargeStation=saucerPad.id;saucer.docked=true;saucer.vehicleVersion=1;saucer.battery=game.Automation.Spec(saucer).battery;


            var worker=game.Player(0)??game.AddPlayer(0);worker.money=25000;worker.owned=31;
            worker.position=Viewpoint(0);worker.yaw=0;worker.pitch=0;
            var automatic=state.machines.Find(m=>m.HasAutopilot);
            game.Apply(worker.id,new Command{kind="auto/area",value=automatic.id,position=Floor(-23,50),radius=7});
            game.InfiniteMoney=true;game.InfiniteEnergy=true;game.DemoUnlimitedEquipment=true;state.Validate();
        }
    }

    public sealed partial class BetaGame
    {
        bool demoMode;
        public void StartAutomationDemo()
        {
            StopGame();demoMode=true;
            try{
                var game=new Expedition(catalog==null?null:catalog.tools);AutomationDemo.Prepare(game);
                session=new LanSession();session.Host(game,false);session.status=Text("Demonstracao local - sem salvar","Local demo - not saved");
                SetupWorld(game.state);world.automation.Sync(game.state);yaw=pitch=vertical=0;body.transform.rotation=Quaternion.identity;view.transform.localRotation=Quaternion.identity;
                panel="";Lock(true);Notify(Text("Demonstracao pronta! F1 usinas | F2 agua | F3 maquinas | F4 energia | F5 neve | B gestao","Demo ready! F1 plants | F2 water | F3 machines | F4 energy | F5 snow | B management"));
            }catch(Exception e){Debug.LogException(e);StopGame();panel="main";Notify(e.Message);}
        }
        void DemoInput()
        {
            if(!demoMode||panel!=""||AutomationBusy||Keyboard.current==null)return;
            var key=Keyboard.current;if(key.f4Key.wasPressedThisFrame&&session.IsHost){session.authority.InfiniteEnergy=!session.authority.InfiniteEnergy;Notify(session.authority.InfiniteEnergy?Text("Energia infinita: usinas e equipamentos pilotados","Infinite energy: plants and piloted equipment"):Text("Consumo normal de energia","Normal energy consumption"));return;}if(key.f6Key.wasPressedThisFrame&&session.IsHost){SnowLab.Build(session.authority.state.volume);Notify(Text("Laboratorio de neve reconstruido","Snow lab rebuilt"));return;}
            int index=key.f1Key.wasPressedThisFrame?0:key.f2Key.wasPressedThisFrame?1:key.f3Key.wasPressedThisFrame?2:key.f5Key.wasPressedThisFrame?3:-1;
            if(index<0)return;
            Vector3 p=AutomationDemo.Viewpoint(index);body.enabled=false;body.transform.position=p;body.enabled=true;
            Me.position=p;yaw=pitch=vertical=0;body.transform.rotation=Quaternion.identity;view.transform.localRotation=Quaternion.identity;
        }
        void DrawDemoStatus()
        {
            if(!demoMode||panel!=""||session?.snapshot?.automation==null)return;
            var a=session.snapshot.automation;
            Box(new Rect(400,24,490,152),new Color(.025f,.065f,.1f,.94f));
            Label(414,31,462,Text("MUNDO DE DEMONSTRACAO - NAO SALVA","DEMO WORLD - NOT SAVED"),small);
            Label(414,53,462,Text("Agua vendida: ","Water sold: ")+a.waterSold.ToString("F1")+" L   |   $ "+a.waterRevenue.ToString("F2"),small);
            Label(414,77,462,Text("F1 Usinas  F2 Agua  F3 Robos, drones e dirigiveis  B Gestao","F1 Plants  F2 Water  F3 Robots, drones, vehicles  B Management"),small);
            Label(414,125,462,Text("F5 Laboratorio de neve    F6 Reconstruir laboratorio","F5 Snow lab    F6 Rebuild lab"),small);
            Label(414,101,462,Text("F4 Energia: ","F4 Energy: ")+(session.IsHost&&session.authority.InfiniteEnergy?Text("infinita (usinas e equipamentos)","infinite (plants and equipment)"):Text("consumo normal","normal consumption")),small);
        }
    }
}
