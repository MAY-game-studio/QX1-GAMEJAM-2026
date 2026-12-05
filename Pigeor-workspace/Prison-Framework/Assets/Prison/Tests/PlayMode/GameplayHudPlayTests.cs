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
    public sealed class GameplayHudPlayTests
    {
        private GameBootstrap game;
        private PartyGameUI ui;
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;game.UseInput(new TestLocalInput());game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);ui=game.GetComponent<PartyGameUI>();yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator BothConfirmationsStartAndLockBuildActions()
        {
            Assert.AreEqual(60,game.Config.buildDuration);Assert.Greater(game.BuildTurn.Remaining,58);
            Assert.IsTrue(game.ConfirmBuild(2));Assert.AreEqual(RoundPhase.Build,game.Session.Phase);Assert.IsFalse(game.ConfirmBuild(2));Assert.AreEqual(1,game.BuildTurn.ConfirmedCount);
            int coins=game.Match.Player(2).Coins;Assert.IsFalse(game.TryRefreshShop(out _));Assert.IsFalse(game.PlaceTrap(game.Catalog.definitions[0],new Vector2(16,16),Vector2.up,out _));Assert.AreEqual(coins,game.Match.Player(2).Coins);
            Assert.IsTrue(game.ConfirmBuild(1));Assert.AreEqual(RoundPhase.Run,game.Session.Phase);yield return null;
            game.Arena.End(AttemptOutcome.Fell);game.Match.NextRound();Assert.AreEqual(0,game.BuildTurn.ConfirmedCount);Assert.AreEqual(60,game.BuildTurn.Remaining);Assert.IsTrue(game.CanEditBuild(2));
        }
        [UnityTest]public IEnumerator ExpiredBuildAutomaticallyStartsWithoutVotes()
        {game.BuildTurn.Tick(60);yield return null;Assert.AreEqual(RoundPhase.Run,game.Session.Phase);}
        [UnityTest]public IEnumerator TapeInvalidTargetDoesNotConsumeAndRemovalFreesFootprint()
        {
            var d=game.Catalog.definitions.First(t=>t.prefab is PencilTrap);var point=new Vector2(16,16);
            Assert.IsTrue(game.PlaceTrap(d,point,Vector2.up,out var reason),reason);var actor=game.Arena.Traps.Actors[0];
            Assert.IsFalse(game.TryEraseTrap(actor.ControlPoint,out _));Assert.IsTrue(game.TryBuyTape(out reason),reason);Assert.AreEqual(5,game.Match.Player(1).Coins);
            Assert.IsFalse(game.TryEraseTrap(new Vector2(40,40),out _));Assert.IsFalse(game.Match.TapeUsed);
            Assert.IsTrue(game.TryEraseTrap(actor.ControlPoint,out reason),reason);Assert.IsTrue(game.Match.TapeUsed);Assert.AreEqual(0,game.Arena.Traps.Actors.Count);
            Assert.IsTrue(game.Arena.Traps.CanPlace(d,point,0,game.Config.manualSpacing,out reason,Vector2.up),reason);
            Assert.IsTrue(game.PlaceTrap(d,point,Vector2.up,out reason),reason);Assert.IsFalse(game.TryEraseTrap(game.Arena.Traps.Actors[0].ControlPoint,out _));Assert.IsFalse(game.TryBuyTape(out _));yield return null;
        }
        [UnityTest]public IEnumerator RunnerConfirmationLocksTapeAndKeyboardCanConfirmBothPlayers()
        {
            // P1 begins on tape. Move right into their own confirmation control.
            ui.NavigateBuild(1,Vector2.right);ui.InteractBuild(1);Assert.IsTrue(game.BuildTurn.HasConfirmed(1));Assert.IsFalse(game.TryBuyTape(out _));
            // P2 begins on the first offer. Up selects their confirmation control.
            ui.NavigateBuild(2,Vector2.up);ui.InteractBuild(2);Assert.AreEqual(RoundPhase.Run,game.Session.Phase);yield return null;
        }
        [UnityTest]public IEnumerator DirectionalPlacementUsesPositionThenDirectionAndConfirmation()
        {
            // A controlled shop pool avoids random test outcomes while using the real interaction path.
            var soda=game.Catalog.definitions.First(d=>d.prefab is SodaBottleTrap);
            var controlled=new TrapShop(new[]{soda},3,_=>0);controlled.Draw();
            typeof(GameBootstrap).GetProperty("Shop").GetSetMethod(true).Invoke(game,new object[]{controlled});yield return null;
            int slot=game.Shop.Offers.ToList().FindIndex(d=>d.directional);Assert.GreaterOrEqual(slot,0);
            for(int i=0;i<slot;i++)ui.NavigateBuild(2,Vector2.right);ui.InteractBuild(2);Assert.AreEqual("Position",ui.BuildInteractionMode);
            ui.SetPlacementCursor(new Vector2(40,30));ui.InteractBuild(2);Assert.AreEqual("Direction",ui.BuildInteractionMode);Assert.AreEqual(0,game.Arena.Traps.Actors.Count);Assert.AreEqual(Vector2.right,ui.PlacementDirection);
            ui.NavigateBuild(2,Vector2.up);ui.InteractBuild(2);Assert.AreEqual(1,game.Arena.Traps.Actors.Count);Assert.AreEqual(Vector2.up,game.Arena.Traps.Actors[0].Facing);Assert.AreEqual("Offer"+((slot+1)%3),ui.BuildInteractionMode);
        }
        [UnityTest]public IEnumerator MapAnimatesIntoBuildViewportAndReturnsToFullScreen()
        {
            yield return new WaitForSeconds(.55f);Assert.AreEqual(GameplayHudLayout.CameraViewport(1),Camera.main.rect);
            game.ConfirmBuild(1);game.ConfirmBuild(2);yield return new WaitForSeconds(.55f);Assert.AreEqual(new Rect(0,0,1,1),Camera.main.rect);
            game.Arena.End(AttemptOutcome.Fell);game.Match.NextRound();yield return new WaitForSeconds(.55f);Assert.AreEqual(GameplayHudLayout.CameraViewport(1),Camera.main.rect);
        }
        [UnityTest]public IEnumerator ExactStickerSlotStaysYellowDuringPlacementAndClearsOnRefreshOrCancel()
        {
            var soda=Object.Instantiate(game.Catalog.definitions.First(d=>d.prefab is SodaBottleTrap));soda.cost=0;
            try
            {
                // All three offers deliberately reference the same trap: selection is per slot.
                var controlled=new TrapShop(new[]{soda},3,_=>0);controlled.Draw();
                typeof(GameBootstrap).GetProperty("Shop").GetSetMethod(true).Invoke(game,new object[]{controlled});yield return null;
                Assert.AreEqual(-1,ui.HighlightedStickerSlot);ui.NavigateBuild(2,Vector2.right);ui.InteractBuild(2);
                Assert.AreEqual("Position",ui.BuildInteractionMode);Assert.AreEqual(1,ui.HighlightedStickerSlot);
                ui.SetPlacementCursor(new Vector2(40,30));ui.InteractBuild(2);Assert.AreEqual("Direction",ui.BuildInteractionMode);Assert.AreEqual(1,ui.HighlightedStickerSlot);
                ui.NavigateBuild(2,Vector2.up);ui.InteractBuild(2);yield return null;
                Assert.IsTrue(game.Shop.ChoiceTaken);Assert.AreEqual(1,game.Arena.Traps.Actors.Count);Assert.AreEqual(1,ui.HighlightedStickerSlot);
                Assert.IsTrue(game.TryRefreshShop(out var reason),reason);yield return null;Assert.AreEqual(-1,ui.HighlightedStickerSlot);
                ui.InteractBuild(2);Assert.AreEqual(0,ui.HighlightedStickerSlot);
                for(int i=0;i<60&&ui.BuildInteractionMode=="Position";i++)ui.NavigateBuild(2,Vector2.down);
                Assert.AreEqual("Offer0",ui.BuildInteractionMode);Assert.AreEqual(-1,ui.HighlightedStickerSlot);
            }
            finally{Object.Destroy(soda);}
        }
        [UnityTest]public IEnumerator BothTrappersCanUseAllThreeSlotsIndependentlyAndRefreshRestoresThem()
        {
            var soda=Object.Instantiate(game.Catalog.definitions.First(d=>d.prefab is SodaBottleTrap));soda.cost=1;
            try
            {
                foreach(int player in new[]{2,1})
                {
                    Assert.AreEqual(player,game.Session.Trapper);
                    typeof(PartyPlayer).GetProperty("Coins").GetSetMethod(true).Invoke(game.Match.Player(player),new object[]{20});
                    var shop=new TrapShop(new[]{soda},3,_=>0);shop.Draw();
                    typeof(GameBootstrap).GetProperty("Shop").GetSetMethod(true).Invoke(game,new object[]{shop});yield return null;
                    int actors=game.Arena.Traps.Actors.Count;
                    for(int slot=0;slot<3;slot++)
                    {
                        Assert.AreEqual("Offer"+slot,ui.BuildInteractionMode);ui.InteractBuild(player);Assert.AreEqual("Position",ui.BuildInteractionMode);
                        if(slot==0)
                        {
                            ui.SetPlacementCursor(game.Arena.SpawnPoint);ui.InteractBuild(player);
                            Assert.AreEqual("Position",ui.BuildInteractionMode);Assert.AreEqual(0,shop.UsedCount);Assert.AreEqual(20,game.Match.Player(player).Coins);
                        }
                        ui.SetPlacementCursor(new Vector2(40+slot*12,30));ui.InteractBuild(player);Assert.AreEqual("Direction",ui.BuildInteractionMode);
                        ui.NavigateBuild(player,Vector2.up);ui.InteractBuild(player);
                        Assert.AreEqual(slot+1,shop.UsedCount);Assert.AreEqual(2-slot,shop.RemainingCount);Assert.AreEqual(19-slot,game.Match.Player(player).Coins);
                        Assert.AreEqual(actors+slot+1,game.Arena.Traps.Actors.Count);
                        for(int i=0;i<3;i++){Assert.AreEqual(i>slot,shop.IsAvailable(i));Assert.AreEqual(i<=slot,ui.IsStickerLifted(i));}
                    }
                    Assert.AreEqual("Confirm",ui.BuildInteractionMode);Assert.IsFalse(shop.Choose(0));Assert.AreEqual(3,shop.UsedCount);
                    Assert.IsTrue(game.TryRefreshShop(out var reason),reason);yield return null;
                    Assert.AreEqual(0,shop.UsedCount);Assert.AreEqual(3,shop.RemainingCount);Assert.AreEqual("Offer0",ui.BuildInteractionMode);
                    Assert.AreEqual(actors+3,game.Arena.Traps.Actors.Count);for(int i=0;i<3;i++){Assert.IsTrue(shop.IsAvailable(i));Assert.IsFalse(ui.IsStickerLifted(i));}
                    game.ConfirmBuild(1);game.ConfirmBuild(2);game.Arena.End(AttemptOutcome.Arrived);Assert.IsTrue(game.Match.NextRound());
                    // Old traps survive a normal round, so clear them only for the second player's controlled fixture.
                    foreach(var actor in game.Arena.Traps.Actors.ToArray())game.Arena.Traps.Remove(actor);
                    yield return null;
                }
            }
            finally{Object.Destroy(soda);}
        }
    }
}
