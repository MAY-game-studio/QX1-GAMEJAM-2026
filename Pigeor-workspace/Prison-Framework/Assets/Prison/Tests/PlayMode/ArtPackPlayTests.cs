using System.Collections;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class ArtPackPlayTests
    {
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator SuppliedArtLoadsWithoutChangingPlayerAndTrapRules()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return new WaitForSeconds(.5f);var game=GameBootstrap.Instance;
            Assert.NotNull(PackArt.Sprite("Menu/Table"));Assert.NotNull(PackArt.Sprite("UI/RunnerWin"));Assert.NotNull(PackArt.Sprite("UI/TrapperWin"));
            foreach(var key in new[]{"A","W","S","D","J","left","right","up","down","space"})Assert.NotNull(PackArt.Sprite("Keys/"+key));
            foreach(var number in "0123456789")Assert.NotNull(PackArt.Sprite("Numbers/"+number));
            Assert.AreSame(PackArt.Sprite("Traps/Cookie"),GoalZone.CookieSprite);
            Assert.AreEqual(new Vector2(2,3),game.Config.standingSize);Assert.AreEqual(new Vector2(2,2),game.Config.crouchingSize);Assert.AreEqual(2,game.Config.startingCoins);Assert.AreEqual(3,game.Config.roundIncome);
            yield return new WaitForSeconds(.25f);
            game.OpenSandbox(TestMapPath.MovementArena);float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;yield return new WaitForSeconds(.6f);
            foreach(var data in game.Catalog.definitions)
            {
                Assert.NotNull(data.icon);
                if(data.prefab is BlackHoleTrap){Assert.AreEqual(TrapCategory.Manual,data.category);Assert.AreEqual(80,data.force);}
                if(data.prefab is AdhesiveTapeTrap){Assert.IsTrue(data.collisionArea.IsEmpty);Assert.AreSame(PackArt.Sprite("Traps/AdhesiveTape"),data.icon);}
            }
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(RoundPhase.Build,game.Session.Phase);
        }
    }
}
