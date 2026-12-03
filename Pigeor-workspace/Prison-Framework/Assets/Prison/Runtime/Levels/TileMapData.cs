using System;
using System.Collections.Generic;
using UnityEngine;

namespace Prison.Runtime
{
    [Serializable]
    public sealed class MapLevelInfo
    {
        public string id,artwork;
        public Vector2 spawn,goalCenter,goalSize;
        public float fallLimit=-5,cameraHeadroom=8;
        public bool verticalCamera;
        public void Validate(float width,float height)
        {
            bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
            if(!Finite(spawn.x)||!Finite(spawn.y)||spawn.x<0||spawn.x>width||spawn.y<0||spawn.y>height)throw new ArgumentException("地图出生点超出范围。");
            if(!Finite(goalCenter.x)||!Finite(goalCenter.y)||!Finite(goalSize.x)||!Finite(goalSize.y)||goalSize.x<=0||goalSize.y<=0||goalCenter.x-goalSize.x*.5f<0||goalCenter.x+goalSize.x*.5f>width||goalCenter.y-goalSize.y*.5f<0||goalCenter.y+goalSize.y*.5f>height)throw new ArgumentException("地图终点范围无效。");
            if(!Finite(fallLimit)||!Finite(cameraHeadroom)||cameraHeadroom<0||cameraHeadroom>32)throw new ArgumentException("地图镜头或坠落参数无效。");
            if(artwork!=null&&artwork.Length>80)throw new ArgumentException("地图美术名称过长。");
        }
    }
    [Serializable]
    public sealed class TileMapData
    {
        public string format;
        public int version;
        public string name;
        public int width, height;
        public float cellSize;
        // Flattened rows, bottom to top: index = y * width + x.
        public int[] tiles;
        public MapLevelInfo level;

        public static TileMapData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > 2 * 1024 * 1024) throw new ArgumentException("地图 JSON 为空或超过 2 MB。");
            var data = JsonUtility.FromJson<TileMapData>(json);
            if (data == null) throw new ArgumentException("无法读取地图。");
            // Unity's inline serializer can materialize a null optional class as
            // an empty object when an older map is round-tripped with ToJson.
            if(data.level!=null&&string.IsNullOrEmpty(data.level.id)&&string.IsNullOrEmpty(data.level.artwork)&&data.level.spawn==Vector2.zero&&data.level.goalCenter==Vector2.zero&&data.level.goalSize==Vector2.zero)data.level=null;
            data.Validate(); return data;
        }
        public void Validate()
        {
            if (format != "prison.tilemap" || version != 1) throw new ArgumentException("地图格式或版本不支持。");
            if (width < 1 || width > 256 || height < 1 || height > 256) throw new ArgumentException("地图宽高必须在 1–256 格之间。");
            if (float.IsNaN(cellSize) || float.IsInfinity(cellSize) || cellSize < .25f || cellSize > 4) throw new ArgumentException("每格尺寸必须在 0.25–4 之间。");
            if (string.IsNullOrWhiteSpace(name) || name.Length > 80) throw new ArgumentException("地图名称必须为 1–80 个字符。");
            if (tiles == null || tiles.Length != width * height) throw new ArgumentException("砖块数量与地图尺寸不符。");
            foreach (int tile in tiles) if (tile != 0 && tile != 1) throw new ArgumentException("砖块仅支持空气 0 和墙体 1。");
            level?.Validate(width*cellSize,height*cellSize);
        }
        public List<RectInt> MergeWalls()
        {
            Validate();
            var used = new bool[tiles.Length]; var result = new List<RectInt>();
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                int start = y * width + x;
                if (used[start] || tiles[start] == 0) continue;
                int w = 1;
                while (x + w < width && tiles[start + w] == 1 && !used[start + w]) w++;
                int h = 1;
                while (y + h < height)
                {
                    bool complete = true;
                    for (int dx = 0; dx < w; dx++) { int i = (y + h) * width + x + dx; if (used[i] || tiles[i] != 1) { complete = false; break; } }
                    if (!complete) break; h++;
                }
                for (int dy = 0; dy < h; dy++) for (int dx = 0; dx < w; dx++) used[(y + dy) * width + x + dx] = true;
                result.Add(new RectInt(x, y, w, h));
            }
            return result;
        }
    }
}
