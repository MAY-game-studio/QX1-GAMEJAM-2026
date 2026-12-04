using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class ColaAnimationPlayTests
    {
        private GameBootstrap game;
        private readonly List<GameObject> cleanup=new List<GameObject>();
        [UnitySetUp]public IEnumerator Setup(){yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;game.UseInput(new TestLocalInput());game.OpenSandbox(TestMapPath.MovementArena);float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;game.ConfirmBuild(1);game.ConfirmBuild(2);}
        [UnityTearDown]public IEnumerator Cleanup(){foreach(var go in cleanup)if(go!=null)Object.Destroy(go);cleanup.Clear();if(game!=null)Object.Destroy(game.gameObject);Time.timeScale=1;yield return null;}
        private SodaBottleTrap Owner(Vector2 facing)
        {var data=game.Catalog.definitions.First(d=>d.prefab is SodaBottleTrap);data.projectileLifetime=.6f;var actor=Object.Instantiate(data.prefab,new Vector3(1000,1000,0),Quaternion.identity);cleanup.Add(actor.gameObject);actor.Initialize(data,facing);return (SodaBottleTrap)actor;}
        [UnityTest]public IEnumerator CompleteTenFramesStayAlignedInAllFourDirections()
        {
            foreach(var facing in new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down})
            {
                var owner=Owner(facing);var go=new GameObject("Cola animation test");cleanup.Add(go);go.transform.position=new Vector3(1200,1200,0);var bubble=go.AddComponent<BubbleProjectile>();bubble.Initialize(owner,facing,owner.Definition,true);
                var scale=bubble.SprayGraphic.transform.localScale;var seen=new HashSet<int>{bubble.AnimationFrame};Assert.AreEqual(0,bubble.AnimationFrame);
                for(int tick=0;tick<28;tick++)
                {
                    bubble.SendMessage("FixedUpdate");seen.Add(bubble.AnimationFrame);Assert.AreEqual(scale,bubble.SprayGraphic.transform.localScale);
                    Assert.AreEqual("Frame"+bubble.AnimationFrame.ToString("00"),bubble.SprayGraphic.sprite.name);
                    Assert.That(Mathf.DeltaAngle(TrapOrientation.Angle(facing)+180,bubble.SprayGraphic.transform.eulerAngles.z),Is.EqualTo(0).Within(.001f));
                }
                Assert.AreEqual(10,seen.Count);Assert.AreEqual(9,bubble.AnimationFrame);bubble.enabled=false;
            }
            yield return null;
        }
        [UnityTest]public IEnumerator PauseFreezesAnimationAndRoundResetRemovesOldSprays()
        {
            var owner=Owner(Vector2.up);Assert.IsTrue(owner.Activate());yield return new WaitForFixedUpdate();var bubble=owner.GetComponentInChildren<BubbleProjectile>();Assert.NotNull(bubble);yield return new WaitForSeconds(.12f);int frame=bubble.AnimationFrame;
            game.Session.TogglePause();yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(frame,bubble.AnimationFrame);game.Session.TogglePause();yield return new WaitForSeconds(.09f);Assert.Greater(bubble.AnimationFrame,frame);
            owner.ResetAttempt();Assert.IsFalse(owner.IsSpraying);Assert.AreEqual(0,owner.GetComponentsInChildren<BubbleProjectile>().Count(p=>p.enabled));yield return null;Assert.AreEqual(0,owner.GetComponentsInChildren<BubbleProjectile>().Length);
            Assert.IsTrue(owner.Activate());yield return new WaitForFixedUpdate();Assert.AreEqual(0,owner.GetComponentInChildren<BubbleProjectile>().AnimationFrame);
        }
    }
}
