using System.Collections;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class RunCountdownPlayTests
    {
        private GameBootstrap game;
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;
            game=GameBootstrap.Instance;game.UseInput(new TestLocalInput());game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;
            while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);Assert.AreEqual(RoundPhase.Build,game.Session.Phase);
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(game!=null)Object.Destroy(game.gameObject);Time.timeScale=1;yield return null;}
        private void Run(){Assert.IsTrue(game.ConfirmBuild(1));Assert.IsTrue(game.ConfirmBuild(2));Assert.AreEqual(RoundPhase.Run,game.Session.Phase);}

        [UnityTest]public IEnumerator SixtySecondsStartsOnlyDuringRunPausesAndResetsForTheNextAttempt()
        {
            Assert.AreEqual(60,game.Config.runDuration);Assert.AreEqual(60,game.Arena.Remaining);
            yield return new WaitForSeconds(.15f);Assert.AreEqual(60,game.Arena.Remaining);
            Run();yield return new WaitForSeconds(.15f);Assert.That(game.Arena.Remaining,Is.InRange(59f,59.99f));
            game.Session.TogglePause();float frozen=game.Arena.Remaining;
            yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(frozen,game.Arena.Remaining);
            game.Session.TogglePause();yield return new WaitForSeconds(.12f);Assert.Less(game.Arena.Remaining,frozen);Assert.Greater(game.Arena.Remaining,58);
            game.Arena.End(AttemptOutcome.Arrived);Assert.IsTrue(game.Match.NextRound());Assert.AreEqual(60,game.Arena.Remaining);Assert.AreEqual(0,game.Arena.Seconds);
            Run();yield return new WaitForSeconds(.1f);Assert.That(game.Arena.Remaining,Is.InRange(59f,59.99f));
        }
        [UnityTest]public IEnumerator TimeoutAwardsTheTrapperOnceAndAdvancesWithoutADeathAnimation()
        {
            game.Config.runDuration=1;game.Config.resultDuration=.5f;game.Config.deathPresentationDuration=5;
            int hits=GameAudio.Instance.PlayCount(SoundCue.Hit);Run();float deadline=Time.realtimeSinceStartup+3;
            while(game.Session.IsRunning&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.AreEqual(RoundPhase.Result,game.Session.Phase);var result=game.Session.LastResult.Value;
            Assert.AreEqual(AttemptOutcome.TimedOut,result.Outcome);Assert.AreEqual(1,result.Seconds);Assert.IsFalse(result.IsDeath);Assert.IsFalse(game.ShowingDeath);
            Assert.AreEqual(0,game.Arena.Remaining);Assert.AreEqual(2,result.Winner);Assert.AreEqual(1,game.Match.Player(2).Score);Assert.AreEqual(0,game.Match.Player(1).Score);
            game.Arena.End(AttemptOutcome.TrapHit);yield return null;
            Assert.AreEqual(AttemptOutcome.TimedOut,game.Session.LastResult.Value.Outcome);Assert.AreEqual(1,game.Match.Player(2).Score);
            Assert.IsFalse(game.Arena.Runner.GetComponentInChildren<RunnerAnimationView>().Animator.GetBool("Dead"));Assert.AreEqual(hits,GameAudio.Instance.PlayCount(SoundCue.Hit));
            yield return new WaitForSecondsRealtime(.7f);
            Assert.AreEqual(RoundPhase.Build,game.Session.Phase);Assert.AreEqual(2,game.Match.RoundNumber);Assert.AreEqual(2,game.Session.Runner);Assert.AreEqual(1,game.Arena.Remaining);
        }
        [UnityTest]public IEnumerator ReachingTheGoalBeforeTheDeadlineStopsTheTimerAndKeepsTheRunnerWin()
        {
            game.Config.runDuration=1;Run();yield return new WaitForSeconds(.1f);game.Arena.End(AttemptOutcome.Arrived);float seconds=game.Arena.Seconds;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.AreEqual(AttemptOutcome.Arrived,game.Session.LastResult.Value.Outcome);
            Assert.AreEqual(1,game.Session.LastResult.Value.Winner);Assert.AreEqual(1,game.Match.Player(1).Score);Assert.AreEqual(0,game.Match.Player(2).Score);Assert.AreEqual(seconds,game.Arena.Seconds);
        }
        [UnityTest]public IEnumerator FinalSecondsTickOnceAndPauseResumeDoesNotReplayTheStartOrTick()
        {
            game.Config.runDuration=2;var audio=GameAudio.Instance;int ticks=audio.PlayCount(SoundCue.Tick);Run();int starts=audio.PlayCount(SoundCue.Go);
            float deadline=Time.realtimeSinceStartup+3;
            while(game.Session.IsRunning&&audio.PlayCount(SoundCue.Tick)==ticks&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsTrue(game.Session.IsRunning);Assert.AreEqual(ticks+1,audio.PlayCount(SoundCue.Tick));
            game.Session.TogglePause();float frozen=game.Arena.Remaining;yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(frozen,game.Arena.Remaining);Assert.AreEqual(ticks+1,audio.PlayCount(SoundCue.Tick));
            game.Session.TogglePause();yield return new WaitForSeconds(.1f);
            Assert.AreEqual(starts,audio.PlayCount(SoundCue.Go));Assert.AreEqual(ticks+1,audio.PlayCount(SoundCue.Tick));Assert.Less(game.Arena.Remaining,frozen);
        }
    }
}
