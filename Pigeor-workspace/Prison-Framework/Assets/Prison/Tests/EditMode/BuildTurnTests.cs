using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class BuildTurnTests
    {
        [Test]public void TwoDistinctConfirmationsOrTimeoutCompleteBuild()
        {
            var turn=new BuildTurn();turn.Reset(60);Assert.IsFalse(turn.Complete);Assert.IsFalse(turn.Confirm(0));
            Assert.IsTrue(turn.Confirm(1));Assert.IsFalse(turn.Confirm(1));Assert.AreEqual(1,turn.ConfirmedCount);Assert.IsFalse(turn.Complete);
            Assert.IsTrue(turn.Confirm(2));Assert.IsTrue(turn.Complete);turn.Reset(60);Assert.AreEqual(0,turn.ConfirmedCount);
            turn.Tick(59);Assert.IsFalse(turn.Complete);turn.Tick(2);Assert.IsTrue(turn.Complete);Assert.AreEqual(0,turn.Remaining);
        }
        [Test]public void TapeChargesRunnerOnceAndResetsWhenRolesSwap()
        {
            using(var match=new PartyMatch(new MessageBus()))
            {
                match.Round.BeginBuild();Assert.IsFalse(match.TryUseTape());Assert.IsFalse(match.TryBuyTape(-1));Assert.IsFalse(match.TryBuyTape(11));
                Assert.IsTrue(match.TryBuyTape(5));Assert.AreEqual(5,match.Player(1).Coins);Assert.AreEqual(10,match.Player(2).Coins);
                Assert.IsFalse(match.TryBuyTape(5));Assert.IsTrue(match.TryUseTape());Assert.IsFalse(match.TryUseTape());
                match.Round.Ready();match.Round.StartAttempt();match.Round.Finish(AttemptOutcome.Fell,1);match.NextRound();
                Assert.IsFalse(match.TapePurchased);Assert.IsFalse(match.TapeUsed);Assert.AreEqual(2,match.Round.Runner);
                Assert.IsTrue(match.TryBuyTape(5));Assert.AreEqual(7,match.Player(2).Coins);Assert.AreEqual(7,match.Player(1).Coins);
                match.NewMatch();Assert.IsFalse(match.TapePurchased);
            }
        }
        [Test]public void InteractionKeysBelongToPhysicalPlayers()
        {Assert.AreEqual(KeyCode.J,KeyboardInputSource.ConfirmKey(1));Assert.AreEqual(KeyCode.Space,KeyboardInputSource.ConfirmKey(2));}
    }
}
