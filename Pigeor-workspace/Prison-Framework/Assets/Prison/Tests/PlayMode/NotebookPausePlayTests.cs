using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class NotebookPausePlayTests
    {
        private string temporary;private float originalVolume;
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)UnityEngine.Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;AudioListener.volume=originalVolume;if(temporary!=null&&Directory.Exists(temporary)){foreach(var file in Directory.GetFiles(temporary))File.Delete(file);Directory.Delete(temporary);}}
        [UnityTest]public IEnumerator PauseVolumeResumeAndReturnHomeWorkWithoutAdvancingTheRound()
        {
            originalVolume=AudioListener.volume;yield return SceneManager.LoadSceneAsync("GameMain");yield return null;var game=GameBootstrap.Instance;
            temporary=Path.Combine(Application.temporaryCachePath,"pause-test-"+Guid.NewGuid().ToString("N"));typeof(GameBootstrap).GetField("settingsStore",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(game,new SettingsStore(temporary));
            game.OpenSandbox(TestMapPath.MovementArena);float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            game.UseInput(new TestLocalInput());game.Session.Ready();game.Session.StartAttempt();yield return new WaitForFixedUpdate();
            var ui=game.GetComponent<PartyGameUI>();var menu=ui.PauseMenu;Assert.IsTrue(game.Session.TogglePause());yield return null;
            var circle=(Texture2D)typeof(NotebookPauseMenu).GetField("circle",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(menu);Assert.NotNull(circle);Assert.Greater(circle.GetPixel(128,128).a,.99f);Assert.Less(circle.GetPixel(0,0).a,.01f);
            float seconds=game.Arena.Seconds;int coins=game.Match.Player(1).Coins;var feet=game.Arena.Runner.Feet;
            menu.ToggleVolume();Assert.IsTrue(menu.VolumeOpen);menu.SetVolume(game,.37f);Assert.That(AudioListener.volume,Is.EqualTo(.37f).Within(.001f));
            yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(seconds,game.Arena.Seconds);Assert.AreEqual(coins,game.Match.Player(1).Coins);Assert.AreEqual(feet,game.Arena.Runner.Feet);Assert.AreEqual(0,Time.timeScale);
            menu.Continue(game);yield return null;Assert.AreEqual(RoundPhase.Run,game.Session.Phase);Assert.AreEqual(1,Time.timeScale);Assert.IsFalse(menu.VolumeOpen);Assert.That(new SettingsStore(temporary).Load().masterVolume,Is.EqualTo(.37f).Within(.001f));
            game.Session.TogglePause();yield return null;menu.SetVolume(game,0);Assert.AreEqual(0,AudioListener.volume);menu.ReturnToMenu(game);yield return null;
            Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);Assert.AreEqual(1,Time.timeScale);Assert.IsFalse(ui.Notebook.Help.IsOpen);Assert.IsFalse(menu.VolumeOpen);Assert.AreEqual(0,new SettingsStore(temporary).Load().masterVolume);
        }
    }
}
