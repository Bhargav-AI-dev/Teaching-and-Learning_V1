using TMPro;
using UnityEngine;

namespace TeachingAndLearning.NonUniformMotionVR
{
    /// <summary>
    /// One measured span in the route's local space (+Z = lane, deck top at y = 0), built from wooden planks on two
    /// beams, with rope rails and posts whose caps glow in the level's accent. Its extent comes only from the data
    /// (xStart, length): the planks exactly fill it and the invisible deck collider exactly covers it, enabled only
    /// while Intact. A link builds plank by plank; on a collapse every piece falls, nearest the player first.
    /// </summary>
    public sealed class SkyBridgeSpanView : MonoBehaviour
    {
        public Transform deck;                       // collider only
        public BoxCollider deckCollider;
        public Transform[] planks = new Transform[0];
        public Transform beamLeft, beamRight;
        public Transform railLeft, railRight;        // ropes
        public Transform[] posts = new Transform[4]; // start L, start R, end L, end R
        public Renderer[] postCaps = new Renderer[0];  // lanterns, one per post
        [Tooltip("Translucent, softly pulsing deck shown where a missing link will go.")]
        public Renderer ghostDeck;
        public Transform[] outline = new Transform[4];   // left, right, near, far
        public TMP_Text gapLabel;
        public TMP_Text stripLabel;
        public Transform seamMarker;
        public float width = 2f;
        public float thickness = 0.2f;
        public float plankPitch = 0.3f;
        public float plankGap = 0.035f;
        public float plankThickness = 0.09f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        Renderer[] plankRenderers;
        Vector3[] restPos, restScale;
        Quaternion[] restRot;
        Transform[] pieces = new Transform[0];
        Vector3[] vel, spin;
        float[] delay;
        float fallTime, lastBuild;
        bool falling;
        Color accent = Color.cyan;

        public SkyBridgeSpanState State { get; private set; }
        public float XStart { get; private set; }
        public float Length { get; private set; }
        public int PlankCount { get; private set; }
        public bool Falling => falling;

        public void Layout(float xStart, float length, Color accentColor)
        {
            XStart = xStart;
            Length = length;
            accent = accentColor;
            falling = false;
            float zc = xStart + length * 0.5f;
            deck.localPosition = new Vector3(0f, -thickness * 0.5f, zc);
            deck.localRotation = Quaternion.identity;
            deck.localScale = new Vector3(width, thickness, length);

            if (plankRenderers == null || plankRenderers.Length != planks.Length)
            {
                plankRenderers = new Renderer[planks.Length];
                for (int i = 0; i < planks.Length; i++) plankRenderers[i] = planks[i].GetComponent<Renderer>();
                restPos = new Vector3[planks.Length];
                restScale = new Vector3[planks.Length];
                restRot = new Quaternion[planks.Length];
            }
            PlankCount = Mathf.Clamp(Mathf.CeilToInt(length / plankPitch - 0.001f), 1, planks.Length);
            float step = length / PlankCount;
            for (int i = 0; i < planks.Length; i++)
            {
                if (i >= PlankCount) { planks[i].gameObject.SetActive(false); continue; }
                float jitter = ((i * 37 + Mathf.RoundToInt(xStart * 10f)) % 7 - 3) * 0.4f;   // a hand-laid look, deterministic
                restPos[i] = new Vector3(((i * 13) % 5 - 2) * 0.012f, -plankThickness * 0.5f, xStart + (i + 0.5f) * step);
                restRot[i] = Quaternion.Euler(0f, jitter, 0f);
                restScale[i] = new Vector3(width * (0.96f + (i * 7 % 4) * 0.01f), plankThickness, step - plankGap);
                Rest(i);
                Flash(i, 0f);
            }
            Place(beamLeft, new Vector3(-(width * 0.5f - 0.18f), -plankThickness - 0.07f, zc), new Vector3(0.14f, 0.14f, length));
            Place(beamRight, new Vector3(width * 0.5f - 0.18f, -plankThickness - 0.07f, zc), new Vector3(0.14f, 0.14f, length));
            Place(railLeft, new Vector3(-(width * 0.5f - 0.06f), 0.92f, zc), new Vector3(0.035f, 0.035f, length));
            Place(railRight, new Vector3(width * 0.5f - 0.06f, 0.92f, zc), new Vector3(0.035f, 0.035f, length));
            float px = width * 0.5f - 0.06f;
            if (posts.Length >= 4)
            {
                Place(posts[0], new Vector3(-px, 0.48f, xStart + 0.06f), new Vector3(0.09f, 0.96f, 0.09f));
                Place(posts[1], new Vector3(px, 0.48f, xStart + 0.06f), new Vector3(0.09f, 0.96f, 0.09f));
                Place(posts[2], new Vector3(-px, 0.48f, xStart + length - 0.06f), new Vector3(0.09f, 0.96f, 0.09f));
                Place(posts[3], new Vector3(px, 0.48f, xStart + length - 0.06f), new Vector3(0.09f, 0.96f, 0.09f));
                // small glowing lanterns sitting on the posts (separate objects, so the post scale does not stretch them)
                for (int k = 0; k < postCaps.Length && k < posts.Length; k++)
                    if (postCaps[k] != null) Place(postCaps[k].transform, posts[k].localPosition + new Vector3(0f, 0.56f, 0f), Vector3.one * 0.13f);
            }
            if (ghostDeck != null) Place(ghostDeck.transform, new Vector3(0f, -0.05f, zc), new Vector3(width * 0.94f, 0.04f, Mathf.Max(0.05f, length - 0.1f)));

            const float bar = 0.06f;
            Place(outline[0], new Vector3(-width * 0.5f, -0.02f, zc), new Vector3(bar, bar, length));
            Place(outline[1], new Vector3(width * 0.5f, -0.02f, zc), new Vector3(bar, bar, length));
            Place(outline[2], new Vector3(0f, -0.02f, xStart), new Vector3(width, bar, bar));
            Place(outline[3], new Vector3(0f, -0.02f, xStart + length), new Vector3(width, bar, bar));
            if (gapLabel != null) gapLabel.transform.localPosition = new Vector3(0f, 0.55f, zc);
            if (seamMarker != null) seamMarker.localPosition = new Vector3(0f, 0.005f, xStart + length);
            if (stripLabel != null) { stripLabel.transform.localPosition = new Vector3(width * 0.5f + 0.55f, 0.35f, xStart + length); stripLabel.text = ""; }
            Tint();
        }

