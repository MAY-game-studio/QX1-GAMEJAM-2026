using System.Collections;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class BootstrapSmokeTests
    {
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator MainMenuToGoalToSecondRoundWorksOnUploadedMap()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;
            var g=GameBootstrap.Instance;Assert.NotNull(g);Assert.AreEqual(RoundPhase.MainMenu,g.Session.Phase);g.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;
            while((g.Scenes.IsLoading||g.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(g.Arena);Assert.AreEqual(80,g.Arena.Level.map.data.width);Assert.AreEqual(45,g.Arena.Level.map.data.height);
            Assert.AreEqual(RoundPhase.Build,g.Session.Phase);Assert.AreEqual(7,g.Catalog.definitions.Length);
            g.Session.Ready();g.Session.StartAttempt();yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            var box=g.Arena.Runner.GetComponent<BoxCollider2D>();Assert.AreEqual(new Vector2(3,4),box.size);
            float time=g.Arena.Seconds;g.Session.TogglePause();yield return null;Assert.AreEqual(0,Time.timeScale);Assert.AreEqual(time,g.Arena.Seconds);g.Session.TogglePause();
            g.Arena.Runner.ResetRunner(new Vector2(74,16.05f));
            for(int i=0;i<30&&g.Session.IsRunning;i++)yield return new WaitForFixedUpdate();
            Assert.AreEqual(RoundPhase.Result,g.Session.Phase);Assert.AreEqual(1,g.Match.Player(1).Score);Assert.AreEqual(12,g.Match.Player(2).Coins);
            g.Match.NextRound();Assert.AreEqual(2,g.Session.Runner);Assert.AreEqual(RoundPhase.Build,g.Session.Phase);
            Assert.Less(Vector2.Distance(g.Arena.Runner.Feet,g.Arena.SpawnPoint),.01f);
            g.Session.Ready();g.Session.StartAttempt();g.Arena.Runner.ResetRunner(new Vector2(40,-6));yield return null;yield return null;
            Assert.AreEqual(RoundPhase.Result,g.Session.Phase);Assert.AreEqual(0,g.Match.Player(2).Score);g.Match.NextRound();Assert.AreEqual(1,g.Session.Runner);Assert.AreEqual(3,g.Match.RoundNumber);
            Object.Destroy(g.gameObject);yield return null;Assert.IsNull(GameBootstrap.Instance);
        }
        [UnityTest]public IEnumerator DemoMapCanBeCrossedUsingMovementAndTwoJumps()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;var g=GameBootstrap.Instance;g.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;
            while((g.Scenes.IsLoading||g.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(g.Arena,"Arena did not load within 10 seconds.");
            var input=new TestLocalInput();g.UseInput(input);g.Session.Ready();g.Session.StartAttempt();
            int jumps=0;float hold=0;
            for(int i=0;i<1600&&g.Session.IsRunning;i++)
            {
                input.Move=1;float x=g.Arena.Runner.Feet.x;
                if(g.Arena.Runner.IsGrounded&&((jumps==0&&x>=16)||(jumps==1&&x>=53)))
                {input.JumpPressed=true;hold=jumps==0?.35f:.12f;jumps++;}
                input.JumpHeld=hold>0;hold-=Time.fixedDeltaTime;yield return new WaitForFixedUpdate();
            }
            Assert.AreEqual(RoundPhase.Result,g.Session.Phase);Assert.AreEqual(AttemptOutcome.Arrived,g.Session.LastResult.Value.Outcome);Assert.AreEqual(1,g.Match.Player(1).Score);
        }
    }
}
