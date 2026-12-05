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
        [UnityTest]public IEnumerator StickerMustBeSelectedAndOnlyOneOfferCanBePlaced()
        {
            var soda=game.Catalog.definitions.First(d=>d.prefab is SodaBottleTrap);var shop=new TrapShop(new[]{soda},3,_=>0);shop.Draw();
            typeof(GameBootstrap).GetProperty("Shop").GetSetMethod(true).Invoke(game,new object[]{shop});yield return null;
            var ui=game.GetComponent<PartyGameUI>();Assert.AreEqual("Offer0",ui.BuildInteractionMode);ui.NavigateBuild(2,Vector2.right);Assert.AreEqual("Offer1",ui.BuildInteractionMode);Assert.AreEqual(0,game.Arena.Traps.Actors.Count);
            ui.InteractBuild(2);Assert.AreEqual("Position",ui.BuildInteractionMode);ui.SetPlacementCursor(new Vector2(40,30));ui.InteractBuild(2);Assert.AreEqual("Direction",ui.BuildInteractionMode);
            ui.NavigateBuild(2,Vector2.up);ui.InteractBuild(2);Assert.IsTrue(shop.ChoiceTaken);Assert.AreEqual("Confirm",ui.BuildInteractionMode);Assert.AreEqual(1,game.Arena.Traps.Actors.Count);
            var actor=game.Arena.Traps.Actors[0];Assert.That(Mathf.DeltaAngle(90,actor.transform.eulerAngles.z),Is.EqualTo(0).Within(.001f));Assert.AreEqual(Quaternion.identity,actor.GetComponentInChildren<SpriteRenderer>().transform.localRotation);
            Assert.IsTrue(game.TryRefreshShop(out _));Assert.IsFalse(game.Shop.ChoiceTaken);yield return null;Assert.AreEqual("Offer0",ui.BuildInteractionMode);
        }
        [UnityTest]public IEnumerator ManualBlackHoleBendsBubblesThenCoolsDownAndPauses()
        {
            var hole=Place<BlackHoleTrap>(new Vector2(40,26));hole.Definition.attractionDuration=.2f;hole.Definition.cooldown=.3f;Run();Assert.AreEqual(TrapCategory.Manual,hole.Category);Assert.IsFalse(hole.IsAttracting);
            bubbleObject=new GameObject("Attraction test bubble");bubbleObject.transform.position=new Vector2(39,24);var bubble=bubbleObject.AddComponent<BubbleProjectile>();bubble.Initialize(hole,Vector2.right,hole.Definition,false);
            Assert.IsTrue(hole.Activate());Assert.IsFalse(hole.Activate());for(int i=0;i<4;i++)yield return new WaitForFixedUpdate();Assert.Greater(bubble.Velocity.y,0);Assert.IsTrue(game.Session.IsRunning);
            game.Session.TogglePause();yield return new WaitForSecondsRealtime(.1f);Assert.IsTrue(hole.IsAttracting);game.Session.TogglePause();
            for(int i=0;i<9;i++)yield return new WaitForFixedUpdate();Assert.IsFalse(hole.IsAttracting);Assert.Greater(hole.CooldownRemaining,0);Assert.IsFalse(hole.Activate());
            for(int i=0;i<20;i++)yield return new WaitForFixedUpdate();Assert.IsTrue(hole.Activate());
        }
        [UnityTest]public IEnumerator RestingEraserIsSafeButFallingEraserKills()
        {
            var eraser=Place<EraserDropTrap>(new Vector2(40,19));Run();eraser.OnStoneContact(game.Arena.Runner.GetComponent<Collider2D>());Assert.IsTrue(game.Session.IsRunning);
            game.Arena.Runner.ResetRunner(new Vector2(40,11.03f));Assert.IsTrue(eraser.Activate());
            for(int i=0;i<90&&game.Session.IsRunning;i++)yield return new WaitForFixedUpdate();Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.AreEqual(AttemptOutcome.TrapHit,game.Session.LastResult.Value.Outcome);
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
