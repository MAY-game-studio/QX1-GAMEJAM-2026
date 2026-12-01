using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
namespace Prison.Tests
{
    public sealed class PartyMatchTests
    {
        [Test]public void BothPlayersOwnSeparateWalletsAndOnlyTrapperCanBuy()
        {using(var m=new PartyMatch(new MessageBus())){m.Round.BeginBuild();Assert.IsFalse(m.TryBuy(1,3));Assert.IsTrue(m.TryBuy(2,3));Assert.AreEqual(10,m.Player(1).Coins);Assert.AreEqual(7,m.Player(2).Coins);Assert.IsFalse(m.TryBuy(2,8));Assert.IsFalse(m.TryBuy(2,-1));}}
        [Test]public void GoalScoresOnceAwardsIncomeAndNextRoundSwapsBothRoles()
        {using(var m=new PartyMatch(new MessageBus())){m.Round.BeginBuild();m.Round.Ready();m.Round.StartAttempt();m.Round.Finish(AttemptOutcome.Arrived,4);m.Round.Finish(AttemptOutcome.Arrived,4);Assert.AreEqual(1,m.Player(1).Score);Assert.AreEqual(12,m.Player(1).Coins);Assert.AreEqual(12,m.Player(2).Coins);Assert.IsTrue(m.NextRound());Assert.AreEqual(2,m.Round.Runner);Assert.AreEqual(1,m.Round.Trapper);Assert.AreEqual(2,m.RoundNumber);Assert.IsFalse(m.NextRound());}}
        [Test]public void FallingAlsoSwapsButDoesNotAwardGoalScore()
        {using(var m=new PartyMatch(new MessageBus())){m.Round.BeginBuild();m.Round.Ready();m.Round.StartAttempt();m.Round.Finish(AttemptOutcome.Fell,1);m.NextRound();Assert.AreEqual(0,m.Player(1).Score);Assert.AreEqual(2,m.Round.Runner);m.NewMatch();Assert.AreEqual(1,m.Round.Runner);Assert.AreEqual(1,m.RoundNumber);Assert.AreEqual(10,m.Player(1).Coins);}}
        [Test]public void KeyboardGroupsRemainAttachedToPlayersAfterSwap()
        {Assert.AreEqual(KeyCode.W,KeyboardInputSource.JumpKey(1));Assert.AreEqual(KeyCode.UpArrow,KeyboardInputSource.JumpKey(2));Assert.AreEqual(KeyCode.S,KeyboardInputSource.CrouchKey(1));Assert.AreEqual(KeyCode.DownArrow,KeyboardInputSource.CrouchKey(2));}
    }
}
