using System;
using System.Collections.Generic;

namespace Prison.Core
{
    public interface IState
    {
        void Enter();
        void Exit();
        void Pause();
        void Resume();
    }

    // Adapted from Lustline Refactor's GameStateMachine. No Unity dependency.
    public sealed class StateStack : IDisposable
    {
        private readonly Stack<IState> states = new Stack<IState>();
        private bool changing;
        public IState Current => states.Count == 0 ? null : states.Peek();
        public int Count => states.Count;

        private void Change(Action action)
        {
            if (changing) throw new InvalidOperationException("State lifecycle callbacks cannot change the stack.");
            changing = true;
            try { action(); }
            finally { changing = false; }
        }

        public void Switch(IState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            Change(() => { while (states.Count > 0) states.Pop().Exit(); states.Push(state); state.Enter(); });
        }

        public void Push(IState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            Change(() => { Current?.Pause(); states.Push(state); state.Enter(); });
        }

        public bool Pop()
        {
            if (Count <= 1) return false;
            Change(() => { states.Pop().Exit(); Current.Resume(); });
            return true;
        }

        public void Dispose() { Change(() => { while (states.Count > 0) states.Pop().Exit(); }); }
    }
}
