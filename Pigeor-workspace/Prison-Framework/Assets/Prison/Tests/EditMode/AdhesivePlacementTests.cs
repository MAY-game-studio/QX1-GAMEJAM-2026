using NUnit.Framework;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class AdhesivePlacementTests
    {
        private GameObject root,floor,ceiling,obstacle;
        private TrapPlacementService service;
        private TrapDefinition tape,pendulum,hole;
        private const float X=5000;
        [SetUp]public void Setup()
        {
            root=new GameObject("Adhesive geometry test");service=root.AddComponent<TrapPlacementService>();
            TrapDefinition Load(string name)=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+name+".prefab").GetComponent<TrapConfig>().CreateRuntimeDefinition();
            tape=Load("AdhesiveTape");pendulum=Load("TapePendulum");hole=Load("BlackHole");
            floor=Wall(new Vector2(X,-.5f),new Vector2(30,1));ceiling=Wall(new Vector2(X,10.5f),new Vector2(30,1));Physics2D.SyncTransforms();
        }
        private static GameObject Wall(Vector2 point,Vector2 size){var go=new GameObject("Test wall");go.layer=9;go.transform.position=point;go.AddComponent<BoxCollider2D>().size=size;return go;}
        [TearDown]public void Cleanup(){Object.DestroyImmediate(root);Object.DestroyImmediate(floor);Object.DestroyImmediate(ceiling);if(obstacle!=null)Object.DestroyImmediate(obstacle);Object.DestroyImmediate(tape);Object.DestroyImmediate(pendulum);Object.DestroyImmediate(hole);}
        [Test]public void TapeHasNoColliderAndStillRequiresGroundAndReservesThreeByOne()
        {
            Assert.IsTrue(tape.collisionArea.IsEmpty);Assert.AreEqual(0,tape.prefab.GetComponentsInChildren<Collider2D>(true).Length);
            Assert.IsTrue(service.CanPlace(tape,new Vector2(X,0),0,0,out var reason),reason);Assert.AreEqual(new Rect(X-1.5f,0,3,1),TrapPlacementService.FootprintBounds(tape,new Vector2(X,0)));
            Assert.IsFalse(service.CanPlace(tape,new Vector2(X,3),0,0,out _));
            hole.collisionArea=new TrapArea(Vector2.zero,Vector2.zero);Assert.IsFalse(service.CanPlace(hole,new Vector2(X,5),0,0,out _));
        }
        [Test]public void PendulumNeedsACeilingFourToSixCellsAboveItsRestingCenter()
        {
            foreach(float y in new[]{4f,5f,6f})
            {Assert.IsTrue(service.TryGetAnchor(pendulum,new Vector2(X,y),out var anchor,out var reason),reason);Assert.AreEqual(new Vector2(X,y),anchor);Assert.IsTrue(service.CanPlace(pendulum,anchor,0,0,out reason),reason);}
            Assert.IsFalse(service.CanPlace(pendulum,new Vector2(X,6.5f),0,0,out _));Assert.IsFalse(service.CanPlace(pendulum,new Vector2(X,3.5f),0,0,out _));
            Object.DestroyImmediate(ceiling);ceiling=null;Assert.IsFalse(service.CanPlace(pendulum,new Vector2(X,5),0,0,out _));
        }
        [Test]public void FullSwingAreaRejectsWallsBeyondTheInitialBodyBox()
        {
            var center=new Vector2(X,5);var sweep=TrapPlacementService.PlacementBounds(pendulum,center);Assert.Greater(sweep.width,8);Assert.AreEqual(10,sweep.yMax,.001f);
            obstacle=Wall(new Vector2(X+3.8f,6),Vector2.one*.5f);Physics2D.SyncTransforms();
            Assert.IsFalse(service.CanPlace(pendulum,center,0,0,out var reason));StringAssert.Contains("墙体",reason);
        }
    }
}
