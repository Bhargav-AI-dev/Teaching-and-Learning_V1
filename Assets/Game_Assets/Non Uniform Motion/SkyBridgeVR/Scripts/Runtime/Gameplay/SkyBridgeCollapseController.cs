using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// Collapses every measured span together (intact, repaired and assembling ones). Colliders go off at once; after
    /// the crack the planks, beams, ropes and posts break loose, nearest the player first, and wooden splinters burst
    /// from under the player's feet. The start and goal islands and the scenery are left alone.
    /// </summary>
    public sealed class SkyBridgeCollapseController : MonoBehaviour
    {
        public SkyBridgeSpanPool pool;
        public SkyBridgeFragmentPool fragments;
        public Transform laneOrigin;

        readonly System.Random random = new System.Random(17);
        float splinterAt = -1f, time;
        double originX;

        public bool Collapsing { get; private set; }

        /// <param name="playerX">Where the player stands on the lane (the break starts there).</param>
        /// <param name="crackSeconds">The creaking pause before anything falls.</param>
        public void Begin(double playerX, float crackSeconds)
        {
            fragments.Clear();
            Collapsing = true;
            originX = playerX;
            time = 0f;
            splinterAt = crackSeconds;
            for (int i = 0; i < pool.Count; i++)
            {
                var s = pool[i];
                if (s != null && s.State != SkyBridgeSpanState.Unused && s.deckCollider != null) s.deckCollider.enabled = false;
            }
            for (int i = 0; i < pool.Count; i++)
            {
                var s = pool[i];
                if (s.State == SkyBridgeSpanState.Unused) continue;
                if (s.State == SkyBridgeSpanState.Intact || s.State == SkyBridgeSpanState.Assembling) s.BeginFall(random, (float)playerX, crackSeconds);
                s.SetState(SkyBridgeSpanState.Collapsed);
            }
        }

        float Rand(float a, float b) => a + (float)random.NextDouble() * (b - a);

        public void Tick(float dt)
        {
            if (!Collapsing) return;
            time += dt;
            if (splinterAt >= 0f && time >= splinterAt)
            {
                splinterAt = -1f;
                for (int k = 0; k < fragments.Capacity; k++)
                {
                    var p = laneOrigin.TransformPoint(new Vector3(Rand(-0.9f, 0.9f), -0.05f, (float)originX + Rand(-1.2f, 1.2f)));
                    var size = new Vector3(Rand(0.03f, 0.08f), Rand(0.02f, 0.05f), Rand(0.15f, 0.45f));
                    var v = new Vector3(Rand(-2f, 2f), Rand(0.5f, 3.2f), Rand(-1.5f, 1.5f));
                    fragments.Spawn(p, size, v, new Vector3(Rand(-400f, 400f), Rand(-300f, 300f), Rand(-400f, 400f)));
                }
            }
            for (int i = 0; i < pool.Count; i++) pool[i].TickFall(dt, random);
            fragments.Tick(dt);
        }

        public void ResetAll()
        {
            fragments.Clear();
            Collapsing = false;
            splinterAt = -1f;
        }
    }
}
