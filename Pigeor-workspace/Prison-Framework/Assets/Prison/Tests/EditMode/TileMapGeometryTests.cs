using NUnit.Framework;
using Prison.Editor;
using Prison.Runtime;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class TileMapGeometryTests
    {
        [Test] public void ImportGeometryUsesExactSizeLayerAndOriginEvenWithOffCenterSprite()
        {
            var asset = ScriptableObject.CreateInstance<TileMapAsset>();
            asset.data = new TileMapData { format = "prison.tilemap", version = 1, name = "Geometry", width = 2, height = 1, cellSize = .5f, tiles = new[] { 1, 1 } };
            var texture = new Texture2D(4, 4);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero, 2);
            GameObject root = null;
            try
            {
                root = TileMapImporterWindow.GenerateGeometry(asset, sprite, new Vector2(10, 20));
                Physics2D.SyncTransforms();
                var collider = root.GetComponentInChildren<BoxCollider2D>(); var renderer = root.GetComponentInChildren<SpriteRenderer>();
                Assert.AreEqual(1, root.GetComponentsInChildren<BoxCollider2D>().Length);
                Assert.AreEqual(9, collider.gameObject.layer);
                Assert.Less(Vector2.Distance(collider.bounds.center, new Vector2(10.5f, 20.25f)), .001f);
                Assert.Less(Vector2.Distance(collider.bounds.size, new Vector2(1, .5f)), .001f);
                Assert.Less(Vector2.Distance(renderer.bounds.center, collider.bounds.center), .001f);
                Assert.Less(Vector2.Distance(renderer.bounds.size, collider.bounds.size), .001f);
            }
            finally { if (root != null) Object.DestroyImmediate(root); Object.DestroyImmediate(sprite); Object.DestroyImmediate(texture); Object.DestroyImmediate(asset); }
        }
    }
}
