using System;
namespace MeltAntarctica
{
    public enum TutorialStep { Move,Melt,Recharge,Map,Earn,Report,Buy,Done }
    // The first lap of the game loop, in every new expedition. The basics (walk, melt, recharge, read the map) are ticked
    // off one by one and kept in Worker.tutorial; the rest is read from the expedition itself, so a player who runs ahead
    // is never asked for something already done.
    public static class Tutorial
    {
        // Values of PersonalSettings.tutorial. Only the switch in the settings turns the tutorial off.
        public const int On=0,Off=2;
        // Values of Worker.tutorial: how many basics are done, or skipped for the whole expedition.
        public const int Basics=(int)TutorialStep.Earn,Skipped=99;
        public const float WalkMetres=5,TurnDegrees=70,MapSeconds=6,RechargeAmount=20;public const double FirstMelt=1.5;
        // Enough for the first power upgrade of the starting dryer, whatever it costs.
        public static int Goal(Worker w)=>Expedition.UpgradePrice(w,0);
        public static int Earned(Worker w,bool infiniteMoney)=>(infiniteMoney?0:w.money)+w.ReportValue;
        // An expedition from before the tutorial kept its progress: whoever has melted a bit knows the basics.
        public static int Resume(Worker w)=>w.tutorial==0&&w.meltedVolume>=FirstMelt?Basics:w.tutorial;
        static bool Bought(ExpeditionState state,Worker w)
        {
            if(w.owned!=1||w.exosuits!=0||Array.Exists(w.upgrades,level=>level>0))return true;
            var machines=state.automation?.machines;if(machines!=null)foreach(var m in machines)if(m.owner==w.id)return true;return false;
        }
        public static TutorialStep Step(ExpeditionState state,Worker w,int basics)
        {
            if(basics>=Skipped||Bought(state,w))return TutorialStep.Done;
            if(basics<Basics)return (TutorialStep)Math.Max(0,basics);
            // With the development free money the balance says nothing, so the first report stands for it.
            if(state.infiniteMoney?w.reportsSent>0:w.money>=Goal(w))return TutorialStep.Buy;
            return Earned(w,state.infiniteMoney)>=Goal(w)?TutorialStep.Report:TutorialStep.Earn;
        }
    }
}
