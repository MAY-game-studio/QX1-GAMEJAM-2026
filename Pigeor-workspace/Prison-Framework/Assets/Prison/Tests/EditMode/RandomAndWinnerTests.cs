using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
namespace Prison.Tests
{
    public sealed class RandomAndWinnerTests
    {
        [Test]public void RandomSelectionIncludesBothValidMapsAndSkipsInvalidFiles()
        {
            var maps=MapSelection.Discover();Assert.AreEqual(0,MapSelection.PickRandom(maps,_=>0));Assert.AreEqual(1,MapSelection.PickRandom(maps,count=>count-1));
            var mixed=new[]{new MapChoice("missing-map-for-test.json"),maps[1]};Assert.AreEqual(1,MapSelection.PickRandom(mixed,_=>0));
            Assert.AreEqual(-1,MapSelection.PickRandom(new[]{mixed[0]}));Assert.AreEqual(-1,MapSelection.PickRandom(new MapChoice[0]));
        }
        [TestCase(1,AttemptOutcome.Arrived,1)][TestCase(1,AttemptOutcome.Fell,2)][TestCase(1,AttemptOutcome.TrapHit,2)]
        [TestCase(2,AttemptOutcome.Arrived,2)][TestCase(2,AttemptOutcome.Fell,1)][TestCase(2,AttemptOutcome.TrapHit,1)]
        public void ResultWinnerUsesTheRunnerAtTheTimeOfTheAttempt(int runner,AttemptOutcome outcome,int expected)
        {Assert.AreEqual(expected,new AttemptResult(runner,outcome,1).Winner);}
    }
}
