namespace MeltAntarctica
{
    public sealed partial class AutomationRules
    {
        static MachineSpec VehicleDockSpecification()=>new MachineSpec{title="Estação de recarga veicular",price=7000,radius=4.8f,chargeKW=180,docks=1};
        void InstallThermalVehicles(){
            // Keep saved IDs for the retired basic vehicle, the manual advanced vehicle and its dock.
            if(specs==null||specs.Length<KindCount)return;
            if(specs[19].battery<=0||specs[19].title.Contains("Dirigível")){specs[19]=new MachineSpec{title="Canhão térmico veicular básico",price=18000,radius=1.6f,battery=8,speed=8,driveKW=18,workKW=80,workPower=100,beamRadius=2.2f,range=40,hoverHeight=5};}
            if(specs[20].battery<=0||specs[20].title.Contains("Dirigível")){specs[20]=new MachineSpec{title="Canhão térmico veicular avançado",price=38000,radius=2.1f,battery=24,speed=7,driveKW=28,workKW=160,workPower=260,beamRadius=3.4f,range=60,hoverHeight=7};}
            if(specs[(int)MachineKind.AutomaticThermalVehicle]==null){
                var advanced=specs[(int)MachineKind.AdvancedThermalCannon];
                specs[(int)MachineKind.AutomaticThermalVehicle]=new MachineSpec{
                    title="Carro térmico avançado automático", price=48000, radius=advanced.radius,
                    battery=advanced.battery, speed=advanced.speed, driveKW=advanced.driveKW,
                    workKW=advanced.workKW, workPower=advanced.workPower, beamRadius=advanced.beamRadius, range=advanced.range
                };
            }
        }
        // Catalogue balance, also applied to the rules stored in older saves (they carry their own copy).
        // Version 1 (Dec 2026): melting pays $8/m³, so automation and vehicles cost more and the late-game
        // machines melt much more: drones 2.5x, the saucer about 3x with a far bigger battery.
        // Version 2 (Dec 2026): priced from melt tests. The manual car (28 m³/s piloted) sits between EX-1 and
        // EX-2; wider drone beams, because narrow beams barely melt with the gradual melting.
        public int balanceVersion;
        const int BalanceVersion=2;
        // Called from Validate, which runs on the catalogue load and on every save load, never from the
        // constructor: JsonUtility keeps constructor values for fields an old save lacks.
        void ApplyBalance(){
            if(balanceVersion>=BalanceVersion||specs==null||specs.Length<KindCount)return;
            void Set(MachineKind kind,int price,float workPower=-1){var s=specs[(int)kind];if(s==null)return;s.price=price;if(workPower>=0)s.workPower=workPower;}
            Set(MachineKind.ThermalDrone,15000,25);Set(MachineKind.AdvancedThermalDrone,30000,55);
            // Heat is limited by the surface a beam reaches, so stronger drones also get a wider beam.
            if(specs[(int)MachineKind.ThermalDrone]!=null)specs[(int)MachineKind.ThermalDrone].beamRadius=2.8f;if(specs[(int)MachineKind.AdvancedThermalDrone]!=null)specs[(int)MachineKind.AdvancedThermalDrone].beamRadius=3.8f;Set(MachineKind.DroneStation,8000);
            Set(MachineKind.VehicleDock,15000);Set(MachineKind.AdvancedThermalCannon,75000);Set(MachineKind.AutomaticThermalVehicle,60000);
            var saucer=specs[(int)MachineKind.ThermalSaucer];if(saucer!=null){saucer.price=1400000;saucer.workPower=3600;saucer.battery=360;saucer.workKW=360;}
            balanceVersion=BalanceVersion;
        }
    }
}
