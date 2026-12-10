using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Collects semantic commands from every active source once per frame and hands each to the flow, after the
    /// flow's gate (state-based: no keypad keys while crossing, no movement while typing, and so on).
    /// </summary>
    public sealed class SkyBridgeInputRouter : MonoBehaviour
    {
        [Tooltip("Components implementing ISkyBridgeInputSource.")]
        public MonoBehaviour[] sources = new MonoBehaviour[0];

        readonly List<SkyBridgeCommand> buffer = new List<SkyBridgeCommand>(8);

        public Func<SkyBridgeCommand, bool> Gate;
        public event Action<SkyBridgeCommand> Command;

        void Update()
        {
            buffer.Clear();
            foreach (var s in sources)
                if (s is ISkyBridgeInputSource src && s.isActiveAndEnabled && src.SourceActive) src.Poll(buffer);
            for (int i = 0; i < buffer.Count; i++) Dispatch(buffer[i]);
        }

        /// <summary>Delivers one command as if a device produced it (tests, on-screen proxies).</summary>
        public bool Dispatch(SkyBridgeCommand c)
        {
            if (Gate != null && !Gate(c)) return false;
            Command?.Invoke(c);
            return true;
        }
    }
}
