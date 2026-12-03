using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class ReferenceTraversalPlayTests
    {
        private struct Stop
        {
            public Vector2 point;public bool walk;public float delayRise;
            public Stop(float x,float y,bool walk=false,float delayRise=0){point=new Vector2(x,y);this.walk=walk;this.delayRise=delayRise;}
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator SakuraCanBeClearedFromSpawnWithOnlyMovementAndJump()
        {yield return Traverse(null,new[]{new Stop(25,10),new Stop(38,19),new Stop(34,30,false,11.4f),new Stop(18.5f,39,false,9.4f)});}
        [UnityTest]public IEnumerator WheatCanBeClearedFromSpawnWithOnlyMovementAndJump()
        {yield return Traverse("Assets/Config/Maps/02-Wheat.json",new[]{new Stop(33,1,true),new Stop(43,10),new Stop(47,10,true),new Stop(59,18),new Stop(46,27),new Stop(31,24),new Stop(20,32),new Stop(4,32)});}
        private IEnumerator Traverse(string path,Stop[] stops)
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;var game=GameBootstrap.Instance;var input=new TestLocalInput();game.UseInput(input);game.OpenSandbox(path);
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);var motor=game.Arena.Runner;game.ConfirmBuild(1);game.ConfirmBuild(2);Time.timeScale=4;
            int stage=0,ticks=0,jumps=0;bool launched=false;float takeoffY=0;var trace=new Queue<string>();
            while(ticks++<2000&&game.Session.IsRunning)
            {
                var target=stops[Mathf.Min(stage,stops.Length-1)];float dx=target.point.x-motor.Feet.x;
                if(motor.IsGrounded&&Mathf.Abs(motor.Feet.y-target.point.y)<.3f&&Mathf.Abs(dx)<.9f&&Mathf.Abs(motor.Velocity.x)<4)
                {stage++;launched=false;if(stage>=stops.Length){input.Clear();break;}target=stops[stage];}
                input.Move=Steer(motor,target.point.x,game.Config);input.JumpHeld=launched;
                if(!target.walk&&motor.IsGrounded&&(!launched||motor.Feet.y<target.point.y-.5f))
                {input.JumpPressed=true;input.JumpHeld=true;launched=true;takeoffY=motor.Feet.y;jumps++;}
                if(launched&&target.delayRise>0&&motor.Velocity.y>0&&motor.Feet.y<takeoffY+target.delayRise)input.Move=0;
                if(ticks%35==0){trace.Enqueue("stage="+stage+" feet="+motor.Feet+" v="+motor.Velocity+" grounded="+motor.IsGrounded);if(trace.Count>16)trace.Dequeue();}
                yield return new WaitForFixedUpdate();
            }
            // Reaching a trigger can occur on the next physics callback.
            for(int i=0;i<5&&game.Session.IsRunning;i++)yield return new WaitForFixedUpdate();
            Assert.AreEqual(RoundPhase.Result,game.Session.Phase,"Traversal stopped at stage "+stage+" after "+jumps+" jumps\n"+string.Join("\n",trace));
            Assert.AreEqual(AttemptOutcome.Arrived,game.Session.LastResult.Value.Outcome,"Traversal failed at "+motor.Feet+"\n"+string.Join("\n",trace));
            Assert.AreEqual(1,game.Match.Player(1).Score);TestContext.WriteLine(game.CurrentMap.name+": cleared with "+jumps+" jumps, "+ticks+" fixed steps; terrain unchanged.");
        }
        private static float Steer(RunnerMotor motor,float x,GameConfig config)
        {
            float dx=x-motor.Feet.x,v=motor.Velocity.x;if(Mathf.Abs(dx)<.25f&&Mathf.Abs(v)<1)return 0;
            float brake=motor.IsGrounded?config.acceleration:config.airTurnAcceleration;
            if(v*dx>0&&v*v/(2*brake)>Mathf.Max(0,Mathf.Abs(dx)-.2f))return -Mathf.Sign(v);
            return Mathf.Sign(dx);
        }
    }
}
