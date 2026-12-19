namespace MeltAntarctica
{
    public sealed partial class AutomationRules
    {
        static MachineSpec VehicleDockSpecification()=>new MachineSpec{title="Estação de recarga veicular",price=7000,radius=4.8f,chargeKW=180,docks=1};
        void InstallThermalVehicles(){
            // IDs 19/20 deliberately stay unchanged: old cannons become vehicles.
            if(specs==null||specs.Length<22)return;
            if(specs[19].battery<=0||specs[19].title.Contains("Dirigível")){specs[19]=new MachineSpec{title="Canhão térmico veicular básico",price=18000,radius=1.6f,battery=8,speed=8,driveKW=18,workKW=80,workPower=100,beamRadius=2.2f,range=40,hoverHeight=5};}
            if(specs[20].battery<=0||specs[20].title.Contains("Dirigível")){specs[20]=new MachineSpec{title="Canhão térmico veicular avançado",price=38000,radius=2.1f,battery=24,speed=7,driveKW=28,workKW=160,workPower=260,beamRadius=3.4f,range=60,hoverHeight=7};}
        }
    }
}
