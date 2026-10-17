using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TeachingAndLearning.VelocityVR.Tests
{
    /// <summary>Turns autopilot commands into real Input System keyboard state events, so the desktop fallback
    /// component (VelocityDesktopTrainControlInput) is exercised exactly as a player's keyboard would.</summary>
    public sealed class VelocityKeyboardDriver
    {
        readonly Keyboard keyboard;
        readonly List<Key> keys = new List<Key>(8);

        public VelocityKeyboardDriver()
        {
            keyboard = InputSystem.AddDevice<Keyboard>("VelocityTestKeyboard");
            keyboard.MakeCurrent();
        }

        public void Apply(VelocityCommand c)
        {
            keys.Clear();
            if (c.throttle > 0.5f) keys.Add(Key.UpArrow);
            else if (c.throttle < -0.5f) keys.Add(Key.DownArrow);
            if (c.selectA) keys.Add(Key.LeftArrow);
            if (c.selectB) keys.Add(Key.RightArrow);
            if (c.reverse) keys.Add(Key.R);
            if (c.confirm) keys.Add(Key.Enter);
            if (c.emergencyBrake) keys.Add(Key.Space);
            if (c.pause) keys.Add(Key.Escape);
            if (c.walkForward) keys.Add(Key.W);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
        }

        public void Dispose()
        {
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        }
    }
}