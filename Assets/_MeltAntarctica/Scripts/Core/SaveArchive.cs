using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace MeltAntarctica
{
    // What the menu shows about a saved expedition, without loading its world.
    public sealed class SaveInfo { public string path;public int money;public float progress;public DateTime played; }
    // Starting another expedition never throws the saved one away: it is copied here first and can be brought back.
    public static class SaveArchive
    {
        public const string Folder="old-expeditions";
        // Only the fields the menu needs. JsonUtility skips the rest, so the terrain is not decoded.
        [Serializable] class Header{public float savedProgress=-1;public Cell[] ice;public Owner[] players;}
        [Serializable] class Cell{public int region;public float size,remaining=1;}
        [Serializable] class Owner{public int id,money;}
        public static bool Exists(string save)=>File.Exists(save)||File.Exists(save+".bak");
        static string FolderOf(string save)=>Path.Combine(Path.GetDirectoryName(save),Folder);
        static SaveInfo PeekFile(string path)
        {
            try{
                if(!File.Exists(path))return null;var h=JsonUtility.FromJson<Header>(File.ReadAllText(path));if(h==null||h.ice==null||h.ice.Length==0||h.players==null)return null;
                var owner=Array.Find(h.players,p=>p.id==0);
                return new SaveInfo{path=path,money=owner==null?0:owner.money,progress=h.savedProgress>=0?h.savedProgress:FromCells(h.ice),played=File.GetLastWriteTime(path)};
            }catch(Exception e) when(e is IOException||e is ArgumentException||e is UnauthorizedAccessException){return null;}
        }
        // Saves from before savedProgress: the depth of each map cell is close enough for a menu.
        static float FromCells(Cell[] ice)
        {
            double sum=0;for(int region=0;region<2;region++){double all=0,left=0;foreach(var c in ice)if(c.region==region){all+=c.size;left+=c.size*c.remaining;}if(all>0)sum+=1-left/all;}
            return Mathf.Clamp01((float)(sum/2));
        }
        // The save, or its automatic backup when the save itself cannot be read: the same order SaveStore.Read uses.
        public static SaveInfo Peek(string save)=>PeekFile(save)??PeekFile(save+".bak");
        public static bool Any(string save){string folder=FolderOf(save);return Directory.Exists(folder)&&Directory.GetFiles(folder,"*.json").Length>0;}
        public static List<SaveInfo> List(string save)
        {
            var found=new List<SaveInfo>();string folder=FolderOf(save);if(!Directory.Exists(folder))return found;
            foreach(string file in Directory.GetFiles(folder,"*.json")){var info=PeekFile(file);if(info!=null)found.Add(info);}
            found.Sort((a,b)=>b.played.CompareTo(a.played));return found;
        }
        // Throws when the copy cannot be made: the caller must then leave the saved expedition alone.
        public static string Store(string save)
        {
            if(!Exists(save))return null;string source=Peek(save)?.path??(File.Exists(save)?save:save+".bak"),folder=FolderOf(save);Directory.CreateDirectory(folder);
            string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss",System.Globalization.CultureInfo.InvariantCulture),target=Path.Combine(folder,stamp+".json");
            for(int n=2;File.Exists(target);n++)target=Path.Combine(folder,stamp+"-"+n+".json");
            // Under another name until it is whole, so a full disk cannot leave half a copy in the list.
            string partial=target+".tmp";File.Copy(source,partial,true);
            if(new FileInfo(partial).Length!=new FileInfo(source).Length)throw new IOException("Incomplete copy");
            File.Move(partial,target);return target;
        }
        // Brings an old expedition back. The current one takes its place in the archive.
        public static void Restore(string save,string archived)
        {
            if(PeekFile(archived)==null)throw new InvalidDataException("Unreadable expedition");Store(save);
            string partial=save+".tmp";File.Copy(archived,partial,true);
            if(File.Exists(save))File.Replace(partial,save,save+".bak");else File.Move(partial,save);
            File.Delete(archived);
        }
        // For good, and only what the player chose. The backup of the current save goes too, or Continue would bring it back.
        public static void Delete(string save,string path)
        {
            if(path==save||path==save+".bak"){File.Delete(save+".bak");File.Delete(save);return;}
            if(Path.GetFullPath(Path.GetDirectoryName(path))!=Path.GetFullPath(FolderOf(save)))throw new InvalidOperationException("Not a kept expedition");
            File.Delete(path);
        }
    }
}
