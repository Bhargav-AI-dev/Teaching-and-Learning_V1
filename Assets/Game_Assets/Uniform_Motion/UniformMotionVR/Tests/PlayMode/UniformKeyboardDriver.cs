using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    /// <summary>Feeds real Input System keyboard state events, so the desktop fallback is exercised exactly as a
    /// player's keyboard would drive it.</summary>
    public sealed class UniformKeyboardDriver
    {
        readonly Keyboard keyboard;

        public UniformKeyboardDriver()
        {
            keyboard = InputSystem.AddDevice<Keyboard>("UniformMotionTestKeyboard");
            keyboard.MakeCurrent();
        }

        public void Down(Key key) { InputSystem.QueueStateEvent(keyboard, key == Key.None ? new KeyboardState() : new KeyboardState(key)); }
        public void Up() { InputSystem.QueueStateEvent(keyboard, new KeyboardState()); }

        public void Dispose() { if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard); }
    }
}