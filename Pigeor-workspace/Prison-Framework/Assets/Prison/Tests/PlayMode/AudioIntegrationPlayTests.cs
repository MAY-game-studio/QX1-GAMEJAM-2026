using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Prison.Tests
{
    public sealed class AudioIntegrationPlayTests
    {
        private GameBootstrap game;private TestLocalInput input;private float originalVolume;
        [UnitySetUp]public IEnumerator Setup()
        {
            originalVolume=AudioListener.volume;yield return SceneManager.LoadSceneAsync("GameMain");yield return null;game=GameBootstrap.Instance;input=new TestLocalInput();game.UseInput(input);yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){if(game!=null)UnityEngine.Object.Destroy(game.gameObject);Time.timeScale=1;yield return null;AudioListener.volume=originalVolume;}
        private IEnumerator Arena()
        {
            game.OpenSandbox(TestMapPath.MovementArena);float deadline=Time.realtimeSinceStartup+10;while((game.Scenes.IsLoading||game.Arena==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.NotNull(game.Arena);foreach(int p in new[]{1,2})typeof(PartyPlayer).GetProperty("Coins").GetSetMethod(true).Invoke(game.Match.Player(p),new object[]{100});yield return null;
        }
        private void Run(){game.ConfirmBuild(1);game.ConfirmBuild(2);}
        private TrapDefinition Trap<T>()where T:TrapActor=>game.Catalog.definitions.First(d=>d.prefab is T);
        [UnityTest]public IEnumerator AllClipsAndLoopingStereoBgmSurviveSceneChangesAndRespectVolume()
        {
            var audio=GameAudio.Instance;Assert.NotNull(audio);foreach(SoundCue cue in Enum.GetValues(typeof(SoundCue)))Assert.IsTrue(audio.HasClip(cue),cue.ToString());
            Assert.IsTrue(audio.Music.loop);Assert.AreEqual("01_bgm",audio.Music.clip.name);Assert.That(audio.Music.clip.length,Is.EqualTo(30).Within(.01f));Assert.AreEqual(2,audio.Music.clip.channels);Assert.AreEqual(3,audio.GetComponentsInChildren<AudioSource>().Length);
            yield return Arena();Assert.AreSame(audio,GameAudio.Instance);Assert.AreEqual(1,UnityEngine.Object.FindObjectsOfType<GameAudio>().Length);Assert.AreEqual(1,UnityEngine.Object.FindObjectsOfType<AudioListener>().Count(a=>a.enabled));
            game.Settings.masterVolume=0;game.ApplySettings();Assert.AreEqual(0,AudioListener.volume);game.Settings.masterVolume=.42f;game.ApplySettings();Assert.That(AudioListener.volume,Is.EqualTo(.42f).Within(.001f));
        }
        [UnityTest]public IEnumerator BuildActionsCountdownAndStartPlayTheirMappedSounds()
        {
            yield return Arena();var audio=GameAudio.Instance;var pencil=Trap<PencilTrap>();
            Assert.IsTrue(game.PlaceTrap(pencil,new Vector2(16,16),Vector2.up,out var reason),reason);Assert.AreEqual(1,audio.PlayCount(SoundCue.Place));
            Assert.IsFalse(game.PlaceTrap(pencil,new Vector2(16,16),Vector2.up,out _));Assert.AreEqual(1,audio.PlayCount(SoundCue.Invalid));
            Assert.IsTrue(game.TryBuyTape(out _));var trap=game.Arena.Traps.Actors[0];Assert.IsTrue(game.TryEraseTrap(trap.ControlPoint,out _));Assert.AreEqual(1,audio.PlayCount(SoundCue.Roller));
            game.BuildTurn.Tick(55.1f);yield return new WaitForSecondsRealtime(.08f);Assert.AreEqual(1,audio.PlayCount(SoundCue.Tick));game.BuildTurn.Tick(1);yield return new WaitForSecondsRealtime(.08f);Assert.AreEqual(2,audio.PlayCount(SoundCue.Tick));
            Run();Assert.AreEqual(1,audio.PlayCount(SoundCue.Go));game.Session.TogglePause();yield return null;game.Session.TogglePause();Assert.AreEqual(1,audio.PlayCount(SoundCue.Go),"Resuming is not another round start.");
        }
        [UnityTest]public IEnumerator MovementCaptureAndDeathEmitSoundsOnceBeforeVictory()
        {
            yield return Arena();Run();var audio=GameAudio.Instance;input.Move=1;for(int i=0;i<15;i++)yield return new WaitForFixedUpdate();Assert.Greater(audio.PlayCount(SoundCue.Step1)+audio.PlayCount(SoundCue.Step2)+audio.PlayCount(SoundCue.Step3),0);
            input.JumpPressed=input.JumpHeld=true;for(int i=0;i<3;i++)yield return new WaitForFixedUpdate();Assert.AreEqual(1,audio.PlayCount(SoundCue.Jump));input.Clear();
            Assert.IsTrue(game.Arena.Runner.Capture(.15f));Assert.IsFalse(game.Arena.Runner.Capture(1));Assert.AreEqual(1,audio.PlayCount(SoundCue.Catch));for(int i=0;i<12;i++)yield return new WaitForFixedUpdate();Assert.AreEqual(1,audio.PlayCount(SoundCue.Pop));
            var motor=game.Arena.Runner;motor.ResetRunner(game.Arena.SpawnPoint+Vector2.up*3);int lands=audio.PlayCount(SoundCue.Land);for(int i=0;i<45;i++)yield return new WaitForFixedUpdate();Assert.Greater(audio.PlayCount(SoundCue.Land),lands);
            game.Arena.End(AttemptOutcome.TrapHit);game.Arena.End(AttemptOutcome.TrapHit);Assert.AreEqual(1,audio.PlayCount(SoundCue.Hit));Assert.AreEqual(0,audio.PlayCount(SoundCue.Win));yield return new WaitForSecondsRealtime(game.Config.deathPresentationDuration+.1f);Assert.AreEqual(1,audio.PlayCount(SoundCue.Win));
        }
        [UnityTest]public IEnumerator ManualMechanismsAndAutomaticShotsEmitTheirOwnSounds()
        {
            yield return Arena();var soda=Trap<SodaBottleTrap>();Assert.IsTrue(game.PlaceTrap(soda,new Vector2(40,30),Vector2.right,out var reason),reason);var actor=(SodaBottleTrap)game.Arena.Traps.Actors[0];Run();Assert.IsTrue(actor.Activate());Assert.IsFalse(actor.Activate());Assert.AreEqual(1,GameAudio.Instance.PlayCount(SoundCue.Trigger));yield return new WaitForSeconds(.2f);Assert.Greater(GameAudio.Instance.PlayCount(SoundCue.Shoot),0);
        }
        [UnityTest]public IEnumerator HelpDialogueAndPageSoundsAreLimitedInsteadOfRepeatingOnRepaint()
        {
            var menu=game.GetComponent<PartyGameUI>().Notebook;var audio=GameAudio.Instance;menu.OpenHelp();
            yield return new WaitForSecondsRealtime(.32f);Assert.IsTrue(menu.Help.IsTyping);Assert.That(audio.PlayCount(SoundCue.Dialog),Is.InRange(1,5));
            int pages=audio.PlayCount(SoundCue.Page),beeps=audio.PlayCount(SoundCue.Dialog);menu.Help.Next();
            Assert.AreEqual(pages,audio.PlayCount(SoundCue.Page));yield return new WaitForSecondsRealtime(.22f);
            Assert.AreEqual(beeps,audio.PlayCount(SoundCue.Dialog),"Completing the text stops further typing sounds.");
            menu.Help.Next();Assert.AreEqual(pages+1,audio.PlayCount(SoundCue.Page));yield return new WaitForSecondsRealtime(.25f);
            Assert.Greater(audio.PlayCount(SoundCue.Dialog),beeps);Assert.LessOrEqual(audio.PlayCount(SoundCue.Dialog),beeps+5);
            menu.Help.Close();beeps=audio.PlayCount(SoundCue.Dialog);yield return new WaitForSecondsRealtime(.22f);Assert.AreEqual(beeps,audio.PlayCount(SoundCue.Dialog));
        }
    }
}
