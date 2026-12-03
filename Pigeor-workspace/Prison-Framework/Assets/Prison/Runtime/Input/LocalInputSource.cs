using System;
using UnityEngine;
namespace Prison.Runtime
{
    public interface ILocalInputSource
    {
        float Move { get; }
        bool FastFall { get; }
        bool JumpHeld { get; }
        bool CrouchHeld { get; }
        bool ConsumeJump();
        bool ManualPressed { get; }
        bool RotatePressed { get; }
        bool PausePressed { get; }
        void Sample();
        void Clear();
    }
    public sealed class KeyboardInputSource : ILocalInputSource
    {
        private readonly Func<int> runner;
        private bool jump;
        public float Move { get; private set; }
        public bool FastFall => false;
        public bool JumpHeld { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool ManualPressed { get; private set; }
        public bool RotatePressed { get; private set; }
        public bool PausePressed { get; private set; }
        public KeyboardInputSource(Func<int> runner = null) { this.runner = runner ?? (() => 1); }
        public static KeyCode JumpKey(int player) => player == 1 ? KeyCode.W : KeyCode.UpArrow;
        public static KeyCode CrouchKey(int player) => player == 1 ? KeyCode.S : KeyCode.DownArrow;
        public static KeyCode ConfirmKey(int player) => player == 1 ? KeyCode.J : KeyCode.Space;
        public void Sample()
        {
            bool first = runner() == 1;
            Move = (UnityEngine.Input.GetKey(first ? KeyCode.D : KeyCode.RightArrow) ? 1 : 0) -
                   (UnityEngine.Input.GetKey(first ? KeyCode.A : KeyCode.LeftArrow) ? 1 : 0);
            JumpHeld = UnityEngine.Input.GetKey(JumpKey(first ? 1 : 2));
            CrouchHeld = UnityEngine.Input.GetKey(CrouchKey(first ? 1 : 2));
            jump |= UnityEngine.Input.GetKeyDown(JumpKey(first ? 1 : 2));
            ManualPressed = UnityEngine.Input.GetKeyDown(ConfirmKey(first ? 2 : 1));
            RotatePressed=false;
            PausePressed = UnityEngine.Input.GetKeyDown(KeyCode.Escape);
        }
        public bool ConsumeJump() { bool value = jump; jump = false; return value; }
        public void Clear() { jump = false; Move = 0; JumpHeld = CrouchHeld = ManualPressed = RotatePressed = PausePressed = false; }
    }
}
