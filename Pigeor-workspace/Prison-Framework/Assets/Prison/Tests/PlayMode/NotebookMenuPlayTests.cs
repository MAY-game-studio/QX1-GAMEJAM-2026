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
                while(help.PageIndex+1<help.PageCount||help.DialogueIndex+1<help.DialogueCount){help.CompleteText();help.Next();}
                Assert.AreEqual(0,completed);Assert.IsTrue(help.IsTyping);Time.timeScale=0;
                float deadline=Time.realtimeSinceStartup+20;
                while(help.IsTyping&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.IsFalse(help.IsTyping);Assert.IsTrue(help.IsOpen);Assert.AreEqual(1,help.TypingProgress);Assert.AreEqual(0,completed);
                help.Next();help.Next();Assert.IsFalse(help.IsOpen);Assert.AreEqual(1,completed);
            }
        }
        [Test]public void IllustratedHelpContainsSevenPagesAndTheSuppliedSpeakerSequence()
        {
            var document=JsonUtility.FromJson<HelpDocument>(Resources.Load<TextAsset>("Menu/HelpPages").text);
            Assert.AreEqual(7,document.pages.Length);int segments=0;
            foreach(var page in document.pages)
            {
                var art=Resources.Load<Texture2D>(page.pageArt);Assert.NotNull(art,page.title);Assert.Greater(art.width,1000);Assert.Greater(art.height,500);
                Assert.IsNotEmpty(page.dialogue);segments+=page.dialogue.Length;
                foreach(var line in page.dialogue){Assert.That(line.speaker,Is.EqualTo("dinosaur").Or.EqualTo("pencil"));Assert.IsNotEmpty(line.text);}
            }
            Assert.AreEqual(12,segments);Assert.AreEqual("dinosaur",document.pages[0].dialogue[0].speaker);Assert.AreEqual(1,document.pages[0].dialogue.Length);
            Assert.AreEqual("pencil",document.pages[1].dialogue[0].speaker);Assert.AreEqual(1,document.pages[1].dialogue.Length);
            StringAssert.Contains("修正带",document.pages[6].dialogue[0].text);
        }
        [UnityTest]public IEnumerator SamePageDialogueAdvancesBeforeTurningAndSupportsReviewingThePreviousLine()
        {
            using(var help=new NotebookHelpMenu())
            {
                help.Open();while(help.PageIndex<2){help.CompleteText();help.Next();}
                Assert.AreEqual(3,help.DialogueCount);Assert.AreEqual(0,help.DialogueIndex);Assert.AreEqual("dinosaur",help.CurrentSpeaker);
                help.Next();Assert.AreEqual(0,help.DialogueIndex);Assert.IsFalse(help.IsTyping);
                help.Next();Assert.AreEqual(2,help.PageIndex);Assert.AreEqual(1,help.DialogueIndex);Assert.AreEqual("dinosaur",help.CurrentSpeaker);Assert.IsTrue(help.IsTyping);
                help.CompleteText();help.Next();Assert.AreEqual(2,help.PageIndex);Assert.AreEqual(2,help.DialogueIndex);Assert.AreEqual("pencil",help.CurrentSpeaker);
                help.Previous();Assert.AreEqual(1,help.DialogueIndex);Assert.AreEqual("dinosaur",help.CurrentSpeaker);
                help.CompleteText();help.Next();help.CompleteText();help.Next();Assert.AreEqual(3,help.PageIndex);Assert.AreEqual(0,help.DialogueIndex);
                help.Previous();Assert.AreEqual(2,help.PageIndex);Assert.AreEqual(2,help.DialogueIndex);Assert.AreEqual("pencil",help.CurrentSpeaker);
                yield return null;
            }
        }
    }
}
