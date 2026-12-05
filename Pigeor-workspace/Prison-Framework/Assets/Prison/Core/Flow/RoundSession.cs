using System;

namespace Prison.Core
{
    public enum RoundPhase { MainMenu, Build, Ready, Run, Result, Pause }
    public enum AttemptOutcome { Arrived, TrapHit, Fell, TimedOut }

    public readonly struct PhaseChanged
    {
        public PhaseChanged(RoundPhase phase) { Phase = phase; }
        public RoundPhase Phase { get; }
    }

    public readonly struct AttemptResult
    {
        public AttemptResult(int runner, AttemptOutcome outcome, float seconds)
        { Runner = runner; Outcome = outcome; Seconds = Math.Max(0, seconds); }
        public int Runner { get; }
        public AttemptOutcome Outcome { get; }
        public int Winner => Outcome == AttemptOutcome.Arrived ? Runner : 3 - Runner;
        public bool IsDeath => Outcome == AttemptOutcome.TrapHit || Outcome == AttemptOutcome.Fell;
        public float Seconds { get; }
    }

    // A result policy is deliberately separate from the session and its UI.
    public interface IRoundRule
    {
        bool ShouldSwapRoles(AttemptResult result);
    }

    public sealed class SandboxRoundRule : IRoundRule
    {
        public bool ShouldSwapRoles(AttemptResult result) => false;
    }

    public sealed class RoundSession : IDisposable
    {
        private sealed class PhaseState : IState
        {
            public readonly RoundPhase Id;
            public PhaseState(RoundPhase id) { Id = id; }
            public void Enter() { }
            public void Exit() { }
            public void Pause() { }
            public void Resume() { }
        }

        private readonly StateStack stack = new StateStack();
        private readonly MessageBus bus;
        private readonly IRoundRule rule;
        public int Runner { get; private set; } = 1;
        public int Trapper => 3 - Runner;
        public int Attempts { get; private set; }
        public AttemptResult? LastResult { get; private set; }
        public RoundPhase Phase => ((PhaseState)stack.Current).Id;
        public bool IsRunning => Phase == RoundPhase.Run;

        public RoundSession(MessageBus bus, IRoundRule rule)
        {
            this.bus = bus ?? throw new ArgumentNullException(nameof(bus));
            this.rule = rule ?? throw new ArgumentNullException(nameof(rule));
            stack.Switch(new PhaseState(RoundPhase.MainMenu));
        }

        private void Switch(RoundPhase phase)
        {
            stack.Switch(new PhaseState(phase));
            bus.Publish(new PhaseChanged(phase));
        }
        public bool BeginBuild()
        {
            if (Phase != RoundPhase.MainMenu && Phase != RoundPhase.Result) return false;
            Switch(RoundPhase.Build); return true;
        }
        public bool Ready()
        { if (Phase != RoundPhase.Build) return false; Switch(RoundPhase.Ready); return true; }
        public bool CancelReady()
        { if (Phase != RoundPhase.Ready) return false; Switch(RoundPhase.Build); return true; }
        public bool StartAttempt()
        {
            if (Phase != RoundPhase.Ready && Phase != RoundPhase.Result) return false;
            Attempts++; LastResult = null; Switch(RoundPhase.Run); return true;
        }
        public bool Finish(AttemptOutcome outcome, float seconds)
        {
            if (!IsRunning) return false;
            var result = new AttemptResult(Runner, outcome, seconds);
            LastResult = result;
            if (rule.ShouldSwapRoles(result)) Runner = 3 - Runner;
            Switch(RoundPhase.Result);
            bus.Publish(result); return true;
        }
        public bool TogglePause()
        {
            if (Phase == RoundPhase.Pause) { stack.Pop(); bus.Publish(new PhaseChanged(Phase)); return true; }
            if (Phase != RoundPhase.Run) return false;
            stack.Push(new PhaseState(RoundPhase.Pause)); bus.Publish(new PhaseChanged(Phase)); return true;
        }
        public bool SwapRoles()
        {
            if (Phase != RoundPhase.Build && Phase != RoundPhase.Result) return false;
            Runner = 3 - Runner; Switch(RoundPhase.Build); return true;
        }
        public void ReturnToMenu() { Switch(RoundPhase.MainMenu); }
        public void Dispose() { stack.Dispose(); }
    }
}
