using System.Collections;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
namespace Prison.Tests
{
    public sealed class NotebookMenuPlayTests
    {
        [UnityTearDown]public IEnumerator Cleanup(){if(GameBootstrap.Instance!=null)Object.Destroy(GameBootstrap.Instance.gameObject);Time.timeScale=1;yield return null;}
        [UnityTest]public IEnumerator FirstStartShowsTutorialThenStartsRandomMapAndOnlyShowsItOncePerLaunch()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;var game=GameBootstrap.Instance;var menu=game.GetComponent<PartyGameUI>().Notebook;
            menu.BeginStart();yield return new WaitForSecondsRealtime(NotebookMenu.TurnDuration+.1f);menu.Tick();
            Assert.IsTrue(menu.Help.IsOpen);Assert.IsTrue(menu.Help.IsTutorial);Assert.AreEqual(RoundPhase.MainMenu,game.Session.Phase);Assert.IsFalse(menu.TutorialCompletedThisLaunch);
            menu.BeginStart();Assert.IsFalse(menu.IsTurning);while(menu.Help.IsOpen)menu.Help.Next();
            float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);Assert.AreEqual(RoundPhase.Build,game.Session.Phase);Assert.IsTrue(menu.TutorialCompletedThisLaunch);Assert.AreEqual(game.SelectedMap.Name,game.CurrentMap.name);
            var previous=game.Arena;game.Session.ReturnToMenu();menu.Home();menu.BeginStart();yield return new WaitForSecondsRealtime(NotebookMenu.TurnDuration+.1f);menu.Tick();
            deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null||game.Arena==previous)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.AreNotSame(previous,game.Arena);Assert.IsFalse(menu.Help.IsOpen);Assert.AreEqual(RoundPhase.Build,game.Session.Phase);
        }
        [UnityTest]public IEnumerator CurlIsPreservedAndCancelOrManualHelpDoesNotCompleteOnboarding()
        {
            using(var menu=new NotebookMenu())
            {
                menu.OpenHelp();Assert.IsFalse(menu.Help.IsTutorial);while(menu.Help.IsOpen)menu.Help.Next();Assert.IsFalse(menu.TutorialCompletedThisLaunch);
                menu.BeginStart();Assert.IsTrue(menu.IsTurning);yield return new WaitForSecondsRealtime(.15f);float progress=menu.Progress;menu.BeginStart();Assert.GreaterOrEqual(menu.Progress,progress);
                var image=menu.RenderFold(.38f);Assert.AreEqual(1280,image.width);Assert.AreEqual(720,image.height);
                yield return new WaitForSecondsRealtime(NotebookMenu.TurnDuration);menu.Tick();Assert.IsTrue(menu.Help.IsTutorial);menu.Help.Close();Assert.IsFalse(menu.TutorialCompletedThisLaunch);
                menu.BeginStart();yield return new WaitForSecondsRealtime(NotebookMenu.TurnDuration+.1f);menu.Tick();Assert.IsTrue(menu.Help.IsTutorial);
                while(menu.Help.IsOpen)menu.Help.Next();Assert.IsTrue(menu.TutorialCompletedThisLaunch);menu.Home();Assert.IsFalse(menu.Help.IsOpen);
            }
            using(var reopened=new NotebookMenu())Assert.IsFalse(reopened.TutorialCompletedThisLaunch);
        }
    }
}
