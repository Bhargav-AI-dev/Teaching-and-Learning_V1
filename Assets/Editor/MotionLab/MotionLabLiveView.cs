using System;
using System.Collections;
using System.IO;
using System.Threading;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace TeachingAndLearning.MotionLab.EditorTools
{
    /// <summary>
    /// Live view for the Motion Lab operator page: while a lesson launched from Motion Lab plays (student or guest),
    /// a small JPEG of the Game view (the headset's mirror view) is written to Library/MotionLab/live/frame.jpg with
    /// live/live.json {seq, width, height, atUnixMs, playing}. Motion Lab turns them into an MJPEG stream on 127.0.0.1.
    /// The frame is captured at the end of the frame, scaled down on the GPU and read back asynchronously
    /// (AsyncGPUReadback); JPEG encoding and the file writes run on a worker thread, so the VR frame never waits.
    /// At most one picture is in flight; at liveFps (default 10) the cost is one small blit and readback per 100 ms.
    /// Lives in the Editor assembly (like the Unity Recorder's own components), so player builds never contain it.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class MotionLabLiveView : MonoBehaviour
    {
        const int JpegQuality = 70;
        static readonly string LiveDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "MotionLab", "live"));

        static MotionLabLiveView instance;
        int fps = 10, width = 960;
        RenderTexture full, small;
        float nextAt;
        int seq;
        volatile bool inFlight;
        volatile bool stopped;

        [InitializeOnLoadMethod]
        static void Hook()
        {
            if (Application.isBatchMode) return;
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.EnteredPlayMode)
                    Apply(MotionLabRecorder.ParseMedia(SessionState.GetString(MotionLabRecorder.ActiveMediaKey, "")));
                if (change == PlayModeStateChange.ExitingPlayMode || change == PlayModeStateChange.EnteredEditMode)
                    WriteInfo(new Info { seq = 0, playing = false, atUnixMs = NowMs });
            };
        }

        /// <summary>Starts, reconfigures or stops the live picture for the lesson now playing. m == null: not a Motion Lab launch.</summary>
        internal static void Apply(MotionLabRecorder.Media m)
        {
            try
            {
                if (!EditorApplication.isPlaying) return;
                bool on = m != null && m.liveView;
                if (!on)
                {
                    if (instance != null) Destroy(instance.gameObject);
                    return;
                }
                if (instance == null)
                {
                    var go = new GameObject("Motion Lab live view") { hideFlags = HideFlags.HideInHierarchy | HideFlags.NotEditable };
                    DontDestroyOnLoad(go);                  // follows the lesson across scenes; gone when Play mode ends
                    instance = go.AddComponent<MotionLabLiveView>();
                }
                instance.fps = Mathf.Clamp(m.liveFps > 0 ? m.liveFps : 10, 1, 30);
                instance.width = Mathf.Clamp(m.liveWidth > 0 ? m.liveWidth : 960, 160, 1920);
            }
            catch (Exception e) { Debug.LogWarning($"[Motion Lab] live view: {e.Message}"); }
        }

        IEnumerator Start()
        {
            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                Debug.LogWarning("[Motion Lab] live view is off: this graphics device does not support AsyncGPUReadback.");
                yield break;
            }
            Directory.CreateDirectory(LiveDir);
            var endOfFrame = new WaitForEndOfFrame();
            while (true)
            {
                yield return endOfFrame;
                try { Capture(); }
                catch (Exception e)
                {
                    inFlight = false;
                    Debug.LogWarning($"[Motion Lab] live view frame skipped: {e.Message}");
                    nextAt = Time.unscaledTime + 2f;
                }
            }
        }

        void Capture()
        {
            if (inFlight || Time.unscaledTime < nextAt) return;
            int sw = Screen.width, sh = Screen.height;           // the Game view's size while playing in the Editor
            if (sw < 2 || sh < 2) return;
            nextAt = Time.unscaledTime + 1f / fps;
            int w = Mathf.Min(width, sw) & ~1;
            int h = Mathf.Max(2, Mathf.RoundToInt(w * (float)sh / sw) & ~1);
            full = Ensure(full, sw, sh);
            small = Ensure(small, w, h);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(full);   // the same back buffer the Recorder captures; read-only
            Graphics.Blit(full, small);
            inFlight = true;
            AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, OnReadback);
        }

        static RenderTexture Ensure(RenderTexture rt, int w, int h)
        {
            if (rt != null && rt.width == w && rt.height == h) return rt;
            if (rt != null) { rt.Release(); Destroy(rt); }
            var created = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "MotionLab live view" };
            created.Create();
            return created;
        }

        void OnReadback(AsyncGPUReadbackRequest req)
        {
            if (stopped || this == null || req.hasError) { inFlight = false; return; }
            byte[] pixels;
            int w = req.width, h = req.height;
            try
            {
                NativeArray<byte> data = req.GetData<byte>();
                pixels = data.ToArray();                          // copied now: the native buffer is only valid in this callback
            }
            catch (Exception) { inFlight = false; return; }
            // The captured Game view is upside down where the GPU's texture origin is the top left (D3D, Vulkan, Metal).
            bool flip = SystemInfo.graphicsUVStartsAtTop;
            int number = ++seq;
            ThreadPool.QueueUserWorkItem(_ => Encode(pixels, w, h, flip, number));
        }

        void Encode(byte[] pixels, int w, int h, bool flip, int number)
        {
            try
            {
                if (flip) FlipRows(pixels, w * 4, h);
                byte[] jpg = ImageConversion.EncodeArrayToJPG(pixels, GraphicsFormat.R8G8B8A8_UNorm, (uint)w, (uint)h, 0, JpegQuality);
                // Checked under the write lock: once OnDestroy has written playing:false, no late frame can follow it.
                lock (WriteLock)
                {
                    if (stopped) return;
                    if (!WriteAtomic(Path.Combine(LiveDir, "frame.jpg"), jpg)) return;   // Motion Lab is reading it: next frame
                    WriteInfo(new Info { seq = number, width = w, height = h, atUnixMs = NowMs, playing = true });
                }
            }
            catch (Exception) { /* a skipped frame is harmless; the next one replaces it */ }
            finally { inFlight = false; }
        }

        static void FlipRows(byte[] pixels, int stride, int h)
        {
            var row = new byte[stride];
            for (int top = 0, bottom = h - 1; top < bottom; top++, bottom--)
            {
                Buffer.BlockCopy(pixels, top * stride, row, 0, stride);
                Buffer.BlockCopy(pixels, bottom * stride, pixels, top * stride, stride);
                Buffer.BlockCopy(row, 0, pixels, bottom * stride, stride);
            }
        }

        void OnDestroy()
        {
            lock (WriteLock) stopped = true;   // waits for a frame being written right now
            if (instance == this) instance = null;
            if (full != null) { full.Release(); Destroy(full); }
            if (small != null) { small.Release(); Destroy(small); }
            WriteInfo(new Info { seq = 0, playing = false, atUnixMs = NowMs });
        }

        struct Info { public int seq; public int width; public int height; public long atUnixMs; public bool playing; }

        static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        /// <summary>live.json; also called from the encoding thread, so the JSON is built by hand (numbers and a bool only).</summary>
        static void WriteInfo(Info info)
        {
            try
            {
                Directory.CreateDirectory(LiveDir);
                string json = "{\"seq\":" + info.seq + ",\"width\":" + info.width + ",\"height\":" + info.height +
                              ",\"atUnixMs\":" + info.atUnixMs + ",\"playing\":" + (info.playing ? "true" : "false") + "}";
                WriteAtomic(Path.Combine(LiveDir, "live.json"), System.Text.Encoding.UTF8.GetBytes(json));
            }
            catch (Exception) { /* the operator page shows the live view as unavailable */ }
        }

        static readonly object WriteLock = new object();

        /// <summary>Writes path through a temporary file so readers never see half a file. False if it is in use.</summary>
        static bool WriteAtomic(string path, byte[] bytes)
        {
            lock (WriteLock)
            {
                string tmp = path + ".tmp";
                try
                {
                    File.WriteAllBytes(tmp, bytes);
                    if (File.Exists(path)) File.Replace(tmp, path, null);
                    else File.Move(tmp, path);
                    return true;
                }
                catch (IOException) { return false; }
                catch (UnauthorizedAccessException) { return false; }
            }
        }
    }
}
