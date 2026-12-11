// Check-in page: student number, date, place. Saving opens the operator view for that student and visit.
"use strict";

(() => {
  const { api, renderHeadset } = ML;
  const $ = (id) => document.getElementById(id);
  const form = $("checkin-form"), submit = $("submit"), banner = $("form-banner");
  const number = $("student-number"), date = $("visit-date"), place = $("place");

  let status = null, students = new Map(), busy = false, placeTouched = false;

  async function refreshStatus() {
    const r = await api("/api/status");
    if (!r.ok) { renderHeadset({ ok: false, code: r.data.code, message: r.data.message }); return; }
    status = r.data;
    renderHeadset(status.headset);
    if (!date.value) date.value = status.today;
    if (!placeTouched && !place.value) place.value = status.defaultPlace;
    $("plate-date").textContent = date.value;
  }

  async function refreshStudents() {
    const r = await api("/api/students");
    if (r.ok) students = new Map(r.data.students.map((s) => [s.number, s]));
    describeStudent();
  }

  // Says whether the typed number is a new student or a returning one, before saving.
  function describeStudent() {
    const n = Number(number.value);
    const hint = $("student-hint");
    if (!number.value || !Number.isInteger(n) || n < 1) { hint.textContent = "Type 1 for student_01, 2 for student_02, and so on."; return; }
    const s = students.get(n), id = ML.studentId(n);
    hint.textContent = s
      ? `Returning: ${id}, ${s.visits} earlier visit${s.visits === 1 ? "" : "s"}${s.last_visit_date ? `, last ${s.last_visit_date}` : ""}, ${s.concepts} concept${s.concepts === 1 ? "" : "s"} fixed.`
      : `New student: ${id} will be created.`;
  }

  const FIELD = { studentNumber: [number, "student-error"], visitDate: [date, "date-error"], place: [place, "place-error"] };

  function showErrors(errors) {
    let first = null;
    for (const [key, [input, errId]] of Object.entries(FIELD)) {
      const m = errors[key] || "";
      $(errId).textContent = m;
      input.setAttribute("aria-invalid", m ? "true" : "false");
      if (m && !first) first = input;
    }
    if (first) first.focus();
    return !first;
  }

  function validate() {
    const e = {}, n = Number(number.value);
    if (!number.value || !Number.isInteger(n) || n < 1 || n > 999999) e.studentNumber = "Enter the student number (1 to 999999).";
    if (!/^\d{4}-\d{2}-\d{2}$/.test(date.value)) e.visitDate = "Enter the date.";
    if (!place.value.trim()) e.place = "Enter the place.";
    return e;
  }

  async function onSubmit(ev) {
    ev.preventDefault();
    if (busy) return;
    banner.replaceChildren();
    if (!showErrors(validate())) return;
    busy = true;
    submit.disabled = true;
    submit.setAttribute("aria-busy", "true");
    submit.textContent = "Checking in…";
    const r = await api("/api/checkin", { method: "POST",
      body: { studentNumber: Number(number.value), visitDate: date.value, place: place.value.trim() } });
    if (r.ok) {
      const v = r.data.visit;
      location.assign(`/operator?student=${encodeURIComponent(v.student_id)}&visit=${v.visit_id}`);
      return;
    }
    busy = false;
    submit.disabled = false;
    submit.setAttribute("aria-busy", "false");
    submit.textContent = "Check in";
    if (r.data.errors) showErrors(Object.fromEntries(Object.entries(r.data.errors).map(([k, v]) => [k, v[0].toUpperCase() + v.slice(1) + "."])));
    banner.dataset.tone = "error";
    banner.replaceChildren(ML.el("strong", {}, "Not checked in"), r.data.message || "");
  }

  form.addEventListener("submit", onSubmit);
  number.addEventListener("input", describeStudent);
  place.addEventListener("input", () => { placeTouched = true; });
  date.addEventListener("input", () => { $("plate-date").textContent = date.value || "—"; });
  $("recheck").addEventListener("click", refreshStatus);

  Viz.draw($("plate-viz"), { viz: "trail-accel", label: "Motion Lab", concept: "An object speeding up, then slowing down." });
  refreshStatus();
  refreshStudents();
  setInterval(() => { if (!busy && !document.hidden) refreshStatus(); }, 5000);
})();
