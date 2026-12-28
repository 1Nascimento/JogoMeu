namespace MeltAntarctica
{
    public sealed partial class AutomationRules
    {
        const string CarTitle="Carro térmico",AutopilotTitle="Piloto automático do carro";
        static MachineSpec VehicleDockSpecification()=>new MachineSpec{title="Estação de recarga veicular",price=7000,radius=4.8f,chargeKW=180,docks=1};
        void InstallThermalVehicles(){
            // Keep saved IDs for the retired basic vehicle, the manual advanced vehicle and its dock.
            if(specs==null||specs.Length<KindCount)return;
            if(specs[19].battery<=0||specs[19].title.Contains("Dirigível")){specs[19]=new MachineSpec{title="Canhão térmico veicular básico",price=18000,radius=1.6f,battery=8,speed=8,driveKW=18,workKW=80,workPower=100,beamRadius=2.2f,range=40,hoverHeight=5};}
            if(specs[20].battery<=0||specs[20].title.Contains("Dirigível")){specs[20]=new MachineSpec{title="Canhão térmico veicular avançado",price=38000,radius=2.1f,battery=24,speed=7,driveKW=28,workKW=160,workPower=260,beamRadius=3.4f,range=60,hoverHeight=7};}
            if(specs[(int)MachineKind.AutomaticThermalVehicle]==null){
                var advanced=specs[(int)MachineKind.AdvancedThermalCannon];
                specs[(int)MachineKind.AutomaticThermalVehicle]=new MachineSpec{
                    title=AutopilotTitle, price=48000, radius=advanced.radius,
                    battery=advanced.battery, speed=advanced.speed, driveKW=advanced.driveKW,
                    workKW=advanced.workKW, workPower=advanced.workPower, beamRadius=advanced.beamRadius, range=advanced.range
                };
            }
        }
        // Catalogue balance is migrated once for both Resources and the copies stored in saves.
        // Version 3: separate the manual thermal ladder from the automation premium; price a
        // complete extraction/water chain, not its individual heat number. Storage can only grow
        // so an existing save never loses ice, water, charge, owned machines or player money.
        // Version 4: one thermal car. It keeps version 3's manual price and power, and the autopilot is an upgrade for
        // the difference to version 3's automatic car (60k), so the car that works alone still costs 210k in all.
        // The old automatic car's slot now holds the autopilot in the catalogue.
        public int balanceVersion;
        const int BalanceVersion=4;
        // Keep this outside the constructor: JsonUtility retains constructor field values when
        // a legacy save omits a field. Validate runs after deserialization and catalogue loading.
        void ApplyBalance(){
            if(balanceVersion>=BalanceVersion||specs==null||specs.Length<KindCount)return;
            if(balanceVersion<3)ApplyProgression();
            var car=specs[(int)MachineKind.AdvancedThermalCannon];car.title=CarTitle;
            var pilot=specs[(int)MachineKind.AutomaticThermalVehicle];pilot.title=AutopilotTitle;pilot.price=60000;
            balanceVersion=BalanceVersion;
        }
        void ApplyProgression(){
            MachineSpec Set(MachineKind kind,int price,float workPower=-1){
                var s=specs[(int)kind];if(s==null)return null;
                s.price=price;if(workPower>=0)s.workPower=workPower;return s;
            }
            void Battery(MachineSpec s,float minimum){if(s!=null)s.battery=UnityEngine.Mathf.Max(s.battery,minimum);}
            Set(MachineKind.Plant,2500);
            var advancedPlant=Set(MachineKind.AdvancedPlant,7500);
            if(advancedPlant!=null){advancedPlant.outputKW=240;advancedPlant.chargeKW=90;}
            var breaker=Set(MachineKind.Breaker,3500,6);Battery(breaker,.4f);
            if(breaker!=null){breaker.workKW=12;breaker.speed=2.1f;breaker.cargo=UnityEngine.Mathf.Max(breaker.cargo,3);}
            var advancedBreaker=Set(MachineKind.AdvancedBreaker,8500,16);Battery(advancedBreaker,1.2f);
            if(advancedBreaker!=null){advancedBreaker.workKW=24;advancedBreaker.speed=3;advancedBreaker.cargo=UnityEngine.Mathf.Max(advancedBreaker.cargo,8);}
            Set(MachineKind.Belt,250);beltSpeed=1.25f;
            Set(MachineKind.WaterMelter,2500);Set(MachineKind.Tank,1000);Set(MachineKind.Purifier,3000);
            Set(MachineKind.Seller,2000);Set(MachineKind.Pipe,150);
            var splitter=Set(MachineKind.Splitter,1000);if(splitter!=null)splitter.processRate=.6f;
            iceLitres=900;purificationYield=.9f;rawPrice=.06f;purePrice=.14f;
            var drone=Set(MachineKind.ThermalDrone,12500,25);Battery(drone,.8f);
            if(drone!=null){drone.beamRadius=2.8f;drone.workKW=14;}
            var advancedDrone=Set(MachineKind.AdvancedThermalDrone,30000,65);Battery(advancedDrone,2.4f);
            if(advancedDrone!=null){advancedDrone.beamRadius=3.8f;advancedDrone.workKW=28;}
            Set(MachineKind.DroneStation,8000);Set(MachineKind.VehicleDock,12000);
            var manual=Set(MachineKind.AdvancedThermalCannon,150000,1100);Battery(manual,24);
            if(manual!=null){manual.beamRadius=4.2f;manual.workKW=80;}
            var automatic=Set(MachineKind.AutomaticThermalVehicle,210000,1300);Battery(automatic,24);
            if(automatic!=null){automatic.beamRadius=4;automatic.workKW=90;}
            var saucer=Set(MachineKind.ThermalSaucer,600000,2600);Battery(saucer,360);
            if(saucer!=null)saucer.workKW=180;
            // Retired kinds (including the original basic cannon) retain their refund prices.
        }
    }
}
