using System.Collections;
using System.Linq;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class AdhesiveTrapPlayTests
    {
        private GameBootstrap game;private TestLocalInput input;private GameObject ceiling;
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;input=new TestLocalInput();game.UseInput(input);game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;Assert.NotNull(game.Arena);Assert.AreEqual(7,game.Catalog.definitions.Length);
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(ceiling!=null)Object.Destroy(ceiling);if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        private T Place<T>(Vector2 point)where T:TrapActor
        {var d=game.Catalog.definitions.First(t=>t.prefab is T);Assert.IsTrue(game.PlaceTrap(d,point,Vector2.up,out var reason),reason);return (T)game.Arena.Traps.Actors.Last();}
        private TapePendulumTrap PlacePendulum()
        {ceiling=new GameObject("Pendulum ceiling");ceiling.layer=9;ceiling.transform.position=new Vector2(40,30);ceiling.AddComponent<BoxCollider2D>().size=new Vector2(20,1);Physics2D.SyncTransforms();return Place<TapePendulumTrap>(new Vector2(40,24.5f));}
        private void Run(){game.ConfirmBuild(1);game.ConfirmBuild(2);}
        [UnityTest]public IEnumerator TapeSlowsWalkingWithoutBlockingAndReleasesOnExit()
        {
            var tape=Place<AdhesiveTapeTrap>(new Vector2(16,16));Assert.AreEqual(0,tape.GetComponentsInChildren<Collider2D>().Length);Run();input.Move=1;var runner=game.Arena.Runner;
            for(int i=0;i<80&&runner.SurfaceSpeedMultiplier>=1;i++)yield return new WaitForFixedUpdate();
            Assert.That(runner.SurfaceSpeedMultiplier,Is.EqualTo(.35f).Within(.001f));for(int i=0;i<3;i++)yield return new WaitForFixedUpdate();
            Assert.LessOrEqual(runner.Velocity.x,game.Config.runSpeed*.35f+.15f);Assert.That(runner.Feet.y,Is.EqualTo(16).Within(.1f));
            for(int i=0;i<150&&runner.SurfaceSpeedMultiplier<1;i++)yield return new WaitForFixedUpdate();Assert.AreEqual(1,runner.SurfaceSpeedMultiplier);
            for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();Assert.Greater(runner.Velocity.x,game.Config.runSpeed*.35f+1);Assert.AreEqual(RoundPhase.Run,game.Session.Phase);
        }
        [UnityTest]public IEnumerator JumpingAndRemovingTapeClearTheMovementEffect()
        {
            var tape=Place<AdhesiveTapeTrap>(new Vector2(16,16));Run();var runner=game.Arena.Runner;runner.ResetRunner(new Vector2(16,16.03f));
            for(int i=0;i<8;i++)yield return new WaitForFixedUpdate();Assert.Less(runner.SurfaceSpeedMultiplier,1);
            input.JumpPressed=input.JumpHeld=true;for(int i=0;i<6;i++)yield return new WaitForFixedUpdate();Assert.IsFalse(runner.IsGrounded);Assert.AreEqual(1,runner.SurfaceSpeedMultiplier);
            input.Clear();runner.ResetRunner(new Vector2(16,16.03f));for(int i=0;i<8;i++)yield return new WaitForFixedUpdate();Assert.Less(runner.SurfaceSpeedMultiplier,1);
            Assert.IsTrue(game.Arena.Traps.Remove(tape));Assert.AreEqual(1,runner.SurfaceSpeedMultiplier);
        }
        [UnityTest]public IEnumerator PendulumLoopsAtFixedRopeLengthFreezesOnPauseAndResetsNextRound()
        {
            var trap=PlacePendulum();Assert.AreEqual(5,trap.RopeLength,.01f);Run();float minX=100,maxX=-100;
            for(int i=0;i<140;i++){yield return new WaitForFixedUpdate();minX=Mathf.Min(minX,trap.BobPosition.x);maxX=Mathf.Max(maxX,trap.BobPosition.x);Assert.AreEqual(5,Vector2.Distance(trap.PivotPosition,trap.BobPosition),.01f);}
            Assert.Greater(maxX-minX,5);var position=trap.BobPosition;game.Session.TogglePause();yield return new WaitForSecondsRealtime(.12f);Assert.AreEqual(position,trap.BobPosition);
            game.Session.TogglePause();game.Arena.End(AttemptOutcome.Fell);game.Match.NextRound();Assert.That(Vector2.Distance(trap.BobPosition,trap.transform.position),Is.LessThan(.01f));Assert.AreEqual(5,trap.RopeLength,.01f);
        }
        [UnityTest]public IEnumerator TouchingTheMovingBobEndsTheAttempt()
        {
            var trap=PlacePendulum();Run();game.Arena.Runner.ResetRunner(trap.BobPosition-Vector2.up*2);
            for(int i=0;i<6&&game.Session.IsRunning;i++)yield return new WaitForFixedUpdate();Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.AreEqual(AttemptOutcome.TrapHit,game.Session.LastResult.Value.Outcome);Assert.AreEqual(2,game.Session.LastResult.Value.Winner);
        }
        [UnityTest]public IEnumerator ErasingPendulumReleasesItsEntireReservedSwingArea()
        {
            var trap=PlacePendulum();var hole=game.Catalog.definitions.First(t=>t.prefab is BlackHoleTrap);var point=new Vector2(43.5f,26.5f);
            Assert.IsFalse(game.Arena.Traps.CanPlace(hole,point,0,0,out var reason));StringAssert.Contains("占地",reason);
            Assert.IsTrue(game.TryBuyTape(out reason),reason);Assert.IsTrue(game.TryEraseTrap(trap.ControlPoint,out reason),reason);
            Assert.IsTrue(game.Arena.Traps.CanPlace(hole,point,0,0,out reason),reason);yield return null;Assert.AreEqual(0,game.Arena.Traps.Actors.Count);
        }
    }
}
