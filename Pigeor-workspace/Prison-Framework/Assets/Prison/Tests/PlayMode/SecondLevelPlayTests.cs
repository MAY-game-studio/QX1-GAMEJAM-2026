using System.Collections;
using System.IO;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class SecondLevelPlayTests
    {
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator MenuSelectionSecondLevelGoalTriggerAndReturnToFirstLevelWork()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;var game=GameBootstrap.Instance;Assert.AreEqual(2,game.Maps.Count);Assert.AreEqual(0,game.SelectedMapIndex);Assert.IsFalse(game.SelectMap(-1));Assert.IsFalse(game.SelectMap(2));Assert.IsTrue(game.SelectMap(1));Assert.AreEqual(1,game.SelectedMapIndex);game.OpenSandbox();
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);var map=game.Arena.Level.map.data;Assert.AreEqual("level-02",map.level.id);Assert.AreEqual(new Vector2(10,1.03f),game.Arena.SpawnPoint);
            Assert.AreEqual(new Vector2(3.5f,34.5f),game.Arena.Level.goalCenter);
            var theme=Object.FindObjectOfType<LevelArtTheme>();Assert.NotNull(theme);Assert.NotNull(theme.background);Assert.NotNull(theme.grass);Assert.NotNull(theme.wood);Assert.NotNull(theme.flag);Assert.NotNull(theme.upperPlatform);Assert.IsFalse(game.SelectMap(0));
            Assert.IsTrue(GameObject.Find("Red finish flag").activeInHierarchy);Assert.IsFalse(Object.FindObjectOfType<GoalZone>().transform.Find("Finish Gate").gameObject.activeSelf);
            yield return new WaitForSeconds(.55f);var camera=Camera.main;Assert.AreEqual(GameplayHudLayout.CameraViewport(1),camera.rect);
            var bottom=camera.WorldToViewportPoint(Vector3.zero);var top=camera.WorldToViewportPoint(new Vector3(80,45));Assert.GreaterOrEqual(bottom.y,0);Assert.LessOrEqual(top.y,1);
            if(!SystemInfo.graphicsDeviceType.Equals(UnityEngine.Rendering.GraphicsDeviceType.Null))Capture(camera,"TestResults/second-level-overview.bmp");
            game.Session.Ready();game.Session.StartAttempt();var input=new TestLocalInput();game.UseInput(input);yield return new WaitForFixedUpdate();
            var motor=game.Arena.Runner;Assert.That(Vector2.Distance(motor.Feet,map.level.spawn),Is.LessThan(.1f));
            input.Move=1;float start=motor.Feet.x;for(int i=0;i<15;i++)yield return new WaitForFixedUpdate();Assert.Greater(motor.Feet.x,start);
            // Verify the finish trigger and scoring independently of traversal;
            // the authored terrain must not be changed to satisfy a route test.
            input.Clear();motor.ResetRunner(map.level.goalCenter);
            for(int i=0;i<20&&game.Session.IsRunning;i++)yield return new WaitForFixedUpdate();
            Assert.AreEqual(RoundPhase.Result,game.Session.Phase);Assert.AreEqual(AttemptOutcome.Arrived,game.Session.LastResult.Value.Outcome);Assert.AreEqual(1,game.Match.Player(1).Score);
            yield return new WaitForSeconds(.55f);Assert.AreEqual(new Rect(0,0,1,1),camera.rect);
            game.Match.NextRound();Assert.AreEqual(2,game.Session.Runner);Assert.That(Vector2.Distance(motor.Feet,map.level.spawn),Is.LessThan(.01f));
            game.Session.ReturnToMenu();Assert.AreEqual(1,game.SelectedMapIndex);Assert.IsTrue(game.SelectMap(0));var previous=game.Arena;game.OpenSandbox();deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==previous||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;Assert.AreEqual("level-01",game.CurrentMap.level.id);Assert.AreEqual(new Vector2(10,2.03f),game.Arena.SpawnPoint);Assert.IsNull(Object.FindObjectOfType<LevelArtTheme>().upperPlatform);
        }
        private static void Capture(Camera camera,string path)
        {
            var old=RenderTexture.active;var oldTarget=camera.targetTexture;var rect=camera.rect;var texture=new RenderTexture(1600,900,24);var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=texture;camera.rect=new Rect(0,0,1,1);camera.Render();RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();var colors=image.GetPixels32();
                Directory.CreateDirectory(Path.GetDirectoryName(path));using(var writer=new BinaryWriter(File.Create(path)))
                {
                    int bytes=1600*900*3;writer.Write((ushort)0x4D42);writer.Write(54+bytes);writer.Write(0);writer.Write(54);writer.Write(40);writer.Write(1600);writer.Write(900);writer.Write((ushort)1);writer.Write((ushort)24);writer.Write(0);writer.Write(bytes);writer.Write(0);writer.Write(0);writer.Write(0);writer.Write(0);
                    foreach(var c in colors){writer.Write(c.b);writer.Write(c.g);writer.Write(c.r);}
                }
            }
            finally{camera.rect=rect;camera.targetTexture=oldTarget;RenderTexture.active=old;Object.Destroy(image);texture.Release();Object.Destroy(texture);}
        }
    }
}
