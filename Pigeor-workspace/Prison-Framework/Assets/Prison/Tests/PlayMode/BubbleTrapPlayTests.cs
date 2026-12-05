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
    public sealed class BubbleTrapPlayTests
    {
        private GameBootstrap game;
        private TestLocalInput input;
        private GameObject wall;
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;input=new TestLocalInput();game.UseInput(input);game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;Assert.NotNull(game.Arena);Assert.AreEqual(7,game.Catalog.definitions.Length);
            typeof(PartyPlayer).GetProperty("Coins").GetSetMethod(true).Invoke(game.Match.Player(game.Session.Trapper),new object[]{100});
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(wall!=null)Object.Destroy(wall);if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        private T Place<T>(Vector2 point,Vector2 facing)where T:TrapActor
        {
            var data=game.Catalog.definitions.First(d=>d.prefab is T);Assert.IsTrue(game.PlaceTrap(data,point,facing,out var reason),reason);return (T)game.Arena.Traps.Actors.Last();
        }
        private void StartRun(){game.Session.Ready();game.Session.StartAttempt();}
        [UnityTest]public IEnumerator BubbleGunStaysUprightMirrorsLeftRightAndRejectsVerticalPlacement()
        {
            var gun=game.Catalog.definitions.First(d=>d.prefab is BubbleGunTrap);var shop=new TrapShop(new[]{gun},3,_=>0);shop.Draw();
            typeof(GameBootstrap).GetProperty("Shop").GetSetMethod(true).Invoke(game,new object[]{shop});yield return null;
            var ui=game.GetComponent<PartyGameUI>();Assert.AreEqual(2,TrapOrientation.Directions(gun).Count);
            foreach(var facing in new[]{Vector2.left,Vector2.right})
            {
                ui.InteractBuild(2);ui.SetPlacementCursor(new Vector2(facing.x<0?40:52,30));ui.InteractBuild(2);Assert.AreEqual("Direction",ui.BuildInteractionMode);
                ui.NavigateBuild(2,Vector2.up);Assert.AreEqual(Vector2.right,ui.PlacementDirection);ui.NavigateBuild(2,facing);ui.NavigateBuild(2,Vector2.down);Assert.AreEqual(facing,ui.PlacementDirection);
                ui.InteractBuild(2);var actor=(BubbleGunTrap)game.Arena.Traps.Actors.Last();var graphic=actor.GetComponentInChildren<SpriteRenderer>();
                Assert.That(Mathf.DeltaAngle(0,graphic.transform.eulerAngles.z),Is.EqualTo(0).Within(.001f));Assert.IsFalse(graphic.flipY);Assert.AreEqual(facing==Vector2.right,graphic.flipX);
                Assert.That(actor.Muzzle.y,Is.EqualTo(actor.transform.position.y+gun.muzzleOffset.y).Within(.001f));
                Assert.That(actor.Muzzle.x,Is.EqualTo(actor.transform.position.x+gun.muzzleOffset.x*facing.x).Within(.001f));
                Physics2D.SyncTransforms();Assert.That(Vector2.Distance(TrapPlacementService.CollisionBounds(gun,actor.transform.position,facing).center,actor.GetComponent<BoxCollider2D>().bounds.center),Is.LessThan(.001f));
            }
            Assert.IsFalse(game.Arena.Traps.CanPlace(gun,new Vector2(64,30),0,game.Config.manualSpacing,out var reason,Vector2.up));StringAssert.Contains("朝左或朝右",reason);
        }
        [UnityTest]public IEnumerator AutomaticBubbleCapturesThenReleasesPlayerWithoutKilling()
        {
            Place<BubbleGunTrap>(new Vector2(16,18),Vector2.left);StartRun();
            for(int i=0;i<240&&!game.Arena.Runner.IsCaptured;i++)yield return new WaitForFixedUpdate();
            var runner=game.Arena.Runner;Assert.IsTrue(runner.IsCaptured);var feet=runner.Feet;input.Move=1;input.JumpPressed=input.JumpHeld=true;
            for(int i=0;i<20;i++)yield return new WaitForFixedUpdate();Assert.Less(Vector2.Distance(feet,runner.Feet),.02f);Assert.Less(runner.Velocity.magnitude,.01f);
            for(int i=0;i<200&&runner.IsCaptured;i++)yield return new WaitForFixedUpdate();
            Assert.IsFalse(runner.IsCaptured);Assert.IsTrue(game.Session.IsRunning);Assert.AreEqual(0,game.Match.Player(1).Score);
            input.JumpHeld=input.JumpPressed=false;for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();Assert.Greater(runner.Velocity.x,0);
        }
        [UnityTest]public IEnumerator CaptureDoesNotStackAndPauseAndResetAreSafe()
        {
            StartRun();var runner=game.Arena.Runner;Assert.IsTrue(runner.Capture(.3f));for(int i=0;i<5;i++)yield return new WaitForFixedUpdate();float time=runner.CaptureRemaining;
            Assert.IsFalse(runner.Capture(2));Assert.AreEqual(time,runner.CaptureRemaining);game.Session.TogglePause();yield return new WaitForSecondsRealtime(.05f);Assert.AreEqual(time,runner.CaptureRemaining);
            game.Session.TogglePause();game.Arena.End(AttemptOutcome.Fell);Assert.IsTrue(game.Match.NextRound());Assert.IsFalse(runner.IsCaptured);Assert.AreEqual(0,runner.CaptureRemaining);yield return null;
        }
        [UnityTest]public IEnumerator MapWallBlocksCaptureBubbles()
        {
            Place<BubbleGunTrap>(new Vector2(16,18),Vector2.left);wall=new GameObject("Bubble blocker");wall.layer=9;wall.transform.position=new Vector2(12,18);wall.AddComponent<BoxCollider2D>().size=new Vector2(1,5);Physics2D.SyncTransforms();StartRun();
            for(int i=0;i<300;i++){yield return new WaitForFixedUpdate();Assert.IsFalse(game.Arena.Runner.IsCaptured);}
            Assert.IsTrue(game.Session.IsRunning);
        }
        [UnityTest]public IEnumerator SodaCanPushInEachOfTheFourDirections()
        {
            var soda=Place<SodaBottleTrap>(new Vector2(40,30),Vector2.right);StartRun();
            foreach(var facing in new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down})
            {
                // Keep the target close enough for the short spray to reach it even while it falls.
                soda.Initialize(soda.Definition,facing);var runner=game.Arena.Runner;runner.ResetRunner(soda.Muzzle+facing*2-Vector2.up*game.Config.standingSize.y*.5f);
                Assert.IsTrue(game.Arena.Traps.ActivateNearest(runner.Center));Assert.IsFalse(soda.Activate());
                // Detect the directional impulse itself, before later terrain
                // collisions legitimately cancel the resulting velocity.
                var previous=runner.Velocity;bool pushed=false;
                for(int i=0;i<20&&!pushed;i++)
                {yield return new WaitForFixedUpdate();var velocity=runner.Velocity;pushed=Vector2.Dot(velocity-previous,facing)>6;previous=velocity;}
                Assert.IsTrue(pushed,"No impulse along "+facing);
                Assert.IsTrue(game.Session.IsRunning);
            }
        }
        [UnityTest]public IEnumerator SodaCooldownPausesAndNextRoundClearsProjectiles()
        {
            var soda=Place<SodaBottleTrap>(new Vector2(40,30),Vector2.right);StartRun();Assert.IsTrue(soda.Activate());for(int i=0;i<20;i++)yield return new WaitForFixedUpdate();
            Assert.IsTrue(soda.IsSpraying);Assert.Greater(soda.GetComponentsInChildren<BubbleProjectile>().Length,0);float cooldown=soda.CooldownRemaining;
            game.Session.TogglePause();yield return new WaitForSecondsRealtime(.05f);Assert.AreEqual(cooldown,soda.CooldownRemaining);game.Session.TogglePause();
            game.Arena.End(AttemptOutcome.Fell);game.Match.NextRound();yield return null;Assert.IsFalse(soda.IsSpraying);Assert.AreEqual(0,soda.CooldownRemaining);Assert.AreEqual(0,soda.GetComponentsInChildren<BubbleProjectile>().Length);
        }
        [UnityTest]public IEnumerator RotationInputIsOnlyRoutedDuringBuildForBothTrappers()
        {
            int rotations=0;game.RotatePlacementRequested+=()=>rotations++;
            Assert.AreEqual(2,game.Session.Trapper);input.RotatePressed=true;yield return null;Assert.AreEqual(1,rotations);
            game.Session.Ready();input.RotatePressed=true;yield return null;Assert.AreEqual(1,rotations);game.Session.StartAttempt();input.RotatePressed=true;yield return null;Assert.AreEqual(1,rotations);
            game.Arena.End(AttemptOutcome.Fell);game.Match.NextRound();Assert.AreEqual(1,game.Session.Trapper);input.RotatePressed=true;yield return null;Assert.AreEqual(2,rotations);
        }
    }
}
