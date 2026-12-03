using System.Collections;
using System.IO;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class ShopAndMapTests
    {
        private GameBootstrap game;
        private string temporaryMap;
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;game.UseInput(new TestLocalInput());game.OpenSandbox(TestMapPath.MovementArena);yield return WaitForArena();
        }
        private IEnumerator WaitForArena(ArenaController previous=null)
        {
            float deadline=Time.realtimeSinceStartup+10;
            while((game.Scenes.IsLoading||game.Arena==null||game.Arena==previous)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);Assert.AreNotSame(previous,game.Arena);Assert.AreEqual(RoundPhase.Build,game.Session.Phase);
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);if(temporaryMap!=null&&File.Exists(temporaryMap))File.Delete(temporaryMap);Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator RefreshChargesOnlyTrapperAndKeepsPlacedTraps()
        {
            Assert.AreEqual(3,game.Shop.Offers.Count);Assert.AreEqual(10,game.Match.Player(2).Coins);
            Assert.IsTrue(game.PlaceTrap(game.Catalog.definitions[0],new Vector2(16,16),Vector2.up,out var reason),reason);
            var actor=game.Arena.Traps.Actors[0];int revision=game.Shop.Revision;
            Assert.IsTrue(game.TryRefreshShop(out reason),reason);Assert.AreEqual(5,game.Match.Player(2).Coins);Assert.AreEqual(10,game.Match.Player(1).Coins);
            Assert.Greater(game.Shop.Revision,revision);Assert.AreEqual(3,game.Shop.Offers.Count);Assert.AreSame(actor,game.Arena.Traps.Actors[0]);
            game.Session.Ready();int coins=game.Match.Player(2).Coins;Assert.IsFalse(game.TryRefreshShop(out _));Assert.AreEqual(coins,game.Match.Player(2).Coins);
            game.Session.CancelReady();Assert.AreEqual(revision+1,game.Shop.Revision);yield return null;
        }
        [UnityTest]public IEnumerator InsufficientMoneyDoesNotChargeOrChangeOffers()
        {
            Assert.IsTrue(game.Match.TryBuy(2,9));int revision=game.Shop.Revision;var first=game.Shop.Offers[0];
            Assert.IsFalse(game.TryRefreshShop(out var reason));Assert.AreEqual("金币不足",reason);Assert.AreEqual(1,game.Match.Player(2).Coins);Assert.AreEqual(revision,game.Shop.Revision);Assert.AreSame(first,game.Shop.Offers[0]);yield return null;
        }
        [UnityTest]public IEnumerator NewRoundRefreshesFreeAndRunCannotRefresh()
        {
            int revision=game.Shop.Revision;game.Session.Ready();game.Session.StartAttempt();Assert.IsFalse(game.TryRefreshShop(out _));
            game.Arena.End(AttemptOutcome.Fell);Assert.IsFalse(game.TryRefreshShop(out _));Assert.IsTrue(game.Match.NextRound());
            Assert.AreEqual(1,game.Session.Trapper);Assert.AreEqual(12,game.Match.Player(1).Coins);Assert.AreEqual(12,game.Match.Player(2).Coins);Assert.Greater(game.Shop.Revision,revision);yield return null;
        }
        [UnityTest]public IEnumerator NewGameReadsChangedJsonAndGeneratesItsNewWall()
        {
            var data=TileMapData.Parse(JsonUtility.ToJson(game.CurrentMap));int index=35*data.width+40;Assert.AreEqual(0,data.tiles[index]);data.tiles[index]=1;
            temporaryMap=Path.Combine(Application.temporaryCachePath,"config-map-"+System.Guid.NewGuid().ToString("N")+".json");File.WriteAllText(temporaryMap,JsonUtility.ToJson(data));
            var previous=game.Arena;game.Session.ReturnToMenu();game.OpenSandbox(temporaryMap);yield return WaitForArena(previous);
            Assert.AreEqual(1,game.Arena.Level.map.data.tiles[index]);Physics2D.SyncTransforms();Assert.NotNull(Physics2D.OverlapBox(new Vector2(40.5f,35.5f),Vector2.one*.1f,0,1<<9));
            Assert.AreEqual(data.MergeWalls().Count,Object.FindObjectOfType<TileMapRoot>().GetComponentsInChildren<BoxCollider2D>().Length);
        }
        [UnityTest]public IEnumerator InvalidJsonStaysInMenuWithReadableError()
        {
            temporaryMap=Path.Combine(Application.temporaryCachePath,"config-map-"+System.Guid.NewGuid().ToString("N")+".json");File.WriteAllText(temporaryMap,"{}");game.Session.ReturnToMenu();game.OpenSandbox(temporaryMap);yield return null;
            Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);StringAssert.Contains("map.json",game.Error);Assert.IsFalse(game.Scenes.IsLoading);
        }
    }
}
