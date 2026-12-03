using System.Collections.Generic;
using NUnit.Framework;
using Prison.Runtime;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class SecondLevelRouteTests
    {
        [Test]public void ReferenceLayoutHasNoAdditionalPlatforms()
        {
            var map=ConfigMapFile.Load("Assets/Config/Maps/02-Wheat.json");
            Assert.AreEqual(80,map.width);Assert.AreEqual(45,map.height);
            var removed=new[]{new RectInt(29,4,6,1),new RectInt(52,22,5,1),new RectInt(31,28,4,1)};
            foreach(var r in removed)for(int y=r.yMin;y<r.yMax;y++)for(int x=r.xMin;x<r.xMax;x++)Assert.AreEqual(0,map.tiles[y*map.width+x],"Extra platform at "+x+","+y);
            // The reference contains a connected ground region and six separate
            // floating structures; count connectivity independently of wall merging.
            int regions=0;var seen=new HashSet<int>();var queue=new Queue<int>();
            for(int i=0;i<map.tiles.Length;i++)
            {
                if(map.tiles[i]==0||!seen.Add(i))continue;regions++;queue.Enqueue(i);
                while(queue.Count>0)
                {
                    int cell=queue.Dequeue(),x=cell%map.width,y=cell/map.width;
                    foreach(var direction in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
                    {
                        int nx=x+direction.x,ny=y+direction.y;if(nx<0||nx>=map.width||ny<0||ny>=map.height)continue;
                        int next=ny*map.width+nx;if(map.tiles[next]==1&&seen.Add(next))queue.Enqueue(next);
                    }
                }
            }
            Assert.AreEqual(7,regions,"Reference must contain exactly seven terrain structures.");
            Assert.AreEqual(new Vector2(10,1.03f),map.level.spawn);for(int x=53;x<68;x++){Assert.AreEqual(0,map.tiles[15*map.width+x]);Assert.AreEqual(1,map.tiles[16*map.width+x]);Assert.AreEqual(1,map.tiles[17*map.width+x]);Assert.AreEqual(0,map.tiles[18*map.width+x]);}
        }
    }
}
