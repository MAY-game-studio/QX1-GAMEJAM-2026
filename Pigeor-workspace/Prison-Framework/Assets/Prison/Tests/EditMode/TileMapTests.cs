using System;
using NUnit.Framework;
using Prison.Runtime;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class TileMapTests
    {
        private static TileMapData Data(int width, int height, int[] tiles)
        { return new TileMapData { format = "prison.tilemap", version = 1, name = "Test", width = width, height = height, cellSize = 1, tiles = tiles }; }
        [Test] public void JsonRoundTripPreservesBottomLeftIndex()
        {
            var map = Data(3, 2, new[] { 1, 0, 0, 0, 0, 1 });
            var copy = TileMapData.Parse(JsonUtility.ToJson(map));
            var rects = copy.MergeWalls(); Assert.AreEqual(2, rects.Count);
            Assert.AreEqual(new RectInt(0, 0, 1, 1), rects[0]); Assert.AreEqual(new RectInt(2, 1, 1, 1), rects[1]);
        }
        [Test] public void SolidRectangleMergesToSingleColliderRegion()
        { var map = Data(3, 2, new[] { 1, 1, 1, 1, 1, 1 }); CollectionAssert.AreEqual(new[] { new RectInt(0, 0, 3, 2) }, map.MergeWalls()); }
        [Test] public void MergeNeverFillsAirOrOverlapsWalls()
        {
            var map = Data(4, 3, new[] { 1, 1, 0, 1, 1, 0, 0, 1, 1, 1, 1, 1 });
            int[] coverage = new int[map.tiles.Length];
            foreach (var r in map.MergeWalls()) for (int y = r.yMin; y < r.yMax; y++) for (int x = r.xMin; x < r.xMax; x++) coverage[y * map.width + x]++;
            CollectionAssert.AreEqual(map.tiles, coverage);
        }
        [Test] public void InvalidTilesDimensionsAndVersionAreRejected()
        {
            var map = Data(1, 1, new[] { 2 }); Assert.Throws<ArgumentException>(() => map.Validate());
            map.tiles = new[] { 1 }; map.width = 257; Assert.Throws<ArgumentException>(() => map.Validate());
            map.width = 1; map.version = 2; Assert.Throws<ArgumentException>(() => map.Validate());
        }
        [Test] public void EmptyMapCreatesNoWallRectangles()
        { Assert.IsEmpty(Data(2, 2, new[] { 0, 0, 0, 0 }).MergeWalls()); }
        [Test]public void OptionalLevelMetadataRoundTripsAndRejectsOutOfBoundsMarkers()
        {
            var map=Data(8,8,new int[64]);map.level=new MapLevelInfo{id="test",artwork="NotebookSakura",spawn=new Vector2(1,1),goalCenter=new Vector2(6,6),goalSize=new Vector2(2,2),verticalCamera=true};
            var copy=TileMapData.Parse(JsonUtility.ToJson(map));Assert.AreEqual(map.level.spawn,copy.level.spawn);Assert.AreEqual(map.level.artwork,copy.level.artwork);Assert.IsTrue(copy.level.verticalCamera);
            copy.level.goalCenter=new Vector2(8,8);Assert.Throws<ArgumentException>(()=>copy.Validate());copy.level.goalCenter=new Vector2(6,6);copy.level.spawn=new Vector2(-1,0);Assert.Throws<ArgumentException>(()=>copy.Validate());
        }
    }
}
