"""The localhost HTTP server: static pages from public/, JSON API under /api/."""
import json
import mimetypes
import re
import threading
from http import HTTPStatus
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlparse

from . import db as dbm
from . import media
from .config import HOST, PUBLIC_DIR
from .service import LaunchBusy, Service

MAX_BODY = 16 * 1024
PAGES = {"/": "index.html", "/operator": "operator.html"}
SECURITY_HEADERS = {
    "Content-Security-Policy": "default-src 'self'; img-src 'self' data:; media-src 'self'; style-src 'self'; "
                               "script-src 'self'; connect-src 'self'; frame-ancestors 'self'; base-uri 'none'; form-action 'self'",
    "X-Content-Type-Options": "nosniff",
    "Referrer-Policy": "no-referrer",
}


class MotionLabServer(ThreadingHTTPServer):
    daemon_threads = True
    stream_max_seconds = media.STREAM_MAX_SECONDS    # an MJPEG connection is closed after this; the page reconnects
    stream_idle_seconds = media.STREAM_IDLE_SECONDS

    def __init__(self, service: Service, port: int, public_dir: Path = PUBLIC_DIR, extra_static: dict | None = None, quiet: bool = False):
        self.service, self.quiet = service, quiet
        self.public_dir = Path(public_dir).resolve()
        self.extra_static = {k: Path(v).resolve() for k, v in (extra_static or {}).items()}   # tests only
        super().__init__((HOST, port), Handler)
        self.port = self.server_address[1]
        self.allowed_hosts = {f"127.0.0.1:{self.port}", f"localhost:{self.port}"}
        self.stopping = threading.Event()           # ends open live streams on shutdown

    def shutdown(self):
        self.stopping.set()
        super().shutdown()


