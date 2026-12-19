using Unity.Profiling;

namespace MeltAntarctica
{
    public static class GamePerformance
    {
        public static readonly ProfilerMarker Simulation=new ProfilerMarker("Melt.Simulation"),World=new ProfilerMarker("Melt.World"),Plumbing=new ProfilerMarker("Melt.Plumbing"),Navigation=new ProfilerMarker("Melt.Navigation"),Water=new ProfilerMarker("Melt.Water"),Terrain=new ProfilerMarker("Melt.Terrain");
        public static long HydraulicQueries,GroundQueries,NavigationSearches;
    }
}
