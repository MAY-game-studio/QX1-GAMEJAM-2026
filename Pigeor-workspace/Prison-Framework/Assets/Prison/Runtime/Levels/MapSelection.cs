using System;
using System.Collections.Generic;
using System.IO;
namespace Prison.Runtime
{
    public sealed class MapChoice
    {
        public string Path{get;}public string Name{get;}public string Artwork{get;}public string Error{get;}
        public MapChoice(string path)
        {
            Path=path;
            try{var data=ConfigMapFile.Load(path);Name=data.name;Artwork=data.level?.artwork;}
            catch(Exception e)when(e is ArgumentException||e is IOException||e is UnauthorizedAccessException){Name=System.IO.Path.GetFileNameWithoutExtension(path);Error=e.Message;}
        }
    }
    public static class MapSelection
    {
        public static int PickRandom(IReadOnlyList<MapChoice> maps,Func<int,int> choose=null)
        {
            var valid=new List<int>();for(int i=0;i<maps.Count;i++)if(maps[i].Error==null)valid.Add(i);
            if(valid.Count==0)return -1;
            int slot=(choose??(count=>UnityEngine.Random.Range(0,count)))(valid.Count);
            return valid[UnityEngine.Mathf.Clamp(slot,0,valid.Count-1)];
        }
        public static IReadOnlyList<MapChoice> Discover()
        {
            var choices=new List<MapChoice>{new MapChoice(ConfigMapFile.DefaultPath)};
            var directory=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(ConfigMapFile.DefaultPath),"Maps");
            if(Directory.Exists(directory))
            {
                var files=Directory.GetFiles(directory,"*.json");Array.Sort(files,StringComparer.OrdinalIgnoreCase);
                foreach(var file in files)choices.Add(new MapChoice(file));
            }
            return choices.AsReadOnly();
        }
    }
}
