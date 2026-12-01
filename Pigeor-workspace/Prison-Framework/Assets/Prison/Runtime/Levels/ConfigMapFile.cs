using System.IO;
using UnityEngine;

namespace Prison.Runtime
{
    public static class ConfigMapFile
    {
        public static string DefaultPath=>Application.isEditor?Path.Combine(Application.dataPath,"Config/map.json"):Path.GetFullPath(Path.Combine(Application.dataPath,"../Config/map.json"));
        public static TileMapData Load(string path=null)
        {
            path=path??DefaultPath;
            if(!File.Exists(path))throw new FileNotFoundException("找不到地图文件："+path);
            if(new FileInfo(path).Length>2*1024*1024)throw new IOException("map.json 超过 2 MB。");
            return TileMapData.Parse(File.ReadAllText(path));
        }
    }
}
