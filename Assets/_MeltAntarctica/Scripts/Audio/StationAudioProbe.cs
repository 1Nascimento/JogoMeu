using System;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    // Diagnostic-only listener capture: no changes to the operating system volume.
    public sealed class StationAudioProbe:MonoBehaviour
    {
        readonly object gate=new object();float[] samples;int count,channels=2,rate;bool recording;
        public void Begin(int seconds=20){rate=AudioSettings.outputSampleRate;lock(gate){samples=new float[rate*2*seconds];count=0;recording=true;}}
        void OnAudioFilterRead(float[] data,int channelCount){lock(gate){if(!recording||samples==null)return;channels=channelCount;int take=Math.Min(data.Length,samples.Length-count);Array.Copy(data,0,samples,count,take);count+=take;}}
        public int Save(string path){lock(gate){recording=false;using(var writer=new BinaryWriter(File.Create(path))){int bytes=count*2;writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+bytes);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)channels);writer.Write(rate);writer.Write(rate*channels*2);writer.Write((short)(channels*2));writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(bytes);for(int i=0;i<count;i++)writer.Write((short)(Math.Max(-1,Math.Min(1,samples[i]))*32767));}return count;}}
    }
}
