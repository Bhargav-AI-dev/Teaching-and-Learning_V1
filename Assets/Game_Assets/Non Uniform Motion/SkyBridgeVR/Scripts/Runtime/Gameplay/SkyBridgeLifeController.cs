using System;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// The two recovery hearts of one level session (§10). Both start Locked. A correct concept answer earns one
    /// specific slot; a wrong one makes it Unavailable; an earned heart can be spent once. Nothing recharges: only a
    /// new level session (next level or explicit full restart) resets the slots. Changing variant does not.
    /// </summary>
    public sealed class SkyBridgeLifeController
    {
        public const int SlotCount = 2;

        readonly SkyBridgeLifeSlotState[] slots = new SkyBridgeLifeSlotState[SlotCount];

        public event Action Changed;

        /// <summary>Incremented on each new level session; stale callbacks compare against it.</summary>
        public int SessionId { get; private set; }

        public SkyBridgeLifeSlotState this[int slot] => slots[slot];

        public void NewSession()
        {
            for (int i = 0; i < SlotCount; i++) slots[i] = SkyBridgeLifeSlotState.Locked;
            SessionId++;
            Changed?.Invoke();
        }

        public int Count(SkyBridgeLifeSlotState state)
        {
            int n = 0;
            foreach (var s in slots) if (s == state) n++;
            return n;
        }

        public int EarnedCount => Count(SkyBridgeLifeSlotState.Earned);
        public bool HasEarned => EarnedCount > 0;

        public int NextLockedSlot
        {
            get
            {
                for (int i = 0; i < SlotCount; i++) if (slots[i] == SkyBridgeLifeSlotState.Locked) return i;
                return -1;
            }
        }

        /// <summary>True while a retry is still possible: an earned heart, or a locked one that can be earned.</summary>
        public bool CanRecover => HasEarned || NextLockedSlot >= 0;

        public bool TryEarn(int slot, int sessionId)
        {
            if (sessionId != SessionId || slot < 0 || slot >= SlotCount || slots[slot] != SkyBridgeLifeSlotState.Locked) return false;
            slots[slot] = SkyBridgeLifeSlotState.Earned;
            Changed?.Invoke();
            return true;
        }

        public bool MarkUnavailable(int slot, int sessionId)
        {
            if (sessionId != SessionId || slot < 0 || slot >= SlotCount || slots[slot] != SkyBridgeLifeSlotState.Locked) return false;
            slots[slot] = SkyBridgeLifeSlotState.Unavailable;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Spends exactly one earned heart (the first). False when none is earned.</summary>
        public bool TrySpend(int sessionId)
        {
            if (sessionId != SessionId) return false;
            for (int i = 0; i < SlotCount; i++)
                if (slots[i] == SkyBridgeLifeSlotState.Earned)
                {
                    slots[i] = SkyBridgeLifeSlotState.Spent;
                    Changed?.Invoke();
                    return true;
                }
            return false;
        }
    }
}
