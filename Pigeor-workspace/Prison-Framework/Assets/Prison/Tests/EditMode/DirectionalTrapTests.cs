using NUnit.Framework;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class DirectionalTrapTests
    {
        [Test]public void RotationCyclesAllFourCardinalDirections()
        {
            var facing=Vector2.right;foreach(var expected in new[]{Vector2.up,Vector2.left,Vector2.down,Vector2.right}){facing=TrapOrientation.Next(facing);Assert.AreEqual(expected,facing);}
            Assert.AreEqual(KeyCode.S,KeyboardInputSource.CrouchKey(1));Assert.AreEqual(KeyCode.DownArrow,KeyboardInputSource.CrouchKey(2));
        }
        [Test]public void NewEmittersHaveIndependentTwoByThreeAreasAndCorrectControlKinds()
        {
            foreach(var name in new[]{"BubbleGun","SodaBottle"})
            {
                var data=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/"+name+".prefab").GetComponent<TrapConfig>().parameters;
                Assert.IsTrue(data.directional);Assert.AreEqual(new Vector2(2,3),data.collisionArea.size);Assert.AreEqual(new Vector2(2,3),data.placementArea.size);Assert.AreEqual(new Vector2(2,3),data.footprintArea.size);
                Assert.AreEqual(name=="BubbleGun"?TrapCategory.Automatic:TrapCategory.Manual,data.category);Assert.NotNull(data.icon);Assert.IsInstanceOf<DirectionalTrapActor>(data.prefab);
            }
        }
        [Test]public void RotationMovesOffsetsAndSwapsWidthAndHeight()
        {
            var area=new TrapArea(new Vector2(2,3),new Vector2(.5f,1));var anchor=new Vector2(10,20);
            var right=TrapOrientation.Bounds(area,anchor,Vector2.right);var up=TrapOrientation.Bounds(area,anchor,Vector2.up);
            Assert.AreEqual(new Vector2(2,3),right.size);Assert.AreEqual(new Vector2(10.5f,21),right.center);
            Assert.AreEqual(new Vector2(3,2),up.size);Assert.AreEqual(new Vector2(9,20.5f),up.center);
        }
        [Test]public void PlacementUsesRotatedWallCheckAndExistingRotatedFootprint()
        {
            var data=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/BubbleGun.prefab").GetComponent<TrapConfig>().CreateRuntimeDefinition();
            var config=ScriptableObject.CreateInstance<GameConfig>();var host=new GameObject("Directional placement test");var service=host.AddComponent<TrapPlacementService>();var wall=new GameObject("Wall");
            var candidate=ScriptableObject.CreateInstance<TrapDefinition>();var template=new GameObject("Candidate");candidate.prefab=template.AddComponent<PulseTrap>();candidate.collisionArea=candidate.placementArea=candidate.footprintArea=new TrapArea(Vector2.one*.2f,Vector2.zero);
            var origin=new Vector2(1000,100);
            try
            {
                wall.layer=9;wall.transform.position=origin+Vector2.right*1.3f;wall.AddComponent<BoxCollider2D>().size=new Vector2(.2f,.8f);Physics2D.SyncTransforms();
                Assert.IsTrue(service.CanPlace(data,origin,0,0,out var reason,Vector2.right),reason);
                Assert.IsFalse(service.CanPlace(data,origin,0,0,out _,Vector2.up));
                wall.SetActive(false);Physics2D.SyncTransforms();var actor=service.Place(data,origin,Vector2.up,config);Assert.NotNull(actor);
                Physics2D.SyncTransforms();Assert.Less(Vector2.Distance(actor.GetComponent<BoxCollider2D>().bounds.size,new Vector2(3,2)),.001f);
                Assert.IsFalse(service.CanPlace(candidate,origin+Vector2.right*1.4f,0,0,out _));
                Assert.IsTrue(service.CanPlace(candidate,origin+Vector2.up*1.3f,0,0,out reason),reason);
            }
            finally{Object.DestroyImmediate(host);Object.DestroyImmediate(wall);Object.DestroyImmediate(template);Object.DestroyImmediate(candidate);Object.DestroyImmediate(config);Object.DestroyImmediate(data);}
        }
    }
}