        static void Place(Transform t, Vector3 pos, Vector3 scale)
        {
            if (t == null) return;
            t.localPosition = pos;
            t.localRotation = Quaternion.identity;
            t.localScale = scale;
        }

        void Rest(int i)
        {
            planks[i].localPosition = restPos[i];
            planks[i].localRotation = restRot[i];
            planks[i].localScale = restScale[i];
        }

        void Tint()
        {
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var t in outline) Glow(t != null ? t.GetComponent<Renderer>() : null, accent, 2.2f);
            foreach (var r in postCaps) Glow(r, accent, 2.6f);
            if (gapLabel != null) gapLabel.color = accent;
        }

        void Glow(Renderer r, Color c, float strength)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColor, c);
            block.SetColor(EmissionColor, c * strength);
            r.SetPropertyBlock(block);
        }

        /// <summary>A just-landed plank glows in the accent colour and cools to plain wood (k: 1 bright … 0 wood).</summary>
        void Flash(int i, float k)
        {
            var r = plankRenderers[i];
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(EmissionColor, accent * (2.4f * k));
            r.SetPropertyBlock(block);
        }

        static void Show(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }

        public void SetState(SkyBridgeSpanState state, string label = null)
        {
            State = state;
            bool used = state != SkyBridgeSpanState.Unused;
            if (gameObject.activeSelf != used) gameObject.SetActive(used);
            if (!used) { falling = false; return; }
            bool intact = state == SkyBridgeSpanState.Intact;
            deckCollider.enabled = intact;
            if (state != SkyBridgeSpanState.Collapsed)
            {
                falling = false;
                for (int i = 0; i < PlankCount; i++) { Rest(i); Flash(i, 0f); planks[i].gameObject.SetActive(intact); }
                Show(beamLeft, intact); Show(beamRight, intact);
                Show(railLeft, intact); Show(railRight, intact);
                foreach (var p in posts) Show(p, intact);
                foreach (var c in postCaps) Show(c, intact);
                if (intact) { Place(beamLeft, beamLeft.localPosition, new Vector3(0.14f, 0.14f, Length)); Place(beamRight, beamRight.localPosition, new Vector3(0.14f, 0.14f, Length)); }
            }
            bool gap = state == SkyBridgeSpanState.Missing || state == SkyBridgeSpanState.Assembling;
            foreach (var t in outline) Show(t, gap);
            if (gapLabel != null)
            {
                Show(gapLabel, state == SkyBridgeSpanState.Missing && !string.IsNullOrEmpty(label));
                if (label != null) gapLabel.text = label;
            }
            Show(seamMarker, state != SkyBridgeSpanState.Collapsed);
            Show(ghostDeck, state == SkyBridgeSpanState.Missing);
            if (state == SkyBridgeSpanState.Collapsed && stripLabel != null) stripLabel.text = "";
            if (state == SkyBridgeSpanState.Assembling) lastBuild = -1f;
        }

        // ------------------------------------------------------------------ building

        /// <summary>Seconds a full build takes with these timings.</summary>
        public float BuildDuration(float interval, float drop) => (PlankCount - 1) * interval + drop + 0.05f;

        /// <summary>
        /// Plank i starts dropping at i × interval from just above the deck with a little twist, lands with a small
        /// overshoot and a glow. The beams grow along under the planks. Returns how many planks landed since the last
        /// call (and where the last one landed, route-local) and whether the build is finished.
        /// </summary>
        public int TickBuild(float elapsed, float interval, float drop, out bool done, out Vector3 landedAt)
        {
            int landed = 0;
            landedAt = Vector3.zero;
            for (int i = 0; i < PlankCount; i++)
            {
                float start = i * interval;
                float u = (elapsed - start) / drop;
                var p = planks[i];
                bool on = u > 0f;
                if (p.gameObject.activeSelf != on) p.gameObject.SetActive(on);
                if (!on) continue;
                float k = Mathf.Clamp01(u);
                float e = EaseOutBack(k);
                float side = i % 2 == 0 ? 1f : -1f;
                p.localPosition = restPos[i] + Vector3.up * (0.75f * (1f - e));
                p.localRotation = restRot[i] * Quaternion.Euler(0f, 28f * side * (1f - k), 12f * side * (1f - k));
                p.localScale = Vector3.Scale(restScale[i], new Vector3(Mathf.Lerp(0.55f, 1f, k), 1f, Mathf.Lerp(0.55f, 1f, k)));
                float since = elapsed - start - drop;
                Flash(i, since < 0f ? 1f : Mathf.Clamp01(1f - since / 0.35f));
                float landTime = start + drop;
                if (lastBuild < landTime && elapsed >= landTime) { landed++; landedAt = restPos[i]; }
            }
            float total = BuildDuration(interval, drop);
            float frac = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, total - drop));
            float len = Mathf.Max(0.01f, Length * frac);
            GrowBeam(beamLeft, len);
            GrowBeam(beamRight, len);
            lastBuild = elapsed;
            done = elapsed >= total;
            return landed;
        }

        void GrowBeam(Transform b, float len)
        {
            if (b == null) return;
            Show(b, true);
            b.localScale = new Vector3(0.14f, 0.14f, len);
            b.localPosition = new Vector3(b.localPosition.x, b.localPosition.y, XStart + len * 0.5f);
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float m = x - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }

        // ------------------------------------------------------------------ falling

        /// <summary>Every visible piece (planks, beams, ropes, posts) breaks loose; pieces nearest originX go first.</summary>
        public void BeginFall(System.Random r, float originX, float baseDelay)
        {
            int n = PlankCount + 4 + posts.Length + postCaps.Length;
            if (pieces.Length != n) { pieces = new Transform[n]; vel = new Vector3[n]; spin = new Vector3[n]; delay = new float[n]; }
            int k = 0;
            for (int i = 0; i < PlankCount; i++) pieces[k++] = planks[i];
            pieces[k++] = beamLeft; pieces[k++] = beamRight; pieces[k++] = railLeft; pieces[k++] = railRight;
            foreach (var p in posts) pieces[k++] = p;
            foreach (var c in postCaps) pieces[k++] = c != null ? c.transform : null;
            for (int i = 0; i < pieces.Length; i++)
            {
                var t = pieces[i];
                if (t == null || !t.gameObject.activeSelf) { pieces[i] = null; continue; }
                float dz = Mathf.Abs(t.localPosition.z - originX);
                delay[i] = baseDelay + dz * 0.03f + (float)r.NextDouble() * 0.12f;
                vel[i] = new Vector3(Rand(r, -0.9f, 0.9f), Rand(r, -0.4f, 1.1f), Rand(r, -0.5f, 0.5f));
                spin[i] = new Vector3(Rand(r, -220f, 220f), Rand(r, -90f, 90f), Rand(r, -220f, 220f));
            }
            fallTime = 0f;
            falling = true;
        }

        static float Rand(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        public void TickFall(float dt, System.Random r)
        {
            if (!falling || dt <= 0f) return;
            fallTime += dt;
            for (int i = 0; i < pieces.Length; i++)
            {
                var t = pieces[i];
                if (t == null || !t.gameObject.activeSelf) continue;
                if (fallTime < delay[i])
                {
                    // creaking: a small shudder before it gives way
                    float s = (delay[i] - fallTime) < 0.25f ? 0.02f : 0.006f;
                    t.localPosition += new Vector3(Rand(r, -s, s), Rand(r, -s, s), 0f);
                    continue;
                }
                vel[i].y -= 9.81f * dt;
                t.localPosition += vel[i] * dt;
                t.Rotate(spin[i] * dt, Space.Self);
                if (t.localPosition.y < -120f) t.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (State != SkyBridgeSpanState.Missing || ghostDeck == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            float a = 0.16f + 0.1f * Mathf.Sin(Time.time * 2.4f + XStart);
            ghostDeck.GetPropertyBlock(block);
            block.SetColor(BaseColor, new Color(accent.r, accent.g, accent.b, a));
            block.SetColor(EmissionColor, accent * (0.6f + 0.4f * a));
            ghostDeck.SetPropertyBlock(block);
        }

        public void ShowStrip(string text)
        {
            if (stripLabel != null) stripLabel.text = text;
        }
    }
}
