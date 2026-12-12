// Drives the real pages in an iframe and writes what it saw as JSON into #out (read by test_ui.py).
"use strict";

(async () => {
  const out = document.getElementById("out");
  const frame = document.getElementById("app");
  const scenario = new URLSearchParams(location.search).get("scenario");
  const report = {};

  const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
  async function until(fn, ms = 8000) {
    const t0 = Date.now();
    while (Date.now() - t0 < ms) { try { const v = fn(); if (v) return v; } catch (e) { /* not yet */ } await sleep(50); }
    throw new Error("timed out waiting for " + fn.toString());
  }
  function load(path) {
    return new Promise((resolve) => { frame.onload = () => { frame.onload = null; resolve(); }; frame.src = path; });
  }
  const doc = () => frame.contentDocument;
  const $ = (id) => doc().getElementById(id);
  const text = (id) => $(id).textContent.trim();
  const json = async (p) => (await fetch(p)).json();

  function row(label) {
    return [...doc().querySelectorAll("#visit-body tbody tr")].find((tr) => tr.querySelector("th").textContent.startsWith(label));
  }
  function rowButton(label, name) {
    return [...row(label).querySelectorAll("button")].find((b) => b.textContent === name);
  }
  async function operatorReady() {
    await until(() => doc().location.pathname === "/operator" && !$("student-work").hidden && $("concept-list").children.length === 11);
  }
  async function launchPilot(name) {
    rowButton("Direction & Origin", name).click();
    await until(() => !$("launch-banner").textContent.includes("Launching") && $("launch-banner").querySelector("strong"));
    await until(() => row("Direction & Origin") && !rowButton("Direction & Origin", row("Direction & Origin").querySelector("button").textContent).disabled);
    report.banner = $("launch-banner").querySelector("strong").textContent;
    report.launch = row("Direction & Origin").querySelector("td .label").textContent;
    report.buttons = [...row("Direction & Origin").querySelectorAll("button")].map((b) => b.textContent);
  }

  try {
    if (scenario === "checkin") {
      await load("/");
      await until(() => $("visit-date").value && $("place").value);
      report.defaultDate = $("visit-date").value;
      report.defaultPlace = $("place").value;
      $("student-number").value = "7";
      $("student-number").dispatchEvent(new Event("input"));
      report.hint = text("student-hint");
      $("submit").click();
      report.disabledWhilePending = $("submit").disabled;
      $("submit").click();                                   // ignored while the request is pending
      await operatorReady();
      report.url = doc().location.pathname + doc().location.search;
      report.conceptsTitle = text("concepts-title");
      report.visitTitle = text("visit-title");
      report.visitHint = text("visit-body");
      report.visits = (await json("/api/students/student_07")).student.visits.length;
    } else if (scenario === "returning-hint") {
      await load("/");
      await until(() => $("place").value);
      await sleep(200);
      $("student-number").value = "7";
      $("student-number").dispatchEvent(new Event("input"));
      report.hint = text("student-hint");
    } else if (scenario === "assign-launch") {
      await load("/operator?student=student_07&visit=1");
      await operatorReady();
      for (const id of ["direction_origin", "speed"]) doc().querySelector(`#concept-list input[value=${id}]`).click();
      $("save-concepts").click();
      await until(() => text("concepts-saved").startsWith("Saved"));
      report.saved = text("concepts-saved");
      await until(() => row("Direction & Origin"));
      report.speedLaunchDisabled = rowButton("Speed", "Launch").disabled;
      await launchPilot("Launch");
      report.sessions = (await json("/api/sessions")).sessions.length;
    } else if (scenario === "live-recordings") {
      await load("/operator?student=student_07&visit=1");
      await operatorReady();
      await until(() => !$("recordings-panel").hidden && $("recording-list").querySelector("button"));
      await until(() => text("live-placeholder") !== "Checking Unity…");
      report.livePlaceholder = text("live-placeholder");
      report.liveImgHidden = $("live-img").hidden;
      report.fullDisabled = $("live-full").disabled;
      report.recBadgeHidden = $("rec-badge").hidden;
      report.recordingsTitle = text("recordings-title");
      report.recordings = [...$("recording-list").children].map((li) => li.textContent);
      [...$("recording-list").querySelectorAll("button")].find((b) => b.textContent === "Play").click();
      await until(() => !$("recording-player").hidden);
      report.videoSrc = new URL($("recording-video").src).pathname;
    } else if (scenario === "retry") {
      await load("/operator?student=student_07&visit=1");
      await operatorReady();
      await until(() => row("Direction & Origin"));
      await launchPilot("Retry launch");
      const s = (await json("/api/sessions")).sessions;
      report.sessions = s.length;
      report.attempts = s[0].launch_attempts;
    }
    report.ok = true;
  } catch (e) {
    report.ok = false;
    report.error = String((e && e.message) || e);
  }
  out.textContent = "RESULT:" + JSON.stringify(report);
})();
