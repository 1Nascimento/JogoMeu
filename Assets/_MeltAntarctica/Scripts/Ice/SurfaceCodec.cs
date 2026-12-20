using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
namespace MeltAntarctica
{
    public static class SurfaceCodec
    {
        public static string Encode(float[] surface)
        {
            if(surface==null||surface.Length!=IceLandscape.FineCount)throw new InvalidDataException("Invalid surface length");
            using(var output=new MemoryStream()) {
                using(var compressed=new DeflateStream(output,System.IO.Compression.CompressionLevel.Fastest,true)) {
                    var bytes=new byte[surface.Length*2];
                    for(int i=0;i<surface.Length;i++) {
                        if(!Expedition.Finite(surface[i])||surface[i]<0||surface[i]>1)throw new InvalidDataException("Invalid surface value");
                        ushort n=(ushort)Mathf.CeilToInt(surface[i]*65535);bytes[i*2]=(byte)n;bytes[i*2+1]=(byte)(n>>8);
                    }
                    compressed.Write(bytes,0,bytes.Length);
                }
                return Convert.ToBase64String(output.ToArray());
            }
        }
        public static float[] Decode(string text,float[] reuse=null,int count=IceLandscape.FineCount)
        {
            if(string.IsNullOrEmpty(text)||text.Length>1500000||count!=IceLandscape.FineCount&&count!=IceLandscape.Columns*IceLandscape.LegacyRows*64)throw new InvalidDataException("Invalid compressed surface");
            byte[] packed;try{packed=Convert.FromBase64String(text);}catch(FormatException e){throw new InvalidDataException("Invalid surface encoding",e);}
            using(var input=new MemoryStream(packed))using(var compressed=new DeflateStream(input,CompressionMode.Decompress)) {
                var bytes=new byte[count*2];int offset=0;
                while(offset<bytes.Length){int n=compressed.Read(bytes,offset,bytes.Length-offset);if(n==0)throw new InvalidDataException("Truncated surface");offset+=n;}
                if(compressed.ReadByte()!=-1)throw new InvalidDataException("Surface exceeds map size");
                var result=reuse!=null&&reuse.Length==count?reuse:new float[count];
                for(int i=0;i<result.Length;i++)result[i]=(bytes[i*2]|bytes[i*2+1]<<8)/65535f;
                return result;
            }
        }
    }
}
