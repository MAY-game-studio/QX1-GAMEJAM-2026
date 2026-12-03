using System.Collections;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class PaperTrapPlayTests
    {
        private GameBootstrap game;
        private GameObject crate;
        private TrapDefinition customDefinition;
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;
            while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);game.UseInput(new TestLocalInput());
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(crate!=null)Object.Destroy(crate);if(customDefinition!=null)Object.Destroy(customDefinition);if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        private T Place<T>(int index,Vector2 point)where T:TrapActor
        {
            Assert.IsTrue(game.PlaceTrap(game.Catalog.definitions[index],point,Vector2.up,out var reason),reason);
            return (T)game.Arena.Traps.Actors[game.Arena.Traps.Actors.Count-1];
        }
        private void Start(){game.Session.Ready();game.Session.StartAttempt();}
        [UnityTest]public IEnumerator ConfiguredPriceAndPencilCollisionDriveTheGame()
        {
            customDefinition=Object.Instantiate(game.Catalog.definitions[0]);customDefinition.cost=2;
            customDefinition.collisionArea=new TrapArea(new Vector2(2,2),Vector2.up);customDefinition.extendedHeight=7;
            Assert.IsTrue(game.PlaceTrap(customDefinition,new Vector2(16,16),Vector2.up,out var reason),reason);
            var pencil=(PencilTrap)game.Arena.Traps.Actors[0];var box=pencil.GetComponent<BoxCollider2D>();
            Assert.AreEqual(8,game.Match.Player(2).Coins);Assert.AreEqual(new Vector2(2,2),box.size);Assert.AreEqual(Vector2.up,box.offset);
            Start();Assert.IsTrue(pencil.Activate());float highest=0;
            for(int i=0;i<30;i++){yield return new WaitForFixedUpdate();highest=Mathf.Max(highest,pencil.CurrentHeight);Assert.AreEqual(2,box.size.x);Assert.LessOrEqual(box.size.y,7.001f);}
            Assert.That(highest,Is.EqualTo(7).Within(.001f));
        }
        [UnityTest]public IEnumerator ConfiguredBlackHoleAndEraserCollisionSizesAreApplied()
        {
            customDefinition=Object.Instantiate(game.Catalog.definitions[1]);customDefinition.collisionArea=new TrapArea(new Vector2(2,4),Vector2.right);
            Assert.IsTrue(game.PlaceTrap(customDefinition,new Vector2(40,27),Vector2.up,out var reason),reason);
            var hole=game.Arena.Traps.Actors[0].GetComponent<BoxCollider2D>();Assert.AreEqual(new Vector2(2,4),hole.size);Assert.AreEqual(Vector2.right,hole.offset);
            var eraserData=Object.Instantiate(game.Catalog.definitions[2]);
            try
            {
                eraserData.collisionArea=new TrapArea(new Vector2(4,1),new Vector2(.5f,-4));
                Assert.IsTrue(game.PlaceTrap(eraserData,new Vector2(40,19),Vector2.up,out reason),reason);
                var eraser=(EraserDropTrap)game.Arena.Traps.Actors[1];Assert.AreEqual(new Vector2(4,1),eraser.Stone.GetComponent<BoxCollider2D>().size);
                Assert.AreEqual(new Vector3(.5f,-4,0),eraser.Stone.transform.localPosition);
            }
            finally{Object.Destroy(eraserData);}
            yield return null;
        }
        [UnityTest]public IEnumerator ThreePurchasesSpendOnlyTrapperWalletAndManualTargetIsNearest()
        {
            var p=Place<PencilTrap>(0,new Vector2(16,16));Place<BlackHoleTrap>(1,new Vector2(40,27));var e=Place<EraserDropTrap>(2,new Vector2(40,19));
            Assert.AreEqual(0,game.Match.Player(2).Coins);Assert.AreEqual(10,game.Match.Player(1).Coins);
            Assert.IsFalse(game.PlaceTrap(game.Catalog.definitions[1],new Vector2(50,30),Vector2.up,out _));Start();
            Assert.AreSame(p,game.Arena.Traps.NearestManual(game.Arena.Runner.Center));Assert.IsTrue(game.Arena.Traps.ActivateNearest(game.Arena.Runner.Center));
            Assert.IsFalse(game.Arena.Traps.ActivateNearest(game.Arena.Runner.Center));Assert.IsFalse(e.HasDropped);
            yield return new WaitForFixedUpdate();
        }
        [UnityTest]public IEnumerator PencilExtendsToNineThenSlowlyRetractsAndResets()
        {
            var p=Place<PencilTrap>(0,new Vector2(16,16));Start();Assert.AreEqual(3,p.CurrentHeight);Assert.IsTrue(p.Activate());float highest=0;
            for(int i=0;i<30;i++){yield return new WaitForFixedUpdate();highest=Mathf.Max(highest,p.CurrentHeight);}
            Assert.That(highest,Is.EqualTo(9).Within(.001f));Assert.Greater(p.CurrentHeight,7);
            for(int i=0;i<220;i++)yield return new WaitForFixedUpdate();
            Assert.That(p.CurrentHeight,Is.EqualTo(3).Within(.001f));
            game.Arena.End(AttemptOutcome.Fell);game.Match.NextRound();Assert.AreEqual(0,p.CooldownRemaining);Assert.AreEqual(3,p.CurrentHeight);
        }
        [UnityTest]public IEnumerator TouchingIdlePencilKillsOnceAndDoesNotAwardGoalScore()
        {
            Place<PencilTrap>(0,new Vector2(16,16));Start();game.Arena.Runner.ResetRunner(new Vector2(16,16.03f));
            for(int i=0;i<8&&game.Session.IsRunning;i++)yield return new WaitForFixedUpdate();
            Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.AreEqual(AttemptOutcome.TrapHit,game.Session.LastResult.Value.Outcome);Assert.AreEqual(0,game.Match.Player(1).Score);Assert.AreEqual(12,game.Match.Player(1).Coins);
        }
        [UnityTest]public IEnumerator EraserFallsOnceAndReturnsToMountNextRound()
        {
            var e=Place<EraserDropTrap>(2,new Vector2(40,19));Start();Vector2 initial=e.Stone.position;
            Assert.AreEqual(new Vector2(5,2),e.Stone.GetComponent<BoxCollider2D>().size);Assert.IsTrue(e.Activate());
            for(int i=0;i<20;i++)yield return new WaitForFixedUpdate();
            Assert.Less(e.Stone.position.y,initial.y-.3f);Assert.IsFalse(e.Activate());
            game.Arena.End(AttemptOutcome.Fell);game.Match.NextRound();Assert.IsFalse(e.HasDropped);Assert.Less(Vector2.Distance(initial,e.Stone.position),.001f);Assert.AreEqual(RigidbodyType2D.Kinematic,e.Stone.bodyType);
        }
        [UnityTest]public IEnumerator DroppingEraserKillsRunnerBelowIt()
        {
            var e=Place<EraserDropTrap>(2,new Vector2(40,19));Start();game.Arena.Runner.ResetRunner(new Vector2(40,11.03f));Assert.IsTrue(e.Activate());
            for(int i=0;i<80&&game.Session.IsRunning;i++)yield return new WaitForFixedUpdate();
            Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.AreEqual(AttemptOutcome.TrapHit,game.Session.LastResult.Value.Outcome);
        }
        [UnityTest]public IEnumerator BlackHolePullsRunnerAndLooseBodyInsideNineByNine()
        {
            Place<BlackHoleTrap>(1,new Vector2(40,26));Start();game.Arena.Runner.ResetRunner(new Vector2(36.2f,24));
            crate=new GameObject("Loose object");crate.transform.position=new Vector2(43.8f,26);var rb=crate.AddComponent<Rigidbody2D>();rb.gravityScale=0;crate.AddComponent<BoxCollider2D>().size=Vector2.one*.4f;
            for(int i=0;i<6;i++)yield return new WaitForFixedUpdate();
            Assert.Greater(game.Arena.Runner.Velocity.x,.2f);Assert.Less(rb.velocity.x,-.2f);Assert.IsTrue(game.Session.IsRunning);
        }
        [UnityTest]public IEnumerator BlackHoleDoesNotPullOutsideRangeAndCoreContactIsSafe()
        {
            Place<BlackHoleTrap>(1,new Vector2(40,26));Start();crate=new GameObject("Outside object");crate.transform.position=new Vector2(48,26);var rb=crate.AddComponent<Rigidbody2D>();rb.gravityScale=0;crate.AddComponent<BoxCollider2D>().size=Vector2.one*.4f;
            for(int i=0;i<6;i++)yield return new WaitForFixedUpdate();Assert.That(rb.velocity.x,Is.EqualTo(0).Within(.001f));
            game.Arena.Runner.ResetRunner(new Vector2(40,24));for(int i=0;i<6&&game.Session.IsRunning;i++)yield return new WaitForFixedUpdate();
            Assert.IsTrue(game.Session.IsRunning);Assert.IsNull(game.Session.LastResult);Assert.AreEqual(0,game.Match.Player(1).Score);
        }
        [UnityTest]public IEnumerator BlackHoleStrengthCanBeChangedDuringTheAttempt()
        {
            var hole=Place<BlackHoleTrap>(1,new Vector2(40,26));Start();
            crate=new GameObject("Force tuning object");var rb=crate.AddComponent<Rigidbody2D>();rb.gravityScale=0;crate.AddComponent<BoxCollider2D>().size=Vector2.one*.2f;
            game.TuneBlackHoles(0,new Vector2(9,9));rb.position=new Vector2(43,26);Physics2D.SyncTransforms();
            for(int i=0;i<5;i++)yield return new WaitForFixedUpdate();Assert.That(rb.velocity.x,Is.EqualTo(0).Within(.001f));
            game.TuneBlackHoles(20,new Vector2(9,9));rb.position=new Vector2(43,26);rb.velocity=Vector2.zero;
            for(int i=0;i<5;i++)yield return new WaitForFixedUpdate();float weak=Mathf.Abs(rb.velocity.x);Assert.Greater(weak,.1f);
            game.TuneBlackHoles(80,new Vector2(9,9));rb.position=new Vector2(43,26);rb.velocity=Vector2.zero;
            for(int i=0;i<5;i++)yield return new WaitForFixedUpdate();Assert.Greater(Mathf.Abs(rb.velocity.x),weak*2.5f);Assert.AreEqual(80,hole.Definition.force);
            game.TuneBlackHoles(80,new Vector2(2,2));rb.position=new Vector2(43,26);rb.velocity=Vector2.zero;
            for(int i=0;i<5;i++)yield return new WaitForFixedUpdate();Assert.That(rb.velocity.x,Is.EqualTo(0).Within(.001f));Assert.IsTrue(game.Session.IsRunning);
        }
        [UnityTest]public IEnumerator WeakBlackHoleStillPullsRunnerWithoutKilling()
        {
            Place<BlackHoleTrap>(1,new Vector2(40,26));game.TuneBlackHoles(2,new Vector2(9,9));game.Config.gravity=1;game.Config.fallGravityMultiplier=1;Start();game.Arena.Runner.ResetRunner(new Vector2(36,24));
            for(int i=0;i<12;i++)yield return new WaitForFixedUpdate();Assert.Greater(game.Arena.Runner.Velocity.x,.05f);Assert.IsTrue(game.Session.IsRunning);
        }
        [UnityTest]public IEnumerator PauseFreezesPencilAnimation()
        {
            var p=Place<PencilTrap>(0,new Vector2(16,16));Start();p.Activate();for(int i=0;i<8;i++)yield return new WaitForFixedUpdate();
            game.Session.TogglePause();float height=p.CurrentHeight;yield return new WaitForSecondsRealtime(.08f);Assert.AreEqual(height,p.CurrentHeight);game.Session.TogglePause();
        }
    }
}
