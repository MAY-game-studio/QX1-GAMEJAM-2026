using System.Collections.Generic;
using NUnit.Framework;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;

namespace Prison.Tests
{
    public sealed class TrapGeometryTests
    {
        private readonly List<Object> cleanup=new List<Object>();
        private TrapPlacementService service;
        private TrapDefinition data;
        private GameConfig config;
        private readonly Vector2 origin=new Vector2(1000,100);
        [SetUp]public void Setup()
        {
            var host=new GameObject("Geometry test");cleanup.Add(host);service=host.AddComponent<TrapPlacementService>();
            var template=new GameObject("Template");cleanup.Add(template);
            data=ScriptableObject.CreateInstance<TrapDefinition>();cleanup.Add(data);
            data.prefab=template.AddComponent<PulseTrap>();data.category=TrapCategory.Fixed;
            config=ScriptableObject.CreateInstance<GameConfig>();cleanup.Add(config);
        }
        [TearDown]public void Cleanup(){foreach(var obj in cleanup)if(obj!=null)Object.DestroyImmediate(obj);cleanup.Clear();}
        private TrapDefinition Copy(){var copy=Object.Instantiate(data);cleanup.Add(copy);return copy;}
        [Test]public void CandidatePlacementAreaIsCheckedAgainstExistingFootprint()
        {
            data.footprintArea=new TrapArea(new Vector2(2,2),Vector2.zero);
            Assert.NotNull(service.Place(data,origin,Vector2.up,config));
            var candidate=Copy();
            candidate.footprintArea=new TrapArea(Vector2.one,Vector2.zero);
            candidate.placementArea=new TrapArea(new Vector2(6,1),Vector2.zero);
            Assert.IsFalse(service.CanPlace(candidate,origin+Vector2.right*3,0,0,out var reason));
            StringAssert.Contains("占地面积",reason);
        }
        [Test]public void ExistingPlacementAndCollisionAreasDoNotReserveSpace()
        {
            data.placementArea=new TrapArea(new Vector2(10,10),Vector2.zero);
            data.collisionArea=new TrapArea(new Vector2(12,12),Vector2.zero);
            Assert.NotNull(service.Place(data,origin,Vector2.up,config));
            var candidate=Copy();candidate.placementArea=new TrapArea(Vector2.one,Vector2.zero);
            // Old universal anchor spacing must not override the geometry rule for fixed traps.
            Assert.IsTrue(service.CanPlace(candidate,origin+Vector2.right*1.1f,10,0,out var reason),reason);
        }
        [Test]public void TouchingFootprintEdgesIsAllowed()
        {
            Assert.NotNull(service.Place(data,origin,Vector2.up,config));
            Assert.IsTrue(service.CanPlace(data,origin+Vector2.right,0,0,out var reason),reason);
            Assert.IsFalse(service.CanPlace(data,origin+Vector2.right*.9f,0,0,out _));
        }
        [Test]public void PlacementOffsetIsUsedForWallDetection()
        {
            var wall=new GameObject("Wall");cleanup.Add(wall);wall.layer=9;wall.transform.position=origin+Vector2.right*4;wall.AddComponent<BoxCollider2D>();Physics2D.SyncTransforms();
            data.placementArea=new TrapArea(Vector2.one,Vector2.right*4);
            Assert.IsFalse(service.CanPlace(data,origin,0,0,out _));
            data.placementArea=new TrapArea(Vector2.one,Vector2.zero);
            Assert.IsTrue(service.CanPlace(data,origin,0,0,out var reason),reason);
        }
        [TestCase(TrapPlacementKind.LeftWall,1)]
        [TestCase(TrapPlacementKind.RightWall,-1)]
        public void WallMountChecksNormalAndFullSupport(TrapPlacementKind kind,int facing)
        {
            var wall=new GameObject("Mount wall");cleanup.Add(wall);wall.layer=9;wall.transform.position=origin-Vector2.right*facing*.5f;wall.AddComponent<BoxCollider2D>().size=new Vector2(1,10);Physics2D.SyncTransforms();
            data.placement=kind;data.supportWidth=3;
            data.placementArea=new TrapArea(new Vector2(2,2),Vector2.right*facing);
            Assert.IsTrue(service.TryGetAnchor(data,origin+Vector2.right*facing*.2f,out var anchor,out var reason),reason);
            Assert.Less(Vector2.Distance(anchor,origin),.001f);
            Assert.IsTrue(service.CanPlace(data,anchor,0,0,out reason),reason);
            Assert.IsFalse(service.CanPlace(data,anchor+Vector2.up*4.5f,0,0,out _));
        }
        [Test]public void InvalidDimensionsAreRejected()
        {
            data.footprintArea=new TrapArea(new Vector2(0,1),Vector2.zero);
            Assert.IsFalse(service.CanPlace(data,origin,0,0,out var reason));StringAssert.Contains("配置无效",reason);
        }
        [Test]public void ConfigPrefabsContainInlineParametersAndNoLegacyAssetLinks()
        {
            string[] ids={"Pencil","BlackHole","Eraser"};
            for(int i=0;i<ids.Length;i++)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+ids[i]+".prefab");
                Assert.NotNull(prefab,ids[i]);
                var entry=prefab.GetComponent<TrapConfig>();Assert.NotNull(entry);
                Assert.IsNull(entry.legacyDefinition);Assert.NotNull(entry.parameters.prefab);
                Assert.IsTrue(entry.parameters.collisionArea.IsValid&&entry.parameters.placementArea.IsValid&&entry.parameters.footprintArea.IsValid);
            }
        }
    }
}