class Handler(BaseHTTPRequestHandler):
    server: MotionLabServer
    server_version = "MotionLab"
    sys_version = ""

    def log_message(self, fmt, *args):   # keep the console readable; no request bodies are logged
        if not self.server.quiet and not self.path.startswith(("/api/status", "/api/live/status")):
            super().log_message(fmt, *args)

    # ------------------------------------------------------------------ plumbing
    def _send(self, status: int, body: bytes, ctype: str, extra: dict | None = None):
        self.send_response(status)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(body)))
        for k, v in {**SECURITY_HEADERS, **(extra or {})}.items():
            self.send_header(k, v)
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(body)

    def _json(self, status: int, data):
        self._send(status, json.dumps(data, ensure_ascii=False).encode("utf-8"), "application/json; charset=utf-8",
                   {"Cache-Control": "no-store"})

    def _error(self, status: int, code: str, message: str, **extra):
        self._json(status, {"ok": False, "code": code, "message": message, **extra})

    def _host_ok(self) -> bool:
        # Blocks DNS-rebinding: only requests addressed to this loopback server are answered.
        return self.headers.get("Host", "") in self.server.allowed_hosts

    def _same_site(self) -> bool:
        """False when the browser says another site embeds this request (Sec-Fetch-Site). Pages on this server send
        same-origin; typing the URL sends none; tools that send no header are allowed (the Host check still applies)."""
        site = self.headers.get("Sec-Fetch-Site")
        return site is None or site.strip().lower() in ("same-origin", "none")

    def _discard_body(self):
        """Reads a small refused body, so closing the socket does not reset the connection before the answer arrives."""
        try:
            length = int(self.headers.get("Content-Length", "0"))
        except ValueError:
            return
        if 0 < length <= MAX_BODY:
            self.rfile.read(length)

    def _read_json(self):
        ctype = self.headers.get("Content-Type", "").split(";")[0].strip().lower()
        if ctype != "application/json":
            # Other sites cannot send application/json cross-origin without a CORS preflight, which this server never grants.
            self._discard_body()
            return None, (HTTPStatus.UNSUPPORTED_MEDIA_TYPE, "bad_content_type", "Send JSON with Content-Type: application/json.")
        origin = self.headers.get("Origin")
        if origin and urlparse(origin).netloc not in self.server.allowed_hosts:
            self._discard_body()
            return None, (HTTPStatus.FORBIDDEN, "bad_origin", "Requests must come from the Motion Lab page on this laptop.")
        try:
            length = int(self.headers.get("Content-Length", "0"))
        except ValueError:
            length = -1
        if length < 0 or length > MAX_BODY:
            return None, (HTTPStatus.REQUEST_ENTITY_TOO_LARGE, "bad_body", "Request body is missing or too large.")
        try:
            body = json.loads(self.rfile.read(length) or b"{}")
        except (json.JSONDecodeError, UnicodeDecodeError):
            return None, (HTTPStatus.BAD_REQUEST, "bad_json", "Request body is not valid JSON.")
        if not isinstance(body, dict):
            return None, (HTTPStatus.BAD_REQUEST, "bad_json", "Request body must be a JSON object.")
        return body, None

    # ------------------------------------------------------------------ GET
    def do_HEAD(self):
        self.do_GET()

    def do_GET(self):
        if not self._host_ok():
            return self._error(HTTPStatus.MISDIRECTED_REQUEST, "bad_host", "Open Motion Lab at http://127.0.0.1.")
        url = urlparse(self.path)
        path, q = url.path, {k: v[0] for k, v in parse_qs(url.query).items()}
        svc = self.server.service
        try:
            if path == "/api/status":
                return self._json(200, svc.status())
            if path == "/api/students":
                return self._json(200, {"students": svc.db.list_students()})
            m = re.fullmatch(r"/api/students/(student_[0-9]{2,6})", path)
            if m:
                return self._json(200, {"student": svc.db.get_student(m.group(1))})
            m = re.fullmatch(r"/api/students/(student_[0-9]{2,6})/recordings", path)
            if m:
                return self._json(200, {"recordings": svc.list_recordings(m.group(1))})
            m = re.fullmatch(r"/api/recordings/([^/]{1,64})/([^/]{1,64})/([^/]{1,64})", path)
            if m and not self._same_site():
                return self._error(403, "cross_site", "Recordings can only be opened from the Motion Lab page on this laptop.")
            if m:
                target = svc.recording_file(*m.groups())
                if target is None:
                    return self._error(404, "not_found", "That recording does not exist.")
                return self._send_file(target, "video/mp4")
            if path == "/api/live/status":
                return self._json(200, svc.live_status())
            if path == "/api/live/stream":
                if not self._same_site():
                    return self._error(403, "cross_site", "The live view can only be opened from the Motion Lab page on this laptop.")
                return self._mjpeg()
            if path == "/api/sessions":
                rows = svc.db.list_sessions(student_id=q.get("studentId") or None, visit_date=q.get("date") or None,
                                            module_id=q.get("moduleId") or None, status=q.get("status") or None,
                                            place=q.get("place") or None)
                return self._json(200, {"sessions": rows})
            m = re.fullmatch(r"/api/sessions/(\d{1,12})", path)
            if m:
                return self._json(200, {"session": svc.db.get_session(int(m.group(1)))})
            if path.startswith("/api/"):
                return self._error(404, "not_found", "Unknown API route.")
        except dbm.NotFound as e:
            return self._error(404, "not_found", str(e))
        return self._static(path)

    def _send_file(self, target: Path, ctype: str):
        """Streams a file in chunks, honouring one HTTP byte range (206) so a <video> can seek; 416 outside the file."""
        try:
            size = target.stat().st_size
        except OSError:
            return self._error(404, "not_found", "That recording does not exist.")
        rng = media.parse_range(self.headers.get("Range"), size)
        if rng == "unsatisfiable":
            return self._send(416, b"", ctype, {"Content-Range": f"bytes */{size}", "Accept-Ranges": "bytes", "Cache-Control": "no-store"})
        first, last = rng if rng else (0, size - 1)
        length = max(0, last - first + 1)
        self.send_response(206 if rng else 200)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(length))
        self.send_header("Accept-Ranges", "bytes")
        self.send_header("Cache-Control", "no-store")
        if rng:
            self.send_header("Content-Range", f"bytes {first}-{last}/{size}")
        for k, v in SECURITY_HEADERS.items():
            self.send_header(k, v)
        self.end_headers()
        if self.command == "HEAD" or length == 0:
            return
        try:
            for block in media.read_chunks(target, first, length):
                self.wfile.write(block)
        except (BrokenPipeError, ConnectionResetError, ConnectionAbortedError):
            self.close_connection = True              # the player stopped reading (seek or page closed)
        except OSError as e:
            self.close_connection = True
            self.log_error("recording read failed: %s", e)

    def _mjpeg(self):
        """multipart/x-mixed-replace stream of Unity's live frames for an <img>. Ends on disconnect, after
        stream_max_seconds, after stream_idle_seconds without a new frame, or when the server stops."""
        svc = self.server.service
        if not svc.editor_mode or not svc.settings.live_view:
            return self._error(409, "live_unavailable", svc.live.status(svc.editor_mode)["reason"])
        self.send_response(200)
        self.send_header("Content-Type", "multipart/x-mixed-replace; boundary=frame")
        self.send_header("Cache-Control", "no-store")
        self.send_header("Connection", "close")
        for k, v in SECURITY_HEADERS.items():
            self.send_header(k, v)
        self.end_headers()
        self.close_connection = True
        if self.command == "HEAD":
            return
        try:
            for jpg in svc.live.frames(self.server.stopping, self.server.stream_max_seconds, self.server.stream_idle_seconds):
                self.wfile.write(b"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: " + str(len(jpg)).encode() +
                                 b"\r\n\r\n" + jpg + b"\r\n")
                self.wfile.flush()
            self.wfile.write(b"--frame--\r\n")
        except (BrokenPipeError, ConnectionResetError, ConnectionAbortedError):
            pass                                       # the operator closed the page or stopped watching

    def _static(self, path: str):
        root, rel = self.server.public_dir, PAGES.get(path, path.lstrip("/"))
        for prefix, extra_root in self.server.extra_static.items():
            if path.startswith(prefix):
                root, rel = extra_root, path[len(prefix):].lstrip("/")
        target = (root / rel).resolve()
        if root not in target.parents or not target.is_file():
            return self._send(404, b"Not found", "text/plain; charset=utf-8")
        ctype = mimetypes.guess_type(target.name)[0] or "application/octet-stream"
        if ctype.startswith("text/") or ctype in ("application/javascript", "image/svg+xml"):
            ctype += "; charset=utf-8"
        self._send(200, target.read_bytes(), ctype, {"Cache-Control": "no-cache"})

    # ------------------------------------------------------------------ POST
    def do_POST(self):
        if not self._host_ok():
            return self._error(HTTPStatus.MISDIRECTED_REQUEST, "bad_host", "Open Motion Lab at http://127.0.0.1.")
        body, err = self._read_json()
        if err:
            return self._error(*err)
        path, svc = urlparse(self.path).path, self.server.service
        try:
            if path == "/api/checkin":
                visit, student_new, visit_new = svc.check_in(body)
                return self._json(201 if visit_new else 200,
                                  {"ok": True, "visit": visit, "studentWasNew": student_new, "visitWasNew": visit_new})

            m = re.fullmatch(r"/api/students/(student_[0-9]{2,6})/concepts", path)
            if m:
                return self._json(200, {"ok": True, "student": svc.set_concepts(m.group(1), body)})

            if path == "/api/vr/launch":
                sid, vid, mid = body.get("sessionId"), body.get("visitId"), body.get("moduleId")
                is_id = lambda v: isinstance(v, int) and not isinstance(v, bool)
                if sid is not None:
                    if not is_id(sid) or vid is not None or mid is not None:
                        return self._error(400, "bad_request", "To retry, send only {\"sessionId\": <number>}.")
                    result = svc.launch(session_id=sid)
                elif vid is not None:
                    if not is_id(vid) or not isinstance(mid, str):
                        return self._error(400, "bad_request", "Send {\"visitId\": <number>, \"moduleId\": \"<lesson id>\"}.")
                    result = svc.launch(visit_id=vid, module_id=mid)
                elif isinstance(mid, str):
                    result = svc.launch(module_id=mid)
                else:
                    return self._error(400, "bad_request", "Send {\"visitId\", \"moduleId\"}, {\"sessionId\"} or {\"moduleId\"}.")
                status = (202 if result["code"] == "starting" else 200) if result["ok"] else _LAUNCH_HTTP.get(result["code"], 502)
                return self._json(status, result)

            m = re.fullmatch(r"/api/sessions/(\d{1,12})/completion", path)
            if m:
                session = svc.set_completion(int(m.group(1)), str(body.get("status", "")), str(body.get("note", "") or ""))
                return self._json(200, {"ok": True, "session": session})

            if path == "/api/exports":
                return self._json(201, {"ok": True, **svc.export_csv()})
        except dbm.ValidationError as e:
            return self._error(400, "invalid", "Please fix the highlighted fields.", errors=e.errors)
        except dbm.NotFound as e:
            return self._error(404, "not_found", str(e))
        except LaunchBusy:
            return self._error(409, "launch_in_progress", "Another launch is already in progress. Wait for it to finish.")
        return self._error(404, "not_found", "Unknown API route.")


# Headset problems are the laptop's fault to fix (409); Android refusing the launch is an upstream failure (502).
_LAUNCH_HTTP = {
    "module_not_configured": 409, "apk_not_installed": 409, "headset_disconnected": 409, "configured_headset_missing": 409,
    "headset_unauthorized": 409, "headset_offline": 409, "multiple_devices": 409, "adb_not_found": 500,
    "launch_failed": 502, "adb_timeout": 504, "adb_failed": 502,
    "scene_not_found": 409, "unity_not_found": 500, "unity_failed": 502,
}
