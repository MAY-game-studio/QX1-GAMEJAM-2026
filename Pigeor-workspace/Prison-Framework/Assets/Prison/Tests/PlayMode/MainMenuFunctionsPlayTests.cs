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
    public sealed class MainMenuFunctionsPlayTests
    {
        private GameBootstrap game;private NotebookMenu menu;private string directory;private float originalVolume;
        [UnitySetUp]public IEnumerator Setup()
        {
            originalVolume=AudioListener.volume;yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;menu=game.GetComponent<PartyGameUI>().Notebook;
            directory=Path.Combine(Application.temporaryCachePath,"MainMenuTest-"+Guid.NewGuid().ToString("N"));typeof(GameBootstrap).GetField("settingsStore",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,new SettingsStore(directory));yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(game!=null)UnityEngine.Object.Destroy(game.gameObject);yield return null;AudioListener.volume=originalVolume;if(Directory.Exists(directory))Directory.Delete(directory,true);}
        [UnityTest]public IEnumerator CreditsUseTheSuppliedOrderRolesAndPortraits()
        {
            menu.OpenCredits();var document=menu.Credits;var names=new[]{"阿管","冥空","泡泡大大","水濑濑","鸽者"};var roles=new[]{"策划","美术","美术","音乐","程序"};
            Assert.AreEqual(5,document.entries.Length);Assert.IsTrue(string.IsNullOrEmpty(document.note));
            for(int i=0;i<names.Length;i++)
            {
                var entry=document.entries[i];Assert.AreEqual(names[i],entry.name);Assert.AreEqual(roles[i],entry.role);
                var portrait=Resources.Load<Texture2D>(entry.avatar);Assert.NotNull(portrait,entry.name);Assert.Greater(portrait.width,300);Assert.Greater(portrait.height,300);
            }
            menu.Back();Assert.IsNull(menu.OpenPanel);Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);yield return null;
        }
        [UnityTest]public IEnumerator SettingsApplyToSeparateAudioChannelsAndPersistOnBack()
        {
            menu.OpenSettings();Assert.AreEqual("设置",menu.OpenPanel);menu.SetMasterVolume(.6f);menu.SetMusicVolume(.15f);menu.SetEffectsVolume(.7f);yield return null;
            Assert.That(AudioListener.volume,Is.EqualTo(.6f).Within(.001f));Assert.That(GameAudio.Instance.Music.volume,Is.EqualTo(.15f).Within(.001f));
            menu.SetMuted(true);Assert.AreEqual(0,AudioListener.volume);Assert.That(game.Settings.masterVolume,Is.EqualTo(.6f).Within(.001f));menu.Back();Assert.IsNull(menu.OpenPanel);
            var saved=new SettingsStore(directory).Load();Assert.IsTrue(saved.muted);Assert.That(saved.musicVolume,Is.EqualTo(.15f).Within(.001f));Assert.That(saved.effectsVolume,Is.EqualTo(.7f).Within(.001f));
            menu.OpenSettings();menu.RestoreAudioDefaults();menu.Back();saved=new SettingsStore(directory).Load();Assert.IsFalse(saved.muted);Assert.AreEqual(1,saved.masterVolume);Assert.That(saved.musicVolume,Is.EqualTo(.28f).Within(.001f));
        }
        [UnityTest]public IEnumerator KeyboardSelectionOpensSettingsCreditsAndCancelSafeQuit()
        {
            menu.Select(HomeAction.Settings);menu.ActivateSelected();Assert.AreEqual("设置",menu.OpenPanel);float initial=game.Settings.masterVolume;menu.Navigate(Vector2.left);Assert.That(game.Settings.masterVolume,Is.EqualTo(initial-.05f).Within(.001f));menu.Navigate(Vector2.down);Assert.AreEqual(1,menu.SelectedSetting);menu.ActivateSelected();Assert.IsNull(menu.OpenPanel);
            menu.Select(HomeAction.Credits);menu.ActivateSelected();Assert.AreEqual("制作人员",menu.OpenPanel);Assert.Greater(menu.Credits.entries.Length,0);menu.ActivateSelected();Assert.IsNull(menu.OpenPanel);
            int exits=0;using(var standalone=new NotebookMenu(()=>exits++)){standalone.Bind(game);standalone.OpenQuit();standalone.ActivateSelected();Assert.AreEqual(0,exits);Assert.IsNull(standalone.OpenPanel);standalone.OpenQuit();standalone.Navigate(Vector2.left);standalone.ActivateSelected();Assert.AreEqual(1,exits);Assert.IsTrue(standalone.QuitAccepted);}
            Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);yield return null;
        }
        [UnityTest]public IEnumerator ManualHelpAndBackDoNotStartGameOrSkipFirstLaunchTutorial()
        {
            menu.OpenHelp();Assert.IsTrue(menu.Help.IsOpen);menu.Back();Assert.IsNull(menu.OpenPanel);Assert.IsFalse(menu.TutorialCompletedThisLaunch);Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);
            menu.BeginStart();yield return new WaitForSecondsRealtime(NotebookMenu.TurnDuration+.1f);menu.Tick();Assert.IsTrue(menu.Help.IsTutorial);menu.Back();Assert.IsFalse(menu.TutorialCompletedThisLaunch);Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);
        }
    }
}
