using System.Collections;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class RunnerAnimationPlayTests
    {
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        private static IEnumerator Tick(int frames){for(int i=0;i<frames;i++)yield return new WaitForFixedUpdate();yield return null;}
        [UnityTest]public IEnumerator ArtworkTracksConfiguredStandingAndCrouchingDimensions()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;var game=GameBootstrap.Instance;game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            var motor=game.Arena.Runner;var view=motor.GetComponentInChildren<RunnerAnimationView>();var drawing=view.GetComponent<SpriteRenderer>();yield return null;
            foreach(var size in new[]{new Vector2(2,3),new Vector2(4,5)})
            {
                game.Config.standingSize=size;motor.ConfigureDimensions(game.Config);motor.ResetRunner(game.Arena.SpawnPoint);
                view.Animator.Play("Idle",0,0);view.Animator.Update(0);view.SyncDimensions();Physics2D.SyncTransforms();
                Assert.That(drawing.bounds.size.x,Is.EqualTo(size.x).Within(.02f));Assert.That(drawing.bounds.size.y,Is.EqualTo(size.y).Within(.02f));
                Assert.That(drawing.bounds.min.y,Is.EqualTo(motor.Feet.y).Within(.02f));Assert.AreEqual(size,motor.GetComponent<BoxCollider2D>().size);
            }
            game.Config.crouchingSize=new Vector2(2.5f,2);var input=new TestLocalInput{CrouchHeld=true};
            for(int i=0;i<5;i++){motor.SimulateInput(input,game.Config,.02f);yield return new WaitForFixedUpdate();}
            Assert.IsTrue(motor.IsCrouching);view.Animator.Play("Crouch",0,0);view.Animator.Update(0);view.SyncDimensions();Physics2D.SyncTransforms();
            Assert.That(drawing.bounds.size.x,Is.EqualTo(2.5f).Within(.02f));Assert.That(drawing.bounds.size.y,Is.EqualTo(2).Within(.02f));
            Assert.That(drawing.bounds.min.y,Is.EqualTo(motor.Feet.y).Within(.02f));Assert.AreEqual(game.Config.crouchingSize,motor.GetComponent<BoxCollider2D>().size);
            var scale=view.transform.localScale;view.Animator.Play("Crouch",0,.55f);view.Animator.Update(0);view.SyncDimensions();Assert.AreEqual(scale,view.transform.localScale,"Animation frames must not resize the character.");
            motor.ResetRunner(game.Arena.SpawnPoint);view.Animator.Play("Idle",0,0);view.Animator.Update(0);view.SyncDimensions();
            Assert.That(drawing.bounds.size.y,Is.EqualTo(game.Config.standingSize.y).Within(.02f));
            Assert.IsTrue(motor.Capture(5));var bubble=motor.transform.Find("CaptureBubble");float initialDiameter=Mathf.Max(motor.CurrentSize.x,motor.CurrentSize.y)+.6f;float initialBubbleScale=bubble.localScale.x;
            game.Config.standingSize=new Vector2(2,3);motor.ConfigureDimensions(game.Config);view.SyncDimensions();
            Assert.That(bubble.localScale.x,Is.EqualTo(initialBubbleScale*3.6f/initialDiameter).Within(.001f));Assert.That(bubble.localPosition.y,Is.EqualTo(1.5f).Within(.001f));
        }
        [UnityTest]public IEnumerator AnimatorFollowsMovementCapturePauseDeathAndRoundReset()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;var game=GameBootstrap.Instance;game.OpenSandbox(TestMapPath.MovementArena);
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            var motor=game.Arena.Runner;var view=motor.GetComponentInChildren<RunnerAnimationView>();Assert.NotNull(view);yield return null;
            var animator=view.Animator;var drawing=view.GetComponent<SpriteRenderer>();Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"));Assert.IsFalse(motor.transform.Find("Visual").gameObject.activeSelf);
            float standingWidth=drawing.bounds.size.x;var first=drawing.sprite;yield return new WaitForSeconds(.4f);Assert.AreNotSame(first,drawing.sprite,"Idle should advance through the supplied frames.");
            game.Session.Ready();game.Session.StartAttempt();var input=new TestLocalInput();game.UseInput(input);yield return Tick(3);
            input.Move=1;yield return Tick(12);Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"));Assert.IsTrue(drawing.sprite.name.StartsWith("run_player"));
            input.Move=-1;yield return Tick(2);Assert.IsTrue(drawing.flipX);
            input.JumpPressed=input.JumpHeld=true;yield return Tick(4);Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Jump"));Assert.AreEqual(game.Config.standingSize,motor.GetComponent<BoxCollider2D>().size);
            input.Clear();motor.ResetRunner(game.Arena.SpawnPoint);yield return Tick(4);input.CrouchHeld=true;yield return Tick(4);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Crouch"));Assert.AreEqual(game.Config.crouchingSize,motor.GetComponent<BoxCollider2D>().size);
            input.Move=1;yield return Tick(10);Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Crouch"));
            input.Clear();Assert.IsTrue(motor.Capture(.6f));yield return Tick(3);Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Dizzy"));
            game.Session.TogglePause();yield return null;float normalized=animator.GetCurrentAnimatorStateInfo(0).normalizedTime,remaining=motor.CaptureRemaining;
            yield return new WaitForSecondsRealtime(.12f);Assert.That(animator.GetCurrentAnimatorStateInfo(0).normalizedTime,Is.EqualTo(normalized).Within(.001f));Assert.AreEqual(remaining,motor.CaptureRemaining);
            game.Session.TogglePause();yield return Tick(40);Assert.IsFalse(motor.IsCaptured);Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"));
            game.Arena.End(AttemptOutcome.TrapHit);yield return Tick(2);Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Die"));yield return new WaitForSeconds(1.6f);
            Assert.AreEqual("die_player14",drawing.sprite.name);Assert.That(drawing.bounds.size.x,Is.InRange(standingWidth*1.2f,standingWidth*3.5f),"Death pose must retain the full source silhouette after texture downscaling.");Assert.GreaterOrEqual(animator.GetCurrentAnimatorStateInfo(0).normalizedTime,1);
            game.Match.NextRound();yield return null;yield return null;Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"));Assert.IsFalse(animator.GetBool("Dead"));Assert.IsFalse(drawing.flipX);
            game.Session.Ready();game.Session.StartAttempt();motor.ResetRunner(game.Arena.Level.goalCenter);yield return Tick(3);Assert.AreEqual(AttemptOutcome.Arrived,game.Session.LastResult.Value.Outcome);Assert.IsFalse(animator.GetBool("Dead"));Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"));
        }
    }
}
