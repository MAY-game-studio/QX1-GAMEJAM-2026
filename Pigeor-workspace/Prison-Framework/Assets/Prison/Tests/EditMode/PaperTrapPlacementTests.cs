using System.Linq;
using NUnit.Framework;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class PaperTrapPlacementTests
    {
        private GameObject ground,ceiling,host;
        private TrapPlacementService service;
        private TrapDefinition pencil,eraser;
        private const float X=1000;
        [SetUp]public void Setup()
        {
            pencil=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/Pencil.prefab").GetComponent<TrapConfig>().CreateRuntimeDefinition();
            eraser=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/Eraser.prefab").GetComponent<TrapConfig>().CreateRuntimeDefinition();
            host=new GameObject("Placement test");service=host.AddComponent<TrapPlacementService>();
            ground=new GameObject("Plane");ground.layer=9;ground.transform.position=new Vector2(X,-.5f);ground.AddComponent<BoxCollider2D>().size=new Vector2(20,1);Physics2D.SyncTransforms();
        }
        [TearDown]public void Cleanup(){Object.DestroyImmediate(host);Object.DestroyImmediate(ground);if(ceiling!=null)Object.DestroyImmediate(ceiling);Object.DestroyImmediate(pencil);Object.DestroyImmediate(eraser);}
        [Test]public void PencilRequiresFullFlatSupport()
        {
            Assert.IsTrue(service.CanPlace(pencil,new Vector2(X,0),1.2f,4.5f,out _));
            Assert.IsFalse(service.CanPlace(pencil,new Vector2(X+9,0),1.2f,4.5f,out _));
            Assert.IsFalse(service.CanPlace(pencil,new Vector2(X,1),1.2f,4.5f,out _));
        }
        [TestCase(5.5f,false)]
        [TestCase(5.99f,false)]
        [TestCase(6f,true)]
        [TestCase(6.5f,true)]
        [TestCase(8f,true)]
        public void PencilPlacementChecksSixCellsInsteadOfFullExtension(float freeHeight,bool expected)
        {
            AddCeiling(freeHeight);
            Assert.AreEqual(new Rect(X-pencil.placementArea.size.x*.5f,0,pencil.placementArea.size.x,6),TrapPlacementService.BoundsFor(pencil,new Vector2(X,0),true));
            Assert.AreEqual(expected,service.CanPlace(pencil,new Vector2(X,0),1.2f,4.5f,out var reason),reason);
            if(!expected)StringAssert.Contains("6 格净空",reason);
        }
        [Test]public void EraserRequiresCeilingAndHasFiveByFiveRestEnvelope()
        {
            Assert.IsFalse(service.CanPlace(eraser,new Vector2(X,6),1.2f,4.5f,out _));AddCeiling();
            Assert.IsTrue(service.CanPlace(eraser,new Vector2(X,6),1.2f,4.5f,out _));
            Assert.AreEqual(new Rect(X-2.5f,1,5,5),TrapPlacementService.BoundsFor(eraser,new Vector2(X,6),false));
        }
        private void AddCeiling(float freeHeight=6){ceiling=new GameObject("Ceiling");ceiling.layer=9;ceiling.transform.position=new Vector2(X,freeHeight+.5f);ceiling.AddComponent<BoxCollider2D>().size=new Vector2(20,1);Physics2D.SyncTransforms();}
        [Test]public void CatalogContainsPricedSpritesAndCorrectKinds()
        {
            var definitions=new[]{"Pencil","BlackHole","Eraser"}.Select(id=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+id+".prefab").GetComponent<TrapConfig>().parameters).ToArray();
            Assert.AreEqual(3,definitions.Length);Assert.AreEqual(10,definitions.Sum(d=>d.cost));
            foreach(var d in definitions){Assert.NotNull(d.prefab);Assert.NotNull(d.icon);Assert.Greater(d.icon.rect.width,100);}
            Assert.AreEqual(TrapCategory.Manual,definitions[0].category);Assert.AreEqual(TrapCategory.Manual,definitions[1].category);Assert.AreEqual(TrapCategory.Manual,definitions[2].category);
            Assert.AreEqual(new Vector2(9,9),definitions[1].influenceSize);
            Assert.AreEqual(2,AssetDatabase.LoadAllAssetsAtPath("Assets/Prison/Art/Traps/PencilSheet.png").OfType<Sprite>().Count());
            Assert.AreEqual(2,AssetDatabase.LoadAllAssetsAtPath("Assets/Prison/Art/Traps/EraserSheet.png").OfType<Sprite>().Count());
        }
    }
}
