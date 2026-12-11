using System;
using System.Collections.Generic;
using DistanceTimeGraph.Logic;
using TeachingAndLearning.StudentData;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DistanceTimeGraph
{
    /// WHO IS PLAYING? The class roster as buttons (up to 8) plus PLAY AS GUEST. Built at runtime on the popup's
    /// world-space canvas, so XR rays, the XR Device Simulator and the mouse can all press it. On desktop, keys 1-8
    /// pick a name and 0 plays as a guest. A guest plays the built-in courses and nothing is recorded.
    public class StudentPicker : MonoBehaviour
    {
        public const int MaxShown = 8;

        readonly List<RosterEntry> shown = new List<RosterEntry>();
        Action<RosterEntry> picked;
        bool open;

        public static StudentPicker Create(Transform canvas)
        {
            var root = UiKit.Rect(canvas, "StudentPicker", Vector2.zero, new Vector2(760, 560));
            var p = root.gameObject.AddComponent<StudentPicker>();
            root.gameObject.SetActive(false);
            return p;
        }

        public void Show(IList<RosterEntry> roster, Action<RosterEntry> onPicked)
        {
            picked = onPicked;
            shown.Clear();
            for (int i = 0; i < roster.Count && i < MaxShown; i++) shown.Add(roster[i]);
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);

            var back = UiKit.Panel(transform, "Back", new Color(0.03f, 0.13f, 0.32f, 0.97f), Vector2.zero, new Vector2(760, 560), true, true);
            back.gameObject.AddComponent<Outline>().effectColor = Palette.Cyan.WithAlpha(0.6f);
            UiKit.Panel(transform, "Accent", Palette.Cyan, new Vector2(0, 262), new Vector2(720, 8));
            UiKit.Text(transform, "Title", "WHO IS PLAYING?", 40, Palette.Cyan, new Vector2(0, 218), new Vector2(720, 56), TextAlignmentOptions.Center, true);
            UiKit.Text(transform, "Hint", roster.Count > MaxShown ? $"Showing the first {MaxShown} names of the class list." : "Choose your name so the next lesson is made for you.",
                20, Palette.SoftInk, new Vector2(0, 178), new Vector2(720, 30));

            // Two columns of four.
            for (int i = 0; i < shown.Count; i++)
            {
                var s = shown[i];
                int col = i / 4, row = i % 4;
                var pos = new Vector2(shown.Count <= 4 ? 0 : -180 + col * 360, 112 - row * 84);
                string label = $"{i + 1}.  {(string.IsNullOrEmpty(s.name) ? s.id : s.name)}";
                var b = UiKit.Button(transform, "Student_" + s.id, label, pos, new Vector2(340, 70), Palette.Blue, 24);
                UiKit.OnClick(b, () => Choose(s));
            }
            var guest = UiKit.Button(transform, "Guest", "0.  PLAY AS GUEST", new Vector2(0, -232), new Vector2(380, 64), new Color(0.3f, 0.36f, 0.48f), 22);
            UiKit.OnClick(guest, () => Choose(null));

            gameObject.SetActive(true);
            open = true;
            Dtg.Log($"student picker: {shown.Count} names");
        }

        void Choose(RosterEntry s)
        {
            if (!open) return;
            open = false;
            gameObject.SetActive(false);
            Dtg.Log($"playing as {(s == null ? "guest" : s.id)}");
            picked?.Invoke(s);
        }

        void Update()
        {
            var k = Keyboard.current;
            if (!open || k == null) return;
            if (k.digit0Key.wasPressedThisFrame || k.numpad0Key.wasPressedThisFrame) { Choose(null); return; }
            var digits = new[] { k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key, k.digit5Key, k.digit6Key, k.digit7Key, k.digit8Key };
            var pad = new[] { k.numpad1Key, k.numpad2Key, k.numpad3Key, k.numpad4Key, k.numpad5Key, k.numpad6Key, k.numpad7Key, k.numpad8Key };
            for (int i = 0; i < shown.Count; i++)
                if (digits[i].wasPressedThisFrame || pad[i].wasPressedThisFrame) { Choose(shown[i]); return; }
        }
    }
}
