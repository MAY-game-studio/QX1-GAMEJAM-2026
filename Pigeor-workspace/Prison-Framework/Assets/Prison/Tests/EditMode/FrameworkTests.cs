using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Prison.Core;
using Prison.Runtime;
using UnityEngine;

namespace Prison.Tests
{
    public sealed class FrameworkTests
    {
        [Test] public void Bus_OrdersByPriorityAndHonorsDisposal()
        {
            var bus = new MessageBus(); var calls = new List<int>();
            bus.Subscribe<int>(_ => calls.Add(1));
            var token = bus.Subscribe<int>(_ => calls.Add(2), 10);
            bus.Publish(0); token.Dispose(); bus.Publish(0);
            CollectionAssert.AreEqual(new[] { 2,1,1 }, calls);
        }
        [Test] public void Bus_ClearDuringDispatchStopsRemainingCallbacks()
        {
            var bus = new MessageBus(); int calls = 0;
            bus.Subscribe<int>(_ => bus.Clear(),10); bus.Subscribe<int>(_ => calls++);
            bus.Publish(0); Assert.AreEqual(0,calls);
        }
        [Test] public void Bus_UnsubscribeDuringDispatchIsSafe()
        {
            var bus = new MessageBus(); int calls = 0; IDisposable token = null;
            token = bus.Subscribe<int>(_ => { calls++; token.Dispose(); });
            bus.Publish(0); bus.Publish(0); Assert.AreEqual(1,calls);
        }
        private sealed class Probe : IState
        {
            public int Entered, Exited, Paused, Resumed;
            public void Enter() { Entered++; } public void Exit() { Exited++; }
            public void Pause() { Paused++; } public void Resume() { Resumed++; }
        }
        [Test] public void Stack_PushPopAndDisposeRespectLifecycle()
        {
            var stack = new StateStack(); var root = new Probe(); var overlay = new Probe();
            stack.Switch(root); stack.Push(overlay); Assert.AreEqual(1,root.Paused);
            Assert.IsTrue(stack.Pop()); Assert.AreEqual(1,root.Resumed); Assert.AreEqual(1,overlay.Exited);
            Assert.IsFalse(stack.Pop()); stack.Dispose(); Assert.AreEqual(1,root.Exited);
        }
        [Test] public void Session_RejectsInvalidTransitionsAndDuplicateResults()
        {
            using (var session = new RoundSession(new MessageBus(), new SandboxRoundRule()))
            {
                Assert.IsFalse(session.StartAttempt()); Assert.IsFalse(session.Finish(AttemptOutcome.Fell,1));
                Assert.IsTrue(session.BeginBuild()); Assert.IsTrue(session.Ready()); Assert.IsTrue(session.StartAttempt());
                Assert.IsTrue(session.Finish(AttemptOutcome.Arrived,2)); Assert.IsFalse(session.Finish(AttemptOutcome.Fell,3));
                Assert.AreEqual(1,session.Attempts); Assert.AreEqual(AttemptOutcome.Arrived,session.LastResult.Value.Outcome);
            }
        }
        [Test] public void Session_PauseResumesWithoutStartingAnotherAttempt()
        {
            using (var session = new RoundSession(new MessageBus(),new SandboxRoundRule()))
            {
                session.BeginBuild(); session.Ready(); session.StartAttempt(); session.TogglePause();
                Assert.IsFalse(session.Finish(AttemptOutcome.TrapHit,2)); session.TogglePause();
                Assert.IsTrue(session.IsRunning); Assert.AreEqual(1,session.Attempts);
            }
        }
        [Test] public void Session_SandboxDoesNotDeclareWinnersOrAutomaticallySwap()
        {
            using (var session = new RoundSession(new MessageBus(),new SandboxRoundRule()))
            {
                session.BeginBuild(); session.Ready(); session.StartAttempt(); session.Finish(AttemptOutcome.TrapHit,1);
                Assert.AreEqual(1,session.Runner); Assert.IsTrue(session.SwapRoles()); Assert.AreEqual(2,session.Runner);
            }
        }
        [Test] public void Session_RuleCanChooseToSwapWithoutChangingController()
        {
            using (var session = new RoundSession(new MessageBus(),new SwapRule()))
            { session.BeginBuild(); session.Ready(); session.StartAttempt(); session.Finish(AttemptOutcome.TrapHit,1); Assert.AreEqual(2,session.Runner); Assert.AreEqual(1,session.LastResult.Value.Runner); }
        }
        private sealed class SwapRule : IRoundRule { public bool ShouldSwapRoles(AttemptResult result) => result.Outcome == AttemptOutcome.TrapHit; }
        [Test] public void Settings_RoundTripAndAtomicOverwrite()
        {
            string root = Path.Combine(Path.GetTempPath(),"PrisonTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new SettingsStore(root); var settings = store.Load(); settings.masterVolume = .3f;
                store.Save(settings); settings.masterVolume = .6f; store.Save(settings);
                Assert.AreEqual(.6f,store.Load().masterVolume,.001f); Assert.IsTrue(File.Exists(Path.Combine(root,"settings.json.bak")));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root,true); }
        }
        [Test] public void Settings_CorruptFileUsesDefaultsWithoutOverwritingIt()
        {
            string root = Path.Combine(Path.GetTempPath(),"PrisonTests-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(root); File.WriteAllText(Path.Combine(root,"settings.json"),"not json");
                Assert.AreEqual(1,new SettingsStore(root).Load().masterVolume); Assert.AreEqual("not json",File.ReadAllText(Path.Combine(root,"settings.json")));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root,true); }
        }
    }
}
