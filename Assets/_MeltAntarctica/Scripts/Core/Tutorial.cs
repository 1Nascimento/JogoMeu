using System;
namespace MeltAntarctica
{
    public enum TutorialStep { Melt,Report,Buy,Done }
    // The first lap of the game loop, read from the expedition itself: melt, get paid, buy. Nothing here blocks the
    // player, and any order works, because each step only asks what is still missing.
    public static class Tutorial
    {
        // Values of PersonalSettings.tutorial. 1 also means on: the first version used it for "running".
        public const int On=0,Finished=2;
        // Enough for the first power level of the starting dryer, whatever it costs.
        public static int Goal(Worker w)=>Expedition.UpgradePrice(w,0);
        public static int Earned(Worker w,bool infiniteMoney)=>(infiniteMoney?0:w.money)+w.ReportValue;
        static bool Bought(ExpeditionState state,Worker w)
        {
            if(w.owned!=1||w.exosuits!=0||Array.Exists(w.upgrades,level=>level>0))return true;
            var machines=state.automation?.machines;if(machines!=null)foreach(var m in machines)if(m.owner==w.id)return true;return false;
        }
        public static TutorialStep Step(ExpeditionState state,Worker w)
        {
            if(Bought(state,w))return TutorialStep.Done;
            // With the development free money the balance says nothing, so the first report stands for it.
            if(state.infiniteMoney?w.reportsSent>0:w.money>=Goal(w))return TutorialStep.Buy;
            return Earned(w,state.infiniteMoney)>=Goal(w)?TutorialStep.Report:TutorialStep.Melt;
        }
    }
}
