using System;
namespace MeltAntarctica
{
    public sealed class FrameRateMeter
    {
        double elapsed;int frames;
        public double Fps{get;private set;}public double Milliseconds{get;private set;}
        public string Text{get;private set;}="FPS: —";
        public bool Sample(double seconds){if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<=0)return false;elapsed+=seconds;frames++;if(elapsed<.25)return false;Fps=frames/elapsed;Milliseconds=elapsed*1000/frames;Text="FPS: "+Math.Round(Fps).ToString("F0")+"  ·  "+Milliseconds.ToString("F1")+" ms";elapsed=0;frames=0;return true;}
        public void Reset(){elapsed=0;frames=0;Fps=Milliseconds=0;Text="FPS: —";}
    }
}
