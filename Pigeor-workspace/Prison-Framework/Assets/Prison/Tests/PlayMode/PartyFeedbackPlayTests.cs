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
    public sealed class PartyFeedbackPlayTests
    {
        private GameBootstrap game;
        private GameObject bubbleObject;
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;game.UseInput(new TestLocalInput());game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);
            foreach(int p in new[]{1,2})typeof(PartyPlayer).GetProperty("Coins").GetSetMethod(true).Invoke(game.Match.Player(p),new object[]{100});yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(bubbleObject!=null)Object.Destroy(bubbleObject);if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        private T Place<T>(Vector2 point)where T:TrapActor
        {var data=game.Catalog.definitions.First(d=>d.prefab is T);Assert.IsTrue(game.PlaceTrap(data,point,Vector2.right,out var reason),reason);return (T)game.Arena.Traps.Actors.Last();}
        private void Run(){game.ConfirmBuild(1);game.ConfirmBuild(2);}
        [UnityTest]public IEnumerator StickerMustBeSelectedAndOtherSlotsStayAvailableAfterPlacement()
        {
            var soda=game.Catalog.definitions.First(d=>d.prefab is SodaBottleTrap);var shop=new TrapShop(new[]{soda},3,_=>0);shop.Draw();
            typeof(GameBootstrap).GetProperty("Shop").GetSetMethod(true).Invoke(game,new object[]{shop});yield return null;
            var ui=game.GetComponent<PartyGameUI>();Assert.AreEqual("Offer0",ui.BuildInteractionMode);ui.NavigateBuild(2,Vector2.right);Assert.AreEqual("Offer1",ui.BuildInteractionMode);Assert.AreEqual(0,game.Arena.Traps.Actors.Count);
            ui.InteractBuild(2);Assert.AreEqual("Position",ui.BuildInteractionMode);ui.SetPlacementCursor(new Vector2(40,30));ui.InteractBuild(2);Assert.AreEqual("Direction",ui.BuildInteractionMode);
            ui.NavigateBuild(2,Vector2.up);ui.InteractBuild(2);Assert.IsTrue(shop.ChoiceTaken);Assert.AreEqual("Offer2",ui.BuildInteractionMode);Assert.AreEqual(1,game.Arena.Traps.Actors.Count);
            Assert.IsFalse(shop.IsAvailable(1));Assert.IsTrue(shop.IsAvailable(0));Assert.IsTrue(shop.IsAvailable(2));
            var actor=game.Arena.Traps.Actors[0];Assert.That(Mathf.DeltaAngle(90,actor.transform.eulerAngles.z),Is.EqualTo(0).Within(.001f));Assert.AreEqual(Quaternion.identity,actor.GetComponentInChildren<SpriteRenderer>().transform.localRotation);
            Assert.IsTrue(game.TryRefreshShop(out _));Assert.IsFalse(game.Shop.ChoiceTaken);yield return null;Assert.AreEqual("Offer0",ui.BuildInteractionMode);
        }
        [UnityTest]public IEnumerator AutomaticBlackHoleCyclesAnimatesOnlyWhileActiveAndBendsBubbles()
        {
            var hole=Place<BlackHoleTrap>(new Vector2(40,26));hole.Definition.attractionDuration=.2f;hole.Definition.cooldown=.3f;
            var graphic=hole.GetComponentInChildren<SpriteRenderer>();var original=graphic.transform.localRotation;Run();Assert.AreEqual(TrapCategory.Automatic,hole.Category);Assert.IsNull(game.Arena.Traps.NearestManual(hole.ControlPoint));Assert.IsFalse(hole.Activate());
            bubbleObject=new GameObject("Attraction test bubble");bubbleObject.transform.position=new Vector2(39,24);var bubble=bubbleObject.AddComponent<BubbleProjectile>();bubble.Initialize(hole,Vector2.right,hole.Definition,false);
            for(int i=0;i<4;i++)yield return new WaitForFixedUpdate();Assert.Greater(bubble.Velocity.y,0);Assert.IsTrue(hole.IsAttracting);Assert.Greater(Quaternion.Angle(original,graphic.transform.localRotation),1);
            game.Session.TogglePause();var paused=graphic.transform.localRotation;yield return new WaitForSecondsRealtime(.1f);Assert.IsTrue(hole.IsAttracting);Assert.AreEqual(paused,graphic.transform.localRotation);game.Session.TogglePause();
            float deadline=Time.realtimeSinceStartup+1;while(hole.IsAttracting&&Time.realtimeSinceStartup<deadline)yield return new WaitForFixedUpdate();
            Assert.IsFalse(hole.IsAttracting);Assert.Greater(hole.CooldownRemaining,0);var idle=graphic.transform.localRotation;var idleScale=graphic.transform.localScale;
            for(int i=0;i<3;i++)yield return new WaitForFixedUpdate();Assert.AreEqual(idle,graphic.transform.localRotation);Assert.AreEqual(idleScale,graphic.transform.localScale);
            deadline=Time.realtimeSinceStartup+1;while(!hole.IsAttracting&&Time.realtimeSinceStartup<deadline)yield return new WaitForFixedUpdate();Assert.IsTrue(hole.IsAttracting);Assert.IsTrue(game.Session.IsRunning);
            game.Arena.End(AttemptOutcome.Arrived);game.Match.NextRound();Assert.IsFalse(hole.IsAttracting);Assert.AreEqual(original,graphic.transform.localRotation);
        }
        [UnityTest]public IEnumerator LandedEraserCanBePushedSlowlyAndStopsAfterReleasingMovement()
        {
            var eraser=Place<EraserDropTrap>(new Vector2(40,19));Run();float initialY=eraser.Stone.position.y;Assert.IsTrue(eraser.Activate());
            float deadline=Time.realtimeSinceStartup+3;
            while((eraser.IsFalling||eraser.Stone.position.y>initialY-.5f)&&Time.realtimeSinceStartup<deadline)yield return new WaitForFixedUpdate();
            Assert.IsFalse(eraser.IsFalling);Assert.Less(eraser.Stone.position.y,initialY-.5f);
            var bounds=eraser.Stone.GetComponent<BoxCollider2D>().bounds;var runner=game.Arena.Runner;
            runner.ResetRunner(new Vector2(bounds.min.x-game.Config.standingSize.x*.5f-.2f,bounds.min.y+.03f));
            var input=new TestLocalInput();game.UseInput(input);input.Move=1;float start=eraser.Stone.position.x;float fastest=0;
            for(int i=0;i<60;i++){yield return new WaitForFixedUpdate();fastest=Mathf.Max(fastest,Mathf.Abs(eraser.Stone.velocity.x));}
            Assert.IsTrue(game.Session.IsRunning);Assert.That(eraser.Stone.position.x-start,Is.InRange(.1f,3));Assert.Less(fastest,3);
            input.Move=0;float released=eraser.Stone.position.x;for(int i=0;i<20;i++)yield return new WaitForFixedUpdate();
            Assert.Less(Mathf.Abs(eraser.Stone.velocity.x),.2f);Assert.Less(eraser.Stone.position.x-released,.6f);Assert.IsTrue(game.Session.IsRunning);
        }
        [UnityTest]public IEnumerator RestingEraserIsSafeButFallingEraserKills()
        {
            var eraser=Place<EraserDropTrap>(new Vector2(40,19));Run();eraser.OnStoneContact(game.Arena.Runner.GetComponent<Collider2D>());Assert.IsTrue(game.Session.IsRunning);
            game.Arena.Runner.ResetRunner(new Vector2(40,11.03f));Assert.IsTrue(eraser.Activate());
            for(int i=0;i<90&&game.Session.IsRunning;i++)yield return new WaitForFixedUpdate();Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.AreEqual(AttemptOutcome.TrapHit,game.Session.LastResult.Value.Outcome);
        }
        [UnityTest]public IEnumerator LandedEraserSupportsCrouchAndRepeatedJumps()
        {
            var eraser=Place<EraserDropTrap>(new Vector2(40,19));Run();float initialY=eraser.Stone.position.y;Assert.IsTrue(eraser.Activate());
            float deadline=Time.realtimeSinceStartup+3;
            while((eraser.IsFalling||eraser.Stone.position.y>initialY-.5f)&&Time.realtimeSinceStartup<deadline)yield return new WaitForFixedUpdate();
            Assert.IsFalse(eraser.IsFalling);Assert.Less(eraser.Stone.position.y,initialY-.5f);
            // Move the fallen stone clear of its mount so the support cannot act as a low ceiling.
            var clearPosition=eraser.Stone.position+Vector2.right*5;eraser.Stone.transform.position=clearPosition;eraser.Stone.position=clearPosition;
            Physics2D.SyncTransforms();yield return new WaitForFixedUpdate();Assert.Greater(eraser.Stone.position.x,44);
            var stone=eraser.Stone.GetComponent<BoxCollider2D>();var runner=game.Arena.Runner;var input=new TestLocalInput();game.UseInput(input);
            runner.ResetRunner(new Vector2(stone.bounds.center.x,stone.bounds.max.y+.04f));
            for(int i=0;i<12;i++)yield return new WaitForFixedUpdate();Assert.IsTrue(runner.IsGrounded,"feet="+runner.Feet+" velocity="+runner.Velocity+" stone="+stone.bounds+" stoneVelocity="+eraser.Stone.velocity+" phase="+game.Session.Phase);
            input.CrouchHeld=true;for(int i=0;i<2;i++)yield return new WaitForFixedUpdate();Assert.IsTrue(runner.IsCrouching);
            input.CrouchHeld=false;for(int i=0;i<2;i++)yield return new WaitForFixedUpdate();Assert.IsFalse(runner.IsCrouching,"feet="+runner.Feet+" stone="+stone.bounds+" head overlaps="+string.Join("; ",Physics2D.OverlapBoxAll(runner.Feet+Vector2.up*(game.Config.crouchingSize.y+(game.Config.standingSize.y-game.Config.crouchingSize.y)*.5f),new Vector2(game.Config.standingSize.x-.1f,game.Config.standingSize.y-game.Config.crouchingSize.y-.06f),0,(1<<9)|(1<<10)).Select(c=>c.name+" "+c.bounds)));
            for(int attempt=0;attempt<2;attempt++)
            {
                float takeoff=runner.Feet.y;input.JumpPressed=input.JumpHeld=true;
                yield return new WaitForFixedUpdate();Assert.Greater(runner.Feet.y,takeoff+.2f);Assert.Greater(runner.Velocity.y,0);Assert.IsFalse(runner.IsGrounded);
                for(int i=0;i<4;i++)yield return new WaitForFixedUpdate();
                input.JumpHeld=false;deadline=Time.realtimeSinceStartup+3;
                while(!runner.IsGrounded&&Time.realtimeSinceStartup<deadline)yield return new WaitForFixedUpdate();
                Assert.IsTrue(runner.IsGrounded);Assert.That(runner.Feet.y,Is.EqualTo(stone.bounds.max.y).Within(.1f));Assert.IsTrue(game.Session.IsRunning);
            }
        }
        [UnityTest]public IEnumerator DeathIsVisibleBeforeResultAndTrapperReceivesScore()
        {
            Run();game.Config.resultDuration=10;game.Arena.End(AttemptOutcome.TrapHit);Assert.IsTrue(game.ShowingDeath);Assert.IsFalse(game.ContinueAfterResult());Assert.AreEqual(1,game.Match.Player(2).Score);
            yield return new WaitForSeconds(.1f);Assert.IsTrue(game.Arena.Runner.GetComponentInChildren<RunnerAnimationView>().Animator.GetCurrentAnimatorStateInfo(0).IsName("Die"));
            yield return new WaitForSeconds(game.Config.deathPresentationDuration);Assert.IsFalse(game.ShowingDeath);Assert.IsTrue(game.ContinueAfterResult());Assert.AreEqual(2,game.Session.Runner);
            yield return null;Assert.AreEqual("Offer0",game.GetComponent<PartyGameUI>().BuildInteractionMode);
        }
        [UnityTest]public IEnumerator SixAttemptsTurnMapAndTwelveAttemptsFinishMatch()
        {
            game.Config.resultDuration=100;game.Config.mapPreviewDuration=.1f;int initialMap=game.SelectedMapIndex;var oldArena=game.Arena;
            Place<PencilTrap>(new Vector2(16,16));
            for(int i=1;i<=6;i++){Run();game.Arena.End(AttemptOutcome.Arrived);if(i<6)Assert.IsTrue(game.Match.NextRound());}
            Assert.AreEqual(1,oldArena.Traps.Actors.Count);yield return new WaitForSeconds(.4f);Assert.AreEqual(3,game.DisplayRound);Assert.IsTrue(game.ContinueAfterResult());Assert.IsTrue(game.IsMapTransition);Assert.AreEqual(0,game.BuildViewBlend);
            float deadline=Time.realtimeSinceStartup+15;while(game.IsMapTransition&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsFalse(game.IsMapTransition);Assert.AreNotEqual(initialMap,game.SelectedMapIndex);Assert.AreNotSame(oldArena,game.Arena);Assert.AreEqual(0,game.Arena.Traps.Actors.Count);Assert.AreEqual(7,game.Match.RoundNumber);Assert.AreEqual(4,game.DisplayRound);Assert.AreEqual(RoundPhase.Build,game.Session.Phase);
            for(int i=7;i<=12;i++){Run();game.Arena.End(AttemptOutcome.Arrived);if(i<12)Assert.IsTrue(game.Match.NextRound());}
            Assert.IsTrue(game.MatchFinished);Assert.AreEqual(12,game.Match.Player(1).Score+game.Match.Player(2).Score);yield return new WaitForSeconds(.4f);Assert.IsTrue(game.ContinueAfterResult());Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);
        }
        [UnityTest]public IEnumerator FinalWinnerUsesTotalsEvenWhenTheLastAttemptHasTheOtherWinner()
        {
            game.Config.resultDuration=100;
            for(int i=1;i<=12;i++)
            {
                int winner=i<=7?1:2;Run();game.Arena.End(game.Session.Runner==winner?AttemptOutcome.Arrived:AttemptOutcome.TrapHit);
                if(i<12)Assert.IsTrue(game.Match.NextRound());
            }
            Assert.IsTrue(game.MatchFinished);Assert.AreEqual(2,game.Session.LastResult.Value.Winner);
            Assert.AreEqual(7,game.Match.Player(1).Score);Assert.AreEqual(5,game.Match.Player(2).Score);Assert.AreEqual(1,game.MatchWinner);
            Assert.NotNull(PackArt.Sprite("UI/P1MatchWin"));Assert.NotNull(PackArt.Sprite("UI/P2MatchWin"));
            typeof(PartyPlayer).GetProperty("Score").GetSetMethod(true).Invoke(game.Match.Player(2),new object[]{8});Assert.AreEqual(2,game.MatchWinner);
            typeof(PartyPlayer).GetProperty("Score").GetSetMethod(true).Invoke(game.Match.Player(1),new object[]{8});Assert.AreEqual(0,game.MatchWinner);yield return null;
        }
    }
}
