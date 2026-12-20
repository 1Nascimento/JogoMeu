using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
namespace MeltAntarctica
{
    public static class VolumeCodec
    {
        public static string Encode(Dictionary<int,FrozenMass> values){using(var output=new MemoryStream()){using(var zip=new DeflateStream(output,System.IO.Compression.CompressionLevel.Fastest,true))using(var writer=new BinaryWriter(zip)){writer.Write(values.Count);foreach(var p in values){writer.Write(p.Key);writer.Write(p.Value.ice);writer.Write(p.Value.snow);}}return Convert.ToBase64String(output.ToArray());}}
        public static Dictionary<int,FrozenMass> Decode(string value,bool legacy=false){if(string.IsNullOrEmpty(value)||value.Length>16777216)throw new InvalidDataException("Invalid volume packet");try{using(var input=new MemoryStream(Convert.FromBase64String(value)))using(var zip=new DeflateStream(input,CompressionMode.Decompress))using(var reader=new BinaryReader(zip)){int count=reader.ReadInt32();if(count<0||count>2000000)throw new InvalidDataException("Volume count limit");var result=new Dictionary<int,FrozenMass>(count);for(int i=0;i<count;i++){int id=reader.ReadInt32();float ice=reader.ReadSingle(),snow=reader.ReadSingle();if(id<0||id>=(legacy?VolumeWorld.NX*IceLandscape.LegacyRows*3*VolumeWorld.NY:VolumeWorld.Count)||!Expedition.Finite(ice)||!Expedition.Finite(snow)||ice<0||snow<0||ice+snow>1.0001f||!result.TryAdd(legacy?VolumeWorld.Id(id%VolumeWorld.NX,id/(VolumeWorld.NX*IceLandscape.LegacyRows*3),id/VolumeWorld.NX%(IceLandscape.LegacyRows*3)+IceLandscape.ShoreRows*3):id,new FrozenMass(ice,snow)))throw new InvalidDataException("Invalid frozen mass");}if(zip.ReadByte()!=-1)throw new InvalidDataException("Trailing volume data");return result;}}catch(FormatException e){throw new InvalidDataException("Invalid volume encoding",e);}}
    }
}
