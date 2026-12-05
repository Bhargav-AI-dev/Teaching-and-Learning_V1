using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace TeachingAndLearning.StudentData
{
    /// The research data a session log carries without the module doing anything (Docs/Research_Data_Parameters.md):
    /// the build, device and study it was recorded with, what interrupted it (focus lost, app paused, headset off,
    /// recenter), and comfort (FPS, head movement). Each session logger owns one; Stop() it when the session ends.
    public sealed class SessionResearch
    {
        public readonly SessionContext Context;
        public readonly SessionComfort Comfort;
        public readonly List<SessionEvent> Events;
        readonly float startedAt;
        readonly Action changed;
        ResearchMonitor monitor;

        /// changed is called whenever an event is added or ends, and every half minute, so the file can be saved.
        public SessionResearch(SessionContext context, SessionComfort comfort, List<SessionEvent> events, float startedAt, Action changed)
        {
            Context = context;
            Comfort = comfort;
            Events = events;
            this.startedAt = startedAt;
            this.changed = changed;
            if (Application.isPlaying) monitor = ResearchMonitor.Create(this);
        }

        /// The build, device and study for a new session, with the plan's provenance when planId is the plan on disk.
        public static SessionContext NewContext(RosterEntry student, string module, string planId)
        {
            var study = StudentDataStore.Study();
            var c = new SessionContext
            {
                appVersion = Application.version,
                unityVersion = Application.unityVersion,
                platform = Application.platform.ToString(),
                deviceModel = SystemInfo.deviceModel,
                studyId = study.studyId ?? "",
                site = study.site ?? "",
                facilitator = study.facilitator ?? "",
                condition = !string.IsNullOrEmpty(student.condition) ? student.condition : study.condition ?? "",
            };
            var plan = StudentDataStore.ReadPlan<PlanHeader>(student.id, module);
            if (plan != null && plan.planId == planId)
            {
                c.planSource = plan.source ?? "";
                c.planAgentModel = plan.agentModel ?? "";
                c.planAgentVersion = plan.agentVersion ?? "";
                c.planTeacherEdited = plan.teacherEdited || StudentDataStore.PlanEdited(student.id, module);
            }
            return c;
        }

        public float Now => Round(Time.realtimeSinceStartup - startedAt);

        public SessionEvent Add(string type, string detail = "")
        {
            var e = new SessionEvent { type = type, atSeconds = Now, detail = detail ?? "" };
            Events.Add(e);
            changed?.Invoke();
            return e;
        }

        /// Sets how long an event lasted and returns that time.
        public float Finish(SessionEvent e)
        {
            e.seconds = Round(Mathf.Max(0f, Now - e.atSeconds));
            changed?.Invoke();
            return e.seconds;
        }

        internal void Changed() => changed?.Invoke();

        public void Stop()
        {
            if (monitor == null) return;
            monitor.Flush();
            UnityEngine.Object.Destroy(monitor.gameObject);
            monitor = null;
        }

        public static float Round(float s) => Mathf.Round(s * 10f) / 10f;
    }

    /// Watches focus, pauses, the headset and the frame rate for a SessionResearch. Lives across scene loads until
    /// the session stops.
    sealed class ResearchMonitor : MonoBehaviour
    {
        const float SaveEvery = 30f;
        const float MaxStep = 0.5f;          // a bigger head jump in one frame is a recenter or teleport, not movement

        SessionResearch r;
        float windowStart, fpsSeconds, lowSeconds, minFps = float.MaxValue, nextXrCheck, nextSave;
        int windowFrames;
        long fpsFrames;
        bool focused = true, hasHead, recenterHooked;
        float moved, turned, focusLost, headsetOff;
        Vector3 lastPos;
        Quaternion lastRot;
        SessionEvent focusEvent, pauseEvent, headsetEvent;
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();

        public static ResearchMonitor Create(SessionResearch research)
        {
            var go = new GameObject("[Session Research]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            var m = go.AddComponent<ResearchMonitor>();
            m.r = research;
            m.windowStart = Time.realtimeSinceStartup;
            m.nextSave = m.windowStart + SaveEvery;
            return m;
        }

        void Update()
        {
            if (r == null) return;   // lost to an assembly reload during Play mode
            float now = Time.realtimeSinceStartup;
            if (now >= nextXrCheck) { nextXrCheck = now + 1f; CheckXr(); }
            TrackHead();
            if (focused)
            {
                windowFrames++;
                if (now - windowStart >= 1f) CloseWindow(now);
            }
            if (now >= nextSave) { nextSave = now + SaveEvery; Write(); r.Changed(); }
        }

        void OnApplicationFocus(bool has)
        {
            if (has == focused || r == null) return;
            focused = has;
            if (!has) focusEvent = r.Add("focus_lost");
            else
            {
                if (focusEvent != null) focusLost += r.Finish(focusEvent);
                focusEvent = null;
                RestartWindow();
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (r == null) return;
            if (paused) { Write(); pauseEvent = r.Add("app_paused"); }
            else
            {
                if (pauseEvent != null) r.Finish(pauseEvent);
                pauseEvent = null;
                RestartWindow();
            }
        }

        void RestartWindow() { windowStart = Time.realtimeSinceStartup; windowFrames = 0; }

        void CloseWindow(float now)
        {
            float span = now - windowStart;
            float fps = windowFrames / span;
            fpsFrames += windowFrames;
            fpsSeconds += span;
            minFps = Mathf.Min(minFps, fps);
            if (fps < LowFps()) lowSeconds += span;
            windowStart = now;
            windowFrames = 0;
            Write();
        }

        float LowFps() => r.Context.refreshRate > 0f ? r.Context.refreshRate * 0.8f : 30f;

        void CheckXr()
        {
            if (!XRSettings.isDeviceActive) return;
            bool changed = false;
            if (string.IsNullOrEmpty(r.Context.xrDevice)) { r.Context.xrDevice = XRSettings.loadedDeviceName ?? ""; changed = true; }
            SubsystemManager.GetSubsystems(displays);
            foreach (var d in displays)
                if (d.running && d.TryGetDisplayRefreshRate(out float rate) && rate > 0f && !Mathf.Approximately(rate, r.Context.refreshRate))
                {
                    r.Context.refreshRate = Mathf.Round(rate);
                    changed = true;
                }
            if (!recenterHooked)
            {
                SubsystemManager.GetSubsystems(inputs);
                foreach (var i in inputs) { i.trackingOriginUpdated += OnRecenter; recenterHooked = true; }
            }
            if (changed) r.Changed();
        }

        void OnRecenter(XRInputSubsystem s) { if (r != null) r.Add("recenter"); }

        void TrackHead()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.isValid) { hasHead = false; return; }
            if (string.IsNullOrEmpty(r.Context.headset)) { r.Context.headset = head.name ?? ""; r.Changed(); }
            // A runtime that cannot tell whether the headset is worn counts it as worn.
            bool worn = !head.TryGetFeatureValue(CommonUsages.userPresence, out bool present) || present;
            if (!worn)
            {
                if (headsetEvent == null) headsetEvent = r.Add("headset_off");
                hasHead = false;
                return;
            }
            if (headsetEvent != null) { headsetOff += r.Finish(headsetEvent); headsetEvent = null; }
            if (!head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos) ||
                !head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot)) { hasHead = false; return; }
            if (hasHead && Vector3.Distance(pos, lastPos) < MaxStep)
            {
                moved += Vector3.Distance(pos, lastPos);
                turned += Quaternion.Angle(lastRot, rot);
            }
            lastPos = pos;
            lastRot = rot;
            hasHead = true;
        }

        void Write()
        {
            var c = r.Comfort;
            c.avgFps = fpsSeconds > 0f ? SessionResearch.Round((float)(fpsFrames / fpsSeconds)) : 0f;
            c.minFps = minFps < float.MaxValue ? SessionResearch.Round(minFps) : 0f;
            c.lowFpsSeconds = SessionResearch.Round(lowSeconds);
            c.focusLostSeconds = SessionResearch.Round(focusLost);
            c.headsetOffSeconds = SessionResearch.Round(headsetOff);
            c.headMovedMeters = Mathf.Round(moved * 100f) / 100f;
            c.headTurnedDegrees = Mathf.Round(turned);
        }

        /// Called when the session ends: closes what is still open so the last numbers are written.
        public void Flush()
        {
            if (focusEvent != null) { focusLost += r.Finish(focusEvent); focusEvent = null; }
            if (headsetEvent != null) { headsetOff += r.Finish(headsetEvent); headsetEvent = null; }
            float now = Time.realtimeSinceStartup;
            if (focused && windowFrames > 0 && now - windowStart >= 0.25f) CloseWindow(now);
            Write();
        }

        void OnDestroy()
        {
            if (!recenterHooked) return;
            foreach (var i in inputs) if (i != null) i.trackingOriginUpdated -= OnRecenter;
        }
    }

    /// Per-question timing for a final check. The module calls Shown when a question appears (ShownTogether for a
    /// panel of questions) and Picked for every answer chosen, also a changed one; Fill then adds the question's
    /// numbers to the quiz log, -1 when not measured.
    public sealed class QuizItemTracker
    {
        sealed class Item { public float openAt = -1, onScreen, answeredAfter = -1; public int last = -1, changes, confidence = -1; }

        readonly Dictionary<string, Item> items = new Dictionary<string, Item>();
        readonly List<Item> open = new List<Item>();

        /// One question on screen; the ones shown before have left it.
        public void Shown(string questionId, float now) => ShownTogether(new[] { questionId }, now);

        /// Several questions on screen at once (one panel).
        public void ShownTogether(IEnumerable<string> questionIds, float now)
        {
            Hide(now);
            foreach (var id in questionIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                var it = Get(id);
                it.openAt = now;
                open.Add(it);
            }
        }

        /// The questions left the screen without new ones (feedback, results).
        public void Hide(float now)
        {
            foreach (var it in open) { it.onScreen += now - it.openAt; it.openAt = -1; }
            open.Clear();
        }

        public void Picked(string questionId, int option, float now)
        {
            if (string.IsNullOrEmpty(questionId)) return;
            var it = Get(questionId);
            if (it.last >= 0 && option != it.last) it.changes++;
            it.last = option;
            it.answeredAfter = it.onScreen + (it.openAt >= 0 ? now - it.openAt : 0f);
        }

        public void Confidence(string questionId, int level)
        {
            if (!string.IsNullOrEmpty(questionId)) Get(questionId).confidence = Mathf.Clamp(level, 1, 3);
        }

        public void Fill(string questionId, List<float> seconds, List<int> changes, List<int> confidence)
        {
            items.TryGetValue(questionId ?? "", out var it);
            float s = it == null ? -1f : it.answeredAfter >= 0 ? it.answeredAfter : it.onScreen > 0 ? it.onScreen : -1f;
            seconds.Add(s >= 0 ? SessionResearch.Round(s) : -1f);
            changes.Add(it != null && it.last >= 0 ? it.changes : -1);
            confidence.Add(it != null ? it.confidence : -1);
        }

        public void Clear() { items.Clear(); open.Clear(); }

        Item Get(string id)
        {
            if (!items.TryGetValue(id, out var it)) items[id] = it = new Item();
            return it;
        }
    }
}
