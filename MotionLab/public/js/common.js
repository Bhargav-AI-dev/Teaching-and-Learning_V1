// Shared by the check-in and operator pages: API calls, headset indicator, small DOM helpers.
"use strict";

const ML = (() => {
  async function api(path, { method = "GET", body } = {}) {
    const opts = { method, headers: { Accept: "application/json" } };
    if (body !== undefined) {
      opts.headers["Content-Type"] = "application/json";
      opts.body = JSON.stringify(body);
    }
    let res;
    try {
      res = await fetch(path, opts);
    } catch (e) {
      return { ok: false, status: 0, data: { ok: false, code: "server_unreachable",
        message: "The Motion Lab server on this laptop is not responding. Check that it is still running, then try again." } };
    }
    let data = null;
    try { data = await res.json(); } catch (e) { data = { ok: false, code: "bad_response", message: `Unexpected server response (${res.status}).` }; }
    return { ok: res.ok, status: res.status, data };
  }

  const HEADSET_LABEL = {
    ready: "Headset ready",
    headset_disconnected: "No headset",
    configured_headset_missing: "Headset not found",
    headset_unauthorized: "Headset not authorized",
    headset_offline: "Headset not responding",
    multiple_devices: "Several devices",
    adb_not_found: "ADB missing",
    adb_timeout: "Headset not answering",
    adb_failed: "ADB error",
  };

  // The launch target's state: the Quest (ADB) or the Unity Editor on this PC. The server may send its own label.
  function renderHeadset(headset) {
    const tone = ["ready", "unity_ready"].includes(headset.code) ? "ok"
      : ["adb_not_found", "unity_not_found"].includes(headset.code) ? "error" : "warn";
    document.querySelectorAll("[data-headset-indicator]").forEach((node) => {
      node.dataset.tone = tone;
      node.querySelector(".label").textContent = headset.label || HEADSET_LABEL[headset.code] || "Headset";
      node.querySelector(".detail").textContent = headset.message;
      node.title = headset.message;   // the header shortens the detail; the full text stays available
    });
  }

  function setIndicator(node, tone, label, detail) {
    node.dataset.tone = tone;
    node.replaceChildren(el("span", { class: "dot", "aria-hidden": "true" }), el("span", { class: "label" }, label));
    if (detail) node.append(el("span", { class: "detail" }, detail));
  }

  function el(tag, attrs = {}, ...children) {
    const node = document.createElement(tag);
    for (const [k, v] of Object.entries(attrs)) {
      if (v === false || v === null || v === undefined) continue;
      if (k === "dataset") Object.assign(node.dataset, v);
      else node.setAttribute(k, v === true ? "" : v);
    }
    for (const c of children) if (c !== null && c !== undefined) node.append(c instanceof Node ? c : String(c));
    return node;
  }

  // Browser storage can be missing or blocked; every access is guarded and the page works without it.
  const store = {
    get(key) { try { const v = localStorage.getItem(key); return v ? JSON.parse(v) : null; } catch (e) { return null; } },
    set(key, value) { try { localStorage.setItem(key, JSON.stringify(value)); } catch (e) { /* ignore */ } },
    remove(key) { try { localStorage.removeItem(key); } catch (e) { /* ignore */ } },
  };

  function uuid() {
    if (crypto.randomUUID) return crypto.randomUUID();
    const b = crypto.getRandomValues(new Uint8Array(16));
    return Array.from(b, (x) => x.toString(16).padStart(2, "0")).join("").replace(/^(.{8})(.{4})(.{4})(.{4})/, "$1-$2-$3-$4-");
  }

  const LAUNCH_LABEL = { not_attempted: "Not attempted", starting: "Starting…", launched: "Launched", failed: "Launch failed" };
  const LAUNCH_TONE = { not_attempted: "neutral", starting: "warn", launched: "ok", failed: "error" };
  const STUDY_LABEL = { pending: "Awaiting confirmation", completed: "Completed", incomplete: "Incomplete" };
  const STUDY_TONE = { pending: "neutral", completed: "ok", incomplete: "warn" };

  const LAUNCH_TITLES = {
    headset_disconnected: "Headset not connected",
    configured_headset_missing: "Configured headset not connected",
    headset_unauthorized: "Headset not authorized",
    headset_offline: "Headset not responding",
    multiple_devices: "More than one device connected",
    apk_not_installed: "Concept not installed on the headset",
    module_not_configured: "Concept not configured",
    launch_failed: "Launch failed",
    adb_timeout: "Headset did not answer",
    adb_not_found: "ADB not found",
    adb_failed: "ADB error",
    launch_in_progress: "A launch is already running",
    server_unreachable: "Server not responding",
    invalid: "Cannot launch",
    scene_not_found: "Scene not found",
    unity_not_found: "Unity not found",
    unity_failed: "Unity could not open the lesson",
    unity_timeout: "Unity did not open the lesson in time",
    unity_replaced: "Replaced by a newer launch",
  };

  // Same rule as the server (db.student_id): student_01 … student_99, then student_100 …
  const studentId = (n) => `student_${String(n).padStart(2, "0")}`;

  return { api, renderHeadset, setIndicator, el, store, uuid, studentId, LAUNCH_LABEL, LAUNCH_TONE, LAUNCH_TITLES, STUDY_LABEL, STUDY_TONE };
})();
