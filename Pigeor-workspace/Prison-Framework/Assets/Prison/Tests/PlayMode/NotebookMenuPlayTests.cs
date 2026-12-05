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
        [UnityTest]public IEnumerator HelpTypesInRealtimeAndConfirmCompletesBeforeTurningThePage()
        {
            yield return SceneManager.LoadSceneAsync("GameMain");yield return null;
            var menu=GameBootstrap.Instance.GetComponent<PartyGameUI>().Notebook;menu.OpenHelp();var help=menu.Help;
            Assert.IsTrue(help.IsTyping);Assert.Less(help.TypingProgress,.05f);Time.timeScale=0;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.Greater(help.TypingProgress,0);Assert.Less(help.TypingProgress,1);
            int turns=GameAudio.Instance.PlayCount(SoundCue.Page);
            help.Next();Assert.AreEqual(0,help.PageIndex);Assert.IsFalse(help.IsTyping);Assert.AreEqual(1,help.TypingProgress);
            Assert.AreEqual(turns,GameAudio.Instance.PlayCount(SoundCue.Page));Assert.IsFalse(menu.TutorialCompletedThisLaunch);
            help.Next();Assert.AreEqual(1,help.PageIndex);Assert.IsTrue(help.IsTyping);Assert.Less(help.TypingProgress,.05f);
            help.Previous();Assert.AreEqual(0,help.PageIndex);Assert.IsTrue(help.IsTyping);
            help.Close();Assert.IsFalse(help.IsTyping);menu.OpenHelp();Assert.AreEqual(0,help.PageIndex);Assert.Less(help.TypingProgress,.05f);
        }
        [UnityTest]public IEnumerator TypingFinishesNaturallyAndFinalConfirmCompletesTutorialOnlyOnce()
        {
            using(var help=new NotebookHelpMenu())
            {
                int completed=0;help.Completed+=tutorial=>{Assert.IsTrue(tutorial);completed++;};help.Open(true);
                while(help.PageIndex+1<help.PageCount){help.CompleteText();help.Next();}
                Assert.AreEqual(0,completed);Assert.IsTrue(help.IsTyping);Time.timeScale=0;
                float deadline=Time.realtimeSinceStartup+20;
                while(help.IsTyping&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.IsFalse(help.IsTyping);Assert.IsTrue(help.IsOpen);Assert.AreEqual(1,help.TypingProgress);Assert.AreEqual(0,completed);
                help.Next();help.Next();Assert.IsFalse(help.IsOpen);Assert.AreEqual(1,completed);
            }
        }
    }
}
