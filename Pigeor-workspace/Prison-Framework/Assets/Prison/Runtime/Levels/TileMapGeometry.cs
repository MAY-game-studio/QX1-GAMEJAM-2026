using System;
using UnityEngine;
namespace Prison.Runtime
{
    public static class TileMapGeometry
    {
        public static GameObject Generate(TileMapAsset asset, Sprite sprite, Vector2 origin)
        {
            if (asset == null || asset.data == null || sprite == null) throw new ArgumentException("地图资产或 Sprite 未指定。");
            var walls = asset.data.MergeWalls();
            var root = new GameObject("TileMap · " + asset.data.name); root.transform.position = origin;
            root.AddComponent<TileMapRoot>().source = asset;
            float size = asset.data.cellSize;
            foreach (var rect in walls)
            {
                var wall = new GameObject("Wall " + rect.x + "," + rect.y); wall.layer = 9;
                wall.transform.SetParent(root.transform, false);
                wall.transform.localPosition = new Vector3((rect.x + rect.width * .5f) * size, (rect.y + rect.height * .5f) * size, 0);
                var wallSize = new Vector2(rect.width * size, rect.height * size);
                wall.AddComponent<BoxCollider2D>().size = wallSize;
                var visual = new GameObject("Visual"); visual.transform.SetParent(wall.transform, false);
                Vector3 scale = new Vector3(wallSize.x / sprite.bounds.size.x, wallSize.y / sprite.bounds.size.y, 1);
                visual.transform.localScale = scale;
                visual.transform.localPosition = -Vector3.Scale(sprite.bounds.center, scale);
                var renderer = visual.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = new Color(.72f, .63f, .49f);
            }
            return root;
        }
    }
}
