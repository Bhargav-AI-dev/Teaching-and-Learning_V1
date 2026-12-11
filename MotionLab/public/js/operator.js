// Operator view: one student at a time. Fix their concepts, launch each for the chosen visit, confirm completion.
// Below: every session with filters, and the CSV export.
"use strict";

(() => {
  const { api, el, setIndicator, renderHeadset } = ML;
  const $ = (id) => document.getElementById(id);
  const pickStudent = $("pick-student"), pickVisit = $("pick-visit");
  const filters = $("filters"), rows = $("rows");

  let modules = [], byId = {}, student = null, visitId = null, busy = false, lastSig = "", studentsPath = "";

  const params = new URLSearchParams(location.search);
  let wantStudent = params.get("student") || "", wantVisit = Number(params.get("visit")) || null;

  function indicator(tone, label, detail) {
    const n = el("span", { class: "indicator" });
    setIndicator(n, tone, label, detail);
    return n;
  }

  // ------------------------------------------------------------------ headset and concept availability
  async function refreshStatus() {
    const r = await api("/api/status");
    if (!r.ok) { renderHeadset({ ok: false, code: r.data.code, message: r.data.message }); return; }
    renderHeadset(r.data.headset);
    $("data-dir").textContent = `Data folder: ${r.data.dataDir}`;
    studentsPath = r.data.studentData && r.data.studentData.path;
    const fb = $("folder-banner");
    if (r.data.studentData && r.data.studentData.error) {
      fb.dataset.tone = "error";
      fb.replaceChildren(el("strong", {}, "Student folder not updated"), r.data.studentData.error);
    } else fb.replaceChildren();
    modules = r.data.modules;
    byId = Object.fromEntries(modules.map((m) => [m.id, m]));
    if ($("f-lesson").options.length === 1) $("f-lesson").append(...modules.map((m) => el("option", { value: m.id }, m.label)));
    $("lessons").replaceChildren(...modules.map((m) => el("li", {},
      el("span", {}, `${m.label}${m.pilot ? " (pilot)" : ""}`), availIndicator(m))));
    // Re-render the student's panel only when availability changed, so polling never disturbs what the operator is doing.
    const sig = JSON.stringify(modules.map((m) => [m.id, m.availability]));
    if (sig !== lastSig) { lastSig = sig; if (student) renderStudent(false); }
  }

  function availIndicator(m) {
    return indicator(m.availability === "available" ? "ok" : m.availability === "unknown" ? "warn" : "error",
      m.availability === "available" ? "Available" : m.availability === "unknown" ? "Unchecked" : "Unavailable", m.reason);
  }

  // ------------------------------------------------------------------ student and visit pickers
  async function refreshStudents() {
    const r = await api("/api/students");
    if (!r.ok) return;
    const list = r.data.students;
    const opt = (s) => el("option", { value: s.student_id }, `${s.student_id} — ${s.concepts} concept${s.concepts === 1 ? "" : "s"}, ${s.visits} visit${s.visits === 1 ? "" : "s"}`);
    const keep = pickStudent.value || wantStudent;
    pickStudent.replaceChildren(el("option", { value: "" }, list.length ? "Choose a student…" : "No students checked in yet"), ...list.map(opt));
    pickStudent.value = list.some((s) => s.student_id === keep) ? keep : "";
    const fs = $("f-student"), fkeep = fs.value;
    fs.replaceChildren(el("option", { value: "" }, "All students"), ...list.map((s) => el("option", { value: s.student_id }, s.student_id)));
    fs.value = fkeep;
  }

  async function loadStudent(id, focusPanel) {
    if (!id) { student = null; renderStudent(false); return; }
    const r = await api(`/api/students/${encodeURIComponent(id)}`);
    if (!r.ok) { student = null; renderStudent(false); return; }
    student = r.data.student;
    const visits = student.visits;
    if (!visits.some((v) => v.visit_id === visitId)) visitId = wantVisit && visits.some((v) => v.visit_id === wantVisit) ? wantVisit : (visits[0] || {}).visit_id || null;
    wantVisit = null;
    pickVisit.disabled = !visits.length;
    pickVisit.replaceChildren(...(visits.length ? visits.map((v) => el("option", { value: v.visit_id }, `${v.visit_date} · ${v.place}`)) : [el("option", { value: "" }, "No visits")]));
    if (visitId) pickVisit.value = String(visitId);
    history.replaceState(null, "", `/operator?student=${encodeURIComponent(student.student_id)}${visitId ? `&visit=${visitId}` : ""}`);
    renderStudent(focusPanel);
    refreshRecordings();
  }

  // ------------------------------------------------------------------ the student's panel
  function renderStudent(focusPanel, fromSaved = false) {
    $("no-student").hidden = !!student;
    $("student-work").hidden = !student;
    if (!student) { $("recordings-panel").hidden = true; return; }
    $("concepts-title").textContent = `Concepts for ${student.student_id}`;
    // Redraws for the same student keep ticks the operator has not saved yet.
    const list = $("concept-list"), same = list.dataset.student === student.student_id;
    const fixed = same && !fromSaved ? new Set([...list.querySelectorAll("input:checked")].map((i) => i.value)) : new Set(student.concepts);
    list.dataset.student = student.student_id;
    list.replaceChildren(...modules.map((m, i) => el("li", {},
      el("label", { class: "check" },
        el("input", { type: "checkbox", name: "concept", value: m.id, checked: fixed.has(m.id) }),
        el("span", {}, el("span", { class: "mono hint" }, String(i + 1).padStart(2, "0") + " "), m.label, m.pilot ? " (pilot)" : "")),
      availIndicator(m))));
    renderVisit();
    if (focusPanel) $("student-panel").focus();
  }

  function renderVisit() {
    const body = $("visit-body"), visit = student.visits.find((v) => v.visit_id === visitId);
    $("student-folder").textContent = studentsPath ? `Data: ${studentsPath}\\${student.student_id}` : "";
    if (!visit) {
      $("visit-title").textContent = "This visit";
      body.replaceChildren(el("p", { class: "hint" }, `${student.student_id} has no visit yet. `, el("a", { href: "/" }, "Check them in"), " first."));
      return;
    }
    $("visit-title").textContent = `Visit · ${visit.visit_date} · ${visit.place}`;
    if (!student.concepts.length) {
      body.replaceChildren(el("p", { class: "hint" }, "No concepts fixed yet. Tick them on the left and press Save concepts."));
      return;
    }
    const sessions = Object.fromEntries(student.sessions.filter((s) => s.visit_id === visitId).map((s) => [s.module_id, s]));
    const tr = student.concepts.map((mid) => {
      const m = byId[mid] || { id: mid, label: mid, availability: "unavailable", reason: "Not in the module manifest" };
      const s = sessions[mid];
      const ls = s ? s.launch_status : "not_attempted";
      const actions = el("div", { class: "actions" });
      const canLaunch = m.availability !== "unavailable" && ls !== "starting";
      const launchLabel = { failed: "Retry launch", launched: "Launch again", starting: "Starting…" }[ls] || "Launch";
      actions.append(button(launchLabel, ls === "launched" ? "" : "btn-cobalt", () => launch(m), !canLaunch,
        m.availability === "unavailable" ? m.reason : ""));
      if (ls === "starting") watch(s.session_id, m.label);
      if (s && s.study_status !== "completed") actions.append(button("Completed", "", () => complete(s, "completed")));
      if (s && s.study_status === "pending") actions.append(button("Incomplete", "", () => complete(s, "incomplete")));
      if (s && s.study_status !== "pending") actions.append(button("Reopen", "", () => complete(s, "pending")));
      return el("tr", {},
        el("th", { scope: "row" }, m.label, m.availability !== "available" ? el("div", { class: "hint" }, m.reason) : null),
        el("td", {}, indicator(ML.LAUNCH_TONE[ls], ML.LAUNCH_LABEL[ls],
          ls === "failed" && s.last_error ? s.last_error : ls === "starting" ? "waiting for Unity"
            : s && s.launch_attempts ? `${s.launch_attempts} attempt${s.launch_attempts === 1 ? "" : "s"}` : "")),
        el("td", {}, indicator(ML.STUDY_TONE[s ? s.study_status : "pending"], s ? ML.STUDY_LABEL[s.study_status] : "Not started")),
        el("td", {}, actions));
    });
    body.replaceChildren(el("div", { class: "table-wrap" }, el("table", { class: "visit-table" },
      el("thead", {}, el("tr", {}, ...["Concept", "Android launch", "Study", "Actions"].map((h) => el("th", { scope: "col" }, h)))),
      el("tbody", {}, ...tr))));
  }

  function button(text, cls, onClick, disabled = false, title = "") {
    const b = el("button", { type: "button", class: `btn btn-small ${cls}`, disabled, title: title || null }, text);
    b.addEventListener("click", async () => {
      if (busy) return;
      busy = true;
      document.querySelectorAll("#visit-body button, #save-concepts").forEach((x) => { x.disabled = true; });
      b.setAttribute("aria-busy", "true");
      try { await onClick(); } finally {
        busy = false;
        await loadStudent(student.student_id, false);
        refreshSessions();
      }
    });
    return b;
  }

  async function launch(m) {
    showBanner("neutral", `Launching ${m.label}…`, "");
    const r = await api("/api/vr/launch", { method: "POST", body: { visitId, moduleId: m.id } });
    if (r.data.ok && r.data.code === "starting") showBanner("neutral", `Opening ${m.label} in Unity…`, r.data.message);
    else if (r.data.ok) showBanner("ok", `${m.label} opened on the headset`, r.data.message);
    else showBanner("error", ML.LAUNCH_TITLES[r.data.code] || "Launch failed",
      r.data.errors ? Object.values(r.data.errors).join(" ") : `${r.data.message} The session is saved; fix this, then press Retry launch.`);
  }

  // Unity Editor launches finish later (Unity may have to start first): poll the session until it settles.
  const watching = new Set();
  async function watch(sessionId, label) {
    if (watching.has(sessionId)) return;
    watching.add(sessionId);
    try {
      for (;;) {
        await new Promise((res) => setTimeout(res, 2000));
        const r = await api(`/api/sessions/${sessionId}`);
        if (!r.ok) return;
        const s = r.data.session;
        if (s.launch_status === "starting") continue;
        const last = s.attempts[s.attempts.length - 1] || {};
        if (s.launch_status === "launched" && last.outcome === "launched") showBanner("ok", `${label} is running in Unity`, last.message || "");
        else showBanner("error", ML.LAUNCH_TITLES[last.error_code] || "Launch failed", `${last.message || ""} Press Retry launch to try again.`);
        break;
      }
    } finally {
      watching.delete(sessionId);
      if (!busy && student) { await loadStudent(student.student_id, false); refreshSessions(); }
    }
  }

  async function complete(s, status) {
    const verb = { completed: "mark it COMPLETED", incomplete: "mark it INCOMPLETE", pending: "reopen it" }[status];
    if (!window.confirm(`${byId[s.module_id] ? byId[s.module_id].label : s.module_id} for ${s.student_id}: ${verb}?`)) return;
    const note = status === "pending" ? "" : (window.prompt("Optional note (no names or identifying details):", "") || "");
    const r = await api(`/api/sessions/${s.session_id}/completion`, { method: "POST", body: { status, note } });
    showBanner(r.ok ? "ok" : "error", r.ok ? ML.STUDY_LABEL[status] : "Not updated", r.ok ? `Session #${s.session_id}` : r.data.message);
  }

  function showBanner(tone, title, text) {
    const b = $("launch-banner");
    b.dataset.tone = tone;
    b.replaceChildren(el("strong", {}, title), text || "");
  }

  $("concepts-form").addEventListener("submit", async (ev) => {
    ev.preventDefault();
    if (busy || !student) return;
    busy = true;
    const btn = $("save-concepts");
    btn.disabled = true; btn.setAttribute("aria-busy", "true");
    const ids = [...document.querySelectorAll("#concept-list input:checked")].map((i) => i.value);
    const r = await api(`/api/students/${encodeURIComponent(student.student_id)}/concepts`, { method: "POST", body: { moduleIds: ids } });
    busy = false;
    btn.disabled = false; btn.setAttribute("aria-busy", "false");
    $("concepts-saved").textContent = r.ok ? `Saved: ${ids.length} concept${ids.length === 1 ? "" : "s"} for ${student.student_id}.` : `Not saved: ${r.data.message}`;
    if (r.ok) { student = r.data.student; renderStudent(false, true); refreshStudents(); }
  });

  pickStudent.addEventListener("change", () => { visitId = null; closePlayer(); $("launch-banner").replaceChildren(); $("concepts-saved").textContent = ""; loadStudent(pickStudent.value, false); });
  pickVisit.addEventListener("change", () => { visitId = Number(pickVisit.value) || null; $("launch-banner").replaceChildren(); loadStudent(student.student_id, false); });

  // ------------------------------------------------------------------ live view (Unity Editor launches, this laptop only)
  // The <img> shows the server's MJPEG stream. It starts by itself whenever Unity has a fresh picture, unless the
  // operator pressed Stop watching; Watch live turns it back on. Without a picture the status reason is shown instead.
  const live = { want: true, streaming: false, since: 0, status: null, timer: null };
  const liveImg = $("live-img"), liveWatch = $("live-watch"), liveFull = $("live-full");
  const STREAM_RENEW_MS = 25 * 60 * 1000;   // the server ends a stream after 30 minutes; renew it before that

  function startStream() {
    liveImg.src = `/api/live/stream?t=${Date.now()}`;
    live.streaming = true;
    live.since = Date.now();
  }

  function stopStream() {
    if (!live.streaming) return;
    liveImg.removeAttribute("src");          // closes the connection
    live.streaming = false;
  }

  function renderLive() {
    const s = live.status;
    const show = !!(s && s.available && live.want);
    if (show && (!live.streaming || Date.now() - live.since > STREAM_RENEW_MS)) startStream();
    if (!show) stopStream();
    liveImg.hidden = !show;
    const ph = $("live-placeholder");
    ph.hidden = show;
    ph.textContent = !s ? "Checking Unity…" : s.available && !live.want ? "Live view paused. Press Watch live to see the lesson."
      : s.reason || "No picture yet.";
    liveWatch.textContent = live.want ? "Stop watching" : "Watch live";
    liveWatch.setAttribute("aria-pressed", String(live.want));
    liveFull.disabled = !show;
    renderRec();
  }

  function renderRec() {
    const badge = $("rec-badge"), rec = live.status && live.status.recording;
    if (!rec || rec.state !== "recording") { badge.hidden = true; badge.textContent = ""; return; }
    const secs = rec.startedUnix ? Math.max(0, Math.floor(Date.now() / 1000 - rec.startedUnix)) : 0;
    const mmss = `${String(Math.floor(secs / 60)).padStart(2, "0")}:${String(secs % 60).padStart(2, "0")}`;
    const label = byId[rec.moduleId] ? byId[rec.moduleId].label : rec.moduleId || "lesson";
    badge.hidden = false;
    badge.textContent = `● REC ${rec.studentId || ""} · ${label} · ${mmss}`;
    badge.title = rec.path ? `Recording to ${rec.path}` : "Recording";
  }

  let lastRecState = null;
  async function refreshLive() {
    const r = await api("/api/live/status");
    live.status = r.ok ? r.data : { available: false, reason: r.data.message, recording: null };
    renderLive();
    // A recording that just finished appears in the student's list without a reload.
    const recState = live.status.recording ? `${live.status.recording.state}:${live.status.recording.path}` : null;
    if (lastRecState !== null && recState !== lastRecState && student) refreshRecordings();
    lastRecState = recState;
  }

  liveWatch.addEventListener("click", () => { live.want = !live.want; renderLive(); });
  liveFull.addEventListener("click", () => {
    const box = $("live-screen");
    if (document.fullscreenElement) document.exitFullscreen();
    else if (box.requestFullscreen) box.requestFullscreen().catch(() => {});
  });
  liveImg.addEventListener("error", () => { live.streaming = false; });   // re-opened on the next status poll
  function pollLive() {
    clearTimeout(live.timer);
    live.timer = setTimeout(async () => { if (!document.hidden) await refreshLive(); else stopStream(); pollLive(); }, 2000);
  }
  setInterval(renderRec, 1000);

  // ------------------------------------------------------------------ the student's recordings
  function fmtSize(bytes) {
    return bytes >= 1048576 ? `${(bytes / 1048576).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;
  }

  async function refreshRecordings() {
    const panel = $("recordings-panel");
    if (!student) { panel.hidden = true; return; }
    const sid = student.student_id;
    const r = await api(`/api/students/${encodeURIComponent(sid)}/recordings`);
    if (!student || student.student_id !== sid) return;
    panel.hidden = false;
    $("recordings-title").textContent = `Recordings for ${sid}`;
    const list = $("recording-list");
    if (!r.ok) { list.replaceChildren(el("li", { class: "hint" }, r.data.message)); return; }
    if (!r.data.recordings.length) {
      list.replaceChildren(el("li", { class: "hint" }, "No recordings yet. Lessons launched for this student are recorded automatically."));
      return;
    }
    list.replaceChildren(...r.data.recordings.map((v) => {
      const label = byId[v.moduleId] ? byId[v.moduleId].label : v.moduleId;
      const when = v.createdAt.replace("T", " ").slice(0, 16);
      const play = el("button", { type: "button", class: "btn btn-small", disabled: v.recording,
        title: v.recording ? "Still recording: it can be played once the lesson ends" : null }, v.recording ? "Recording…" : "Play");
      play.addEventListener("click", () => playRecording(v, label, when));
      return el("li", {},
        el("span", {}, el("strong", {}, label), el("span", { class: "hint mono" }, ` ${when} · session #${v.sessionId} · ${fmtSize(v.sizeBytes)}`)),
        el("span", { class: "actions" }, play, el("a", { class: "btn btn-small", href: v.url, download: v.file }, "Download")));
    }));
  }

  function closePlayer() {
    const video = $("recording-video");
    video.pause();
    video.removeAttribute("src");
    video.load();
    $("recording-player").hidden = true;
  }

  function playRecording(v, label, when) {
    const video = $("recording-video");
    $("recording-player").hidden = false;
    $("recording-playing").textContent = `${label} · ${when} · ${v.file}`;
    video.src = v.url;
    video.play().catch(() => {});
  }

  // ------------------------------------------------------------------ all sessions + export
  async function refreshSessions() {
    const q = new URLSearchParams();
    for (const [k, v] of new FormData(filters)) if (v) q.set(k, v);
    const r = await api(`/api/sessions?${q}`);
    if (!r.ok) return;
    const list = r.data.sessions;
    $("count").textContent = `· ${list.length} shown`;
    if (!list.length) { rows.replaceChildren(el("tr", {}, el("td", { colspan: "8", class: "empty" }, "No sessions match these filters."))); return; }
    rows.replaceChildren(...list.map((s) => el("tr", {},
      el("td", { class: "mono" }, `#${s.session_id}`),
      el("td", { class: "mono" }, s.student_id),
      el("td", { class: "mono" }, s.session_date),
      el("td", {}, s.place),
      el("td", {}, byId[s.module_id] ? byId[s.module_id].label : s.module_id),
      el("td", {}, indicator(ML.LAUNCH_TONE[s.launch_status], ML.LAUNCH_LABEL[s.launch_status], `${s.launch_attempts} attempt${s.launch_attempts === 1 ? "" : "s"}`)),
      el("td", {}, indicator(ML.STUDY_TONE[s.study_status], ML.STUDY_LABEL[s.study_status], s.completion_note || "")),
      el("td", { class: "err" }, s.launch_status === "failed" && s.last_error ? s.last_error : ""))));
  }

  $("export").addEventListener("click", async () => {
    const btn = $("export");
    btn.disabled = true; btn.setAttribute("aria-busy", "true");
    const r = await api("/api/exports", { method: "POST", body: {} });
    btn.disabled = false; btn.setAttribute("aria-busy", "false");
    const b = $("export-result");
    b.dataset.tone = r.ok ? "ok" : "error";
    b.replaceChildren(el("strong", {}, r.ok ? `Exported ${r.data.rows} session${r.data.rows === 1 ? "" : "s"}` : "Export failed"),
      r.ok ? el("span", { class: "mono" }, r.data.path) : (r.data.errors ? Object.values(r.data.errors).join(" ") : r.data.message));
  });

  filters.addEventListener("change", refreshSessions);
  filters.addEventListener("reset", () => setTimeout(refreshSessions, 0));
  filters.addEventListener("submit", (e) => { e.preventDefault(); refreshSessions(); });

  (async () => {
    await refreshStatus();
    await refreshStudents();
    await loadStudent(pickStudent.value, !!wantStudent);
    refreshSessions();
    await refreshLive();
    pollLive();
  })();
  setInterval(() => { if (!busy && !document.hidden) refreshStatus(); }, 5000);
})();
