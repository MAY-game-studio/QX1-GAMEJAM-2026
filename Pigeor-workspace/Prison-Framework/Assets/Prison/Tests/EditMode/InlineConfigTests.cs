using NUnit.Framework;
using Prison.Runtime;
using UnityEditor;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class InlineConfigTests
    {
        [Test]public void ConfigHasOnePlayerAndSevenTrapPrefabs()
        {
            Assert.AreEqual(8,AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Config"}).Length);
            Assert.AreEqual(0,AssetDatabase.FindAssets("t:ScriptableObject",new[]{"Assets/Config"}).Length);
            Assert.IsFalse(System.IO.Directory.Exists("Assets/Prison/Configuration"));
            Assert.IsFalse(System.IO.Directory.Exists("Assets/Prison/Maps"));
            Assert.NotNull(ConfigMapFile.Load());
        }
        [Test]public void PlayerPrefabValuesBecomeRuntimeParameters()
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/Player.prefab");
            var instance=Object.Instantiate(source);GameConfig runtime=null;
            try
            {
                var player=instance.GetComponent<PlayerConfig>();player.parameters.runSpeed=11;player.parameters.refreshCost=7;player.parameters.standingSize=new Vector2(2,5);player.parameters.crouchSpeed=2.5f;player.parameters.airTurnAcceleration=90;
                runtime=player.CreateRuntimeConfig();Assert.AreEqual(11,runtime.runSpeed);Assert.AreEqual(7,runtime.refreshCost);Assert.AreEqual(new Vector2(2,5),runtime.standingSize);Assert.AreEqual(2.5f,runtime.crouchSpeed);Assert.AreEqual(90,runtime.airTurnAcceleration);
            }
            finally{if(runtime!=null)Object.DestroyImmediate(runtime);Object.DestroyImmediate(instance);}
        }
        [Test]public void TrapPrefabValuesAndArtReferencesBecomeRuntimeParameters()
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Config/Pencil.prefab");var instance=Object.Instantiate(source);TrapDefinition runtime=null;
            try
            {
                var trap=instance.GetComponent<TrapConfig>();trap.parameters.cost=8;trap.parameters.placementArea=new TrapArea(new Vector2(2,7),new Vector2(1,4));
                runtime=trap.CreateRuntimeDefinition();Assert.AreEqual(8,runtime.cost);Assert.AreEqual(new Vector2(2,7),runtime.placementArea.size);Assert.AreSame(trap.parameters.prefab,runtime.prefab);Assert.AreSame(trap.parameters.icon,runtime.icon);
            }
            finally{if(runtime!=null)Object.DestroyImmediate(runtime);Object.DestroyImmediate(instance);}
        }
        [Test]public void ShopDrawsThreeIndependentSlotsAndAllowsDuplicates()
        {
            var data=ScriptableObject.CreateInstance<TrapDefinition>();var template=new GameObject("Template");data.prefab=template.AddComponent<PulseTrap>();
            try
            {
                int calls=0;var shop=new TrapShop(new[]{data},3,count=>{calls++;return 0;});shop.EnsureRound(1);
                Assert.AreEqual(3,shop.Offers.Count);Assert.AreEqual(3,calls);Assert.AreSame(data,shop.Offers[0]);Assert.AreSame(data,shop.Offers[2]);
                int revision=shop.Revision;shop.EnsureRound(1);Assert.AreEqual(revision,shop.Revision);Assert.AreEqual(3,calls);
                shop.Draw();Assert.AreEqual(6,calls);Assert.Greater(shop.Revision,revision);shop.EnsureRound(2);Assert.AreEqual(9,calls);
            }
            finally{Object.DestroyImmediate(data);Object.DestroyImmediate(template);}
        }
    }
}
