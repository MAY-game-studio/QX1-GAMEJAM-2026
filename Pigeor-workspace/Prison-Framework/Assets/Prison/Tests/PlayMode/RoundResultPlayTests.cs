using System.Collections;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class RoundResultPlayTests
    {
        private GameBootstrap game;
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;game.UseInput(new TestLocalInput());game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);game.ConfirmBuild(1);game.ConfirmBuild(2);Assert.AreEqual(RoundPhase.Run,game.Session.Phase);
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator SuccessShowsRunnerWinnerThenManualContinueSwapsOnceAndKeepsMap()
        {
            var map=game.CurrentMap;var arena=game.Arena;game.Arena.End(AttemptOutcome.Arrived);
            Assert.AreEqual(1,game.Session.LastResult.Value.Winner);Assert.AreEqual(1,game.Match.Player(1).Score);Assert.IsFalse(game.ContinueAfterResult());
            yield return new WaitForSecondsRealtime(.4f);Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.Greater(game.ResultRemaining,3);
            Assert.IsTrue(game.ContinueAfterResult());Assert.IsFalse(game.ContinueAfterResult());Assert.AreEqual(2,game.Match.RoundNumber);Assert.AreEqual(2,game.Session.Runner);
            Assert.AreSame(map,game.CurrentMap);Assert.AreSame(arena,game.Arena);Assert.AreEqual(1,game.Match.Player(1).Score);Assert.AreEqual(12,game.Match.Player(1).Coins);
        }
        [UnityTest]public IEnumerator FailureShowsTrapperWinnerAndAutomaticallyAdvancesAfterFourSeconds()
        {
            game.Arena.End(AttemptOutcome.TrapHit);Assert.AreEqual(2,game.Session.LastResult.Value.Winner);Assert.AreEqual(0,game.Match.Player(1).Score);
            yield return new WaitForSecondsRealtime(1);Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.That(game.ResultRemaining,Is.InRange(2.8f,3.1f));
            yield return new WaitForSecondsRealtime(3.2f);Assert.AreEqual(RoundPhase.Build,game.Session.Phase);Assert.AreEqual(2,game.Match.RoundNumber);Assert.AreEqual(2,game.Session.Runner);Assert.AreEqual(12,game.Match.Player(2).Coins);
        }
        [UnityTest]public IEnumerator ReturningToMenuCancelsTheAutomaticNextRound()
        {
            game.Config.resultDuration=.5f;game.Arena.End(AttemptOutcome.Fell);game.Session.ReturnToMenu();yield return new WaitForSecondsRealtime(.7f);
            Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);Assert.AreEqual(1,game.Match.RoundNumber);
        }
    }
}
