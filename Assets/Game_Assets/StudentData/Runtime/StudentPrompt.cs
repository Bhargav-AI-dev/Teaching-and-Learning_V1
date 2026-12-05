using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeachingAndLearning.StudentData
{
    /// "WHO IS PLAYING?" for any module scene. A module calls WhenChosen before it starts its session:
    ///  - someone (or a guest) was already picked this run: the callback runs at once, nothing is shown;
    ///  - there is no roster: the callback runs at once with a guest (null), and the next scene asks again;
    ///  - otherwise a panel opens in front of the player and the callback runs when a name is picked.
    /// The panel brings its own input, so it works in every scene whatever the module's own UI uses: the trigger on
    /// either Quest controller (with a visible ray), a mouse click, or keys 1-8 and 0 for a guest.
    public static class StudentPrompt
    {
        public const int MaxShown = 8;

        static StudentPromptView view;

        /// True while the panel is waiting for a choice.
        public static bool IsOpen => view != null;

        /// The panel, for tests (null when closed).
        public static StudentPromptView View => view;

        public static void WhenChosen(Action<RosterEntry> then)
        {
            if (then == null) throw new ArgumentNullException(nameof(then));
            if (CurrentStudent.Chosen) { then(CurrentStudent.Student); return; }
            List<RosterEntry> roster;
            try { roster = StudentDataStore.Available ? StudentDataStore.Roster() : new List<RosterEntry>(); }
            catch (Exception e) { Debug.LogWarning("[StudentData] roster not read: " + e.Message); roster = new List<RosterEntry>(); }
            if (roster.Count == 0) { then(null); return; }
            if (view != null) UnityEngine.Object.DestroyImmediate(view.gameObject);
            view = StudentPromptView.Create(roster, who =>
            {
                CurrentStudent.Set(who);
                then(CurrentStudent.Student);
            });
        }

        internal static void Closed(StudentPromptView v) { if (view == v) view = null; }
    }

    /// The world-space panel: quads with box colliders and TextMeshPro labels, placed 1.4 m in front of the camera.
    public sealed class StudentPromptView : MonoBehaviour
    {
        const float Distance = 1.4f, Width = 1.0f, Height = 0.78f, ButtonW = 0.44f, ButtonH = 0.075f, RayLength = 6f;
        static readonly Color Back = new Color(0.03f, 0.13f, 0.32f, 1f), Accent = new Color(0.2f, 0.85f, 1f),
            Normal = new Color(0.16f, 0.45f, 0.85f), Hover = new Color(0.98f, 0.74f, 0.12f), GuestColor = new Color(0.3f, 0.36f, 0.48f);

        sealed class Choice { public RosterEntry who; public Collider collider; public Renderer back; public Color color; }

        readonly List<Choice> choices = new List<Choice>();
        readonly List<RosterEntry> shown = new List<RosterEntry>();
        Action<RosterEntry> picked;
        bool done;
        Hand left, right;
        Material material, frontMaterial, backdropMaterial;
        /// <summary>A plain dark room around the head while the panel is open: the scene shows only once someone is chosen.</summary>
        GameObject backdrop;
        static readonly Color BackdropColor = new Color(0.02f, 0.05f, 0.12f, 1f);

        public IReadOnlyList<RosterEntry> Shown => shown;

        internal static StudentPromptView Create(IList<RosterEntry> roster, Action<RosterEntry> onPicked)
        {
            var go = new GameObject("[Student Prompt]");
            var v = go.AddComponent<StudentPromptView>();
            v.picked = onPicked;
            for (int i = 0; i < roster.Count && i < StudentPrompt.MaxShown; i++) v.shown.Add(roster[i]);
            v.Build(roster.Count);
            v.PlaceInFrontOf(PlayerCamera());
            Debug.Log("[StudentData] who is playing? " + v.shown.Count + " names shown");
            return v;
        }

        /// Picks shown[index], or a guest when index is -1. Used by the inputs and by tests.
        public void Choose(int index)
        {
            if (done) return;
            if (index < -1 || index >= shown.Count) return;
            done = true;
            var who = index < 0 ? null : shown[index];
            Debug.Log("[StudentData] playing as " + (who == null ? "guest" : who.id));
            StudentPrompt.Closed(this);
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
            picked?.Invoke(who);
        }

        void OnDestroy()
        {
            StudentPrompt.Closed(this);
            left?.Dispose(); right?.Dispose();
            headPos?.Dispose(); headRot?.Dispose();
            if (backdrop != null) { if (Application.isPlaying) Destroy(backdrop); else DestroyImmediate(backdrop); }
            foreach (var m in new[] { material, frontMaterial, backdropMaterial })
                if (m != null) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
        }

        static Camera PlayerCamera()
        {
            var c = Camera.main;
            if (c != null && c.isActiveAndEnabled) return c;
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (cam.isActiveAndEnabled && cam.targetTexture == null) return cam;
            return null;
        }

        void PlaceInFrontOf(Camera cam)
        {
            if (cam == null) { transform.position = new Vector3(0f, 1.5f, Distance); return; }
            var t = cam.transform;
            var flat = Vector3.ProjectOnPlane(t.forward, Vector3.up);
            if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
            flat.Normalize();
            transform.SetPositionAndRotation(t.position + flat * Distance, Quaternion.LookRotation(flat, Vector3.up));
        }

        // ---- building -----------------------------------------------------------------------------------------

        /// <summary>The panel is drawn over everything (no depth test), in fixed layers: back, then buttons, then text. A
        /// console or wall closer than the panel would otherwise hide part of it.</summary>
        const int BackdropQueue = 3990, BackQueue = 4000, FrontQueue = 4001, TextQueue = 4002;
        /// <summary>Transparent objects sort by sorting order before render queue, so world-space canvases (often given
        /// an order of their own) would still draw over the panel: these orders are the highest any scene uses.</summary>
        const int BackdropOrder = 32000, BackOrder = 32001, FrontOrder = 32002, TextOrder = 32003;

        /// <summary>A large sphere around the head, drawn over the scene but under the panel (the overlay shader draws both faces).</summary>
        void BuildBackdrop()
        {
            backdropMaterial = OnTop(FindShader(), BackdropQueue);
            backdrop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            backdrop.name = "[Student Prompt Backdrop]";
            DestroyImmediate(backdrop.GetComponent<Collider>());
            backdrop.transform.localScale = Vector3.one * 20f;
            var r = backdrop.GetComponent<Renderer>();
            r.sharedMaterial = backdropMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingOrder = BackdropOrder;
            Tint(r, BackdropColor);
            var cam = PlayerCamera();
            if (cam != null) backdrop.transform.position = cam.transform.position;
        }

        void LateUpdate()
        {
            var cam = PlayerCamera();
            if (backdrop != null && cam != null) backdrop.transform.position = cam.transform.position;
        }

        static Material OnTop(Shader shader, int queue)
        {
            return new Material(shader) { renderQueue = queue };
        }

        void Build(int total)
        {
            BuildBackdrop();
            material = OnTop(FindShader(), BackQueue);
            frontMaterial = OnTop(FindShader(), FrontQueue);
            Quad("Back", Vector3.zero, new Vector2(Width, Height), Back, 0f, false);
            Quad("Accent", new Vector3(0f, Height / 2f - 0.03f, 0f), new Vector2(Width - 0.06f, 0.012f), Accent, 0.002f, false);
            Label("Title", "WHO IS PLAYING?", new Vector3(0f, 0.30f, 0f), new Vector2(0.9f, 0.08f), 0.55f, Accent);
            Label("Hint", total > StudentPrompt.MaxShown ? "Showing the first " + StudentPrompt.MaxShown + " names of the class list."
                : "Choose your name so the lesson is made for you.", new Vector3(0f, 0.235f, 0f), new Vector2(0.9f, 0.04f), 0.26f, new Color(0.8f, 0.88f, 1f));
            for (int i = 0; i < shown.Count; i++)
            {
                int col = i / 4, row = i % 4;
                float x = shown.Count <= 4 ? 0f : -0.235f + col * 0.47f;
                var pos = new Vector3(x, 0.15f - row * 0.095f, 0f);
                AddButton("Student_" + shown[i].id, (i + 1) + ".  " + shown[i].DisplayName, pos, new Vector2(ButtonW, ButtonH), Normal, shown[i]);
            }
            AddButton("Guest", "0.  PLAY AS GUEST (nothing is saved)", new Vector3(0f, -0.3f, 0f), new Vector2(0.6f, 0.07f), GuestColor, null);
        }

        static Shader FindShader()
        {
            // the overlay shader (no depth test) lets the panel show through nearer scenery; the others are fallbacks
            var overlay = Resources.Load<Shader>("StudentPromptOverlay");
            if (overlay != null && overlay.isSupported) return overlay;
            foreach (var n in new[] { "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default" })
            {
                var s = Shader.Find(n);
                if (s != null) return s;
            }
            return Shader.Find("Hidden/InternalErrorShader");
        }

        Renderer Quad(string name, Vector3 pos, Vector2 size, Color color, float lift, bool collider)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            // removed at once: a Destroy() would only happen at the end of the frame, and the button would keep the dead collider
            DestroyImmediate(q.GetComponent<Collider>());
            if (collider) q.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.02f);
            q.transform.SetParent(transform, false);
            q.transform.localPosition = pos + new Vector3(0f, 0f, -lift);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = lift > 0f ? frontMaterial : material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sortingOrder = lift > 0f ? FrontOrder : BackOrder;
            Tint(r, color);
            return r;
        }

        void Label(string name, string text, Vector3 pos, Vector2 size, float fontSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos + new Vector3(0f, 0f, -0.01f);
            var t = go.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = size;
            t.text = text;
            t.fontSize = fontSize;
            t.enableAutoSizing = true; t.fontSizeMin = fontSize * 0.4f; t.fontSizeMax = fontSize;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var fm = t.fontMaterial;   // this label's own copy, drawn over everything like the panel
            var overlay = Shader.Find("TextMeshPro/Mobile/Distance Field Overlay") ?? Shader.Find("TextMeshPro/Distance Field Overlay");
            if (overlay != null) fm.shader = overlay;
            fm.renderQueue = TextQueue;
            t.sortingOrder = TextOrder;
        }

        void AddButton(string name, string text, Vector3 pos, Vector2 size, Color color, RosterEntry who)
        {
            var r = Quad(name, pos, size, color, 0.004f, true);
            Label(name + "_Label", text, pos, size * 0.92f, 0.32f, Color.white);
            choices.Add(new Choice { who = who, collider = r.GetComponent<BoxCollider>(), back = r, color = color });
        }

        static void Tint(Renderer r, Color c)
        {
            var b = new MaterialPropertyBlock();
            r.GetPropertyBlock(b);
            b.SetColor("_BaseColor", c);
            b.SetColor("_Color", c);
            r.SetPropertyBlock(b);
        }

        // ---- input ----------------------------------------------------------------------------------------------

        /// One Quest controller: its pose and trigger, plus a thin ray drawn while it is tracked. The pose comes first from the
        /// rig's own tracked controller object (the one the scene moves), then from the raw device; the trigger is read
        /// through the Input System and, as a second path, through Unity's XR input (it survives devices being re-added).
        sealed class Hand : IDisposable
        {
            readonly InputAction aimPos, aimRot, gripPos, gripRot, trigger;
            readonly LineRenderer line;
            readonly string side;
            readonly UnityEngine.XR.XRNode node;
            Transform controller;
            float nextSearch;
            bool legacyDown;

            public Hand(string side, Transform parent, Material m)
            {
                this.side = side;
                node = side == "LeftHand" ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand;
                string d = "<XRController>{" + side + "}/";
                aimPos = new InputAction(side + " aim position", InputActionType.Value, d + "pointerPosition", expectedControlType: "Vector3");
                aimRot = new InputAction(side + " aim rotation", InputActionType.Value, d + "pointerRotation", expectedControlType: "Quaternion");
                gripPos = new InputAction(side + " position", InputActionType.Value, d + "devicePosition", expectedControlType: "Vector3");
                gripRot = new InputAction(side + " rotation", InputActionType.Value, d + "deviceRotation", expectedControlType: "Quaternion");
                trigger = new InputAction(side + " trigger", InputActionType.Button);
                trigger.AddBinding(d + "{TriggerButton}");
                trigger.AddBinding(d + "triggerPressed");
                foreach (var a in new[] { aimPos, aimRot, gripPos, gripRot, trigger }) a.Enable();
                var go = new GameObject(side + " Ray");
                go.transform.SetParent(parent, false);
                line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = m;
                line.sortingOrder = FrontOrder;
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.startWidth = 0.004f; line.endWidth = 0.002f;
                line.startColor = line.endColor = Accent;
                line.enabled = false;
            }

            /// <summary>The rig's tracked controller object for this hand (a TrackedPoseDriver bound to it), or null.</summary>
            Transform Controller()
            {
                if (controller != null && controller.gameObject.activeInHierarchy) return controller;
                if (Time.unscaledTime < nextSearch) return null;
                nextSearch = Time.unscaledTime + 1f;
                controller = null;
                int best = int.MaxValue;
                foreach (var tpd in FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>(FindObjectsSortMode.None))
                {
                    var a = tpd.positionInput.action;
                    if (a == null) continue;
                    bool mine = false;
                    foreach (var b in a.bindings) if (b.effectivePath != null && b.effectivePath.Contains("{" + side + "}")) { mine = true; break; }
                    if (!mine) continue;
                    int depth = 0;
                    for (var t = tpd.transform; t != null; t = t.parent) depth++;
                    if (depth < best) { best = depth; controller = tpd.transform; }
                }
                return controller;
            }

            /// <param name="space">Tracking space to world.</param>
            public bool TryRay(Matrix4x4 space, out Ray ray)
            {
                var c = Controller();
                if (c != null && c.localPosition != Vector3.zero)
                {
                    ray = new Ray(c.position, c.forward);
                    return true;
                }
                Vector3 p = aimPos.ReadValue<Vector3>();
                Quaternion q = aimRot.ReadValue<Quaternion>();
                if (p == Vector3.zero && IsZero(q)) { p = gripPos.ReadValue<Vector3>(); q = gripRot.ReadValue<Quaternion>(); }
                if (p == Vector3.zero && IsZero(q)) { ray = default; return false; }
                if (IsZero(q)) q = Quaternion.identity;
                ray = new Ray(space.MultiplyPoint3x4(p), space.MultiplyVector(q * Vector3.forward).normalized);
                return true;
            }

            /// <summary>The trigger went down this frame (call once per frame).</summary>
            public bool Pressed()
            {
                bool down = false;
                var dev = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
                if (dev.isValid) dev.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out down);
                bool legacyPress = down && !legacyDown;
                legacyDown = down;
                return trigger.WasPressedThisFrame() || legacyPress;
            }

            public void Draw(bool on, Vector3 from, Vector3 to)
            {
                line.enabled = on;
                if (!on) return;
                line.SetPosition(0, from);
                line.SetPosition(1, to);
            }

            static bool IsZero(Quaternion q) => q.x == 0f && q.y == 0f && q.z == 0f && q.w == 0f;

            public void Dispose()
            {
                foreach (var a in new[] { aimPos, aimRot, gripPos, gripRot, trigger }) a.Dispose();
            }
        }

        int Hit(Ray ray, out float distance)
        {
            distance = RayLength;
            int best = -2;
            for (int i = 0; i < choices.Count; i++)
                if (choices[i].collider.Raycast(ray, out var h, RayLength) && h.distance < distance) { distance = h.distance; best = i; }
            return best;   // -2: nothing hit
        }

        int IndexOf(int choice) => choices[choice].who == null ? -1 : shown.IndexOf(choices[choice].who);

        InputAction headPos, headRot;
        bool settled;
        Vector3 startHeadLocal;
        float startTime = -1f;

        /// <summary>The panel is placed when the scene starts, often before the headset reports the real head; once the
        /// headset tracks the head (or after 3 s on the desktop) it is placed in front of the eyes again, then stays put.</summary>
        void Settle(Camera cam)
        {
            if (settled || cam == null) return;
            if (startTime < 0f) { startTime = Time.unscaledTime; startHeadLocal = cam.transform.localPosition; return; }
            Vector3 local = cam.transform.localPosition;
            // the first tracked frames can still report the head at the floor (0, 0, 0): wait for a real pose
            bool tracked = (local - startHeadLocal).sqrMagnitude > 1e-6f && local.sqrMagnitude > 0.01f;
            // with a headset, wait as long as it takes (tracking can start several seconds late); on the desktop, 3 s
            if (!tracked && (UnityEngine.XR.XRSettings.isDeviceActive || Time.unscaledTime - startTime < 3f)) return;
            settled = true;
            PlaceInFrontOf(cam);
            // ride with the rig (a scene may still move or lift the player), but not with the head's turning
            if (UnityEngine.XR.XRSettings.isDeviceActive && cam.transform.parent != null) transform.SetParent(cam.transform.parent, true);
        }

        /// <summary>
        /// Tracking space to world. The controllers report their pose in the same space as the headset, so the space is
        /// found from where the camera is in the world and where the headset says the head is. That holds whatever sits
        /// between the camera and the rig (a look pivot, a seat). Without a head pose, the camera's parent is used.
        /// </summary>
        Matrix4x4 TrackingSpace(Camera cam)
        {
            if (cam == null) return Matrix4x4.identity;
            var t = cam.transform;
            if (headPos == null)
            {
                headPos = new InputAction("head position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
                headRot = new InputAction("head rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
                headPos.Enable(); headRot.Enable();
            }
            Quaternion hr = headRot.ReadValue<Quaternion>();
            if (hr.x == 0f && hr.y == 0f && hr.z == 0f && hr.w == 0f)
                return t.parent != null ? t.parent.localToWorldMatrix : Matrix4x4.identity;
            Vector3 scale = t.parent != null ? t.parent.lossyScale : Vector3.one;
            return Matrix4x4.TRS(t.position, t.rotation, scale) * Matrix4x4.TRS(headPos.ReadValue<Vector3>(), hr, Vector3.one).inverse;
        }

        void Update()
        {
            if (done) return;
            if (left == null) { left = new Hand("LeftHand", transform, material); right = new Hand("RightHand", transform, material); }

            var cam = PlayerCamera();
            Settle(cam);
            var space = TrackingSpace(cam);
            int hovered = -2;
            foreach (var hand in new[] { left, right })
            {
                bool pressed = hand.Pressed();
                if (!hand.TryRay(space, out var ray)) { hand.Draw(false, default, default); continue; }
                int hit = Hit(ray, out float dist);
                hand.Draw(true, ray.origin, ray.GetPoint(dist));
                if (hit >= 0) hovered = hit;
                if (hit >= 0 && pressed) { Choose(IndexOf(hit)); return; }
            }

            var mouse = Mouse.current;
            if (mouse != null && cam != null)
            {
                int hit = Hit(cam.ScreenPointToRay(mouse.position.ReadValue()), out _);
                if (hit >= 0) hovered = hit;
                if (hit >= 0 && mouse.leftButton.wasPressedThisFrame) { Choose(IndexOf(hit)); return; }
            }

            var k = Keyboard.current;
            if (k != null)
            {
                if (k.digit0Key.wasPressedThisFrame || k.numpad0Key.wasPressedThisFrame) { Choose(-1); return; }
                for (int i = 0; i < shown.Count; i++)
                    if (k[Key.Digit1 + i].wasPressedThisFrame || k[Key.Numpad1 + i].wasPressedThisFrame) { Choose(i); return; }
            }

            for (int i = 0; i < choices.Count; i++) Tint(choices[i].back, i == hovered ? Hover : choices[i].color);
        }
    }
}