using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// The lessons use the Quest controllers only (no hand tracking). When the Quest is in hand-tracking mode it sends no controller
    /// to the PC, so the controllers, their rays and every button press silently disappear. This logs controller connects and
    /// disconnects and, while the headset is on but no controller has been seen for a moment, shows a note in front of the player.
    /// </summary>
    public sealed class QuestControllerPrompt : MonoBehaviour
    {
        const float Delay = 2f;
        const string Message = "PICK UP YOUR QUEST CONTROLLERS\n\nThis lesson uses the controllers, not your hands.\nIf they do not appear, press a button on each controller.";

        float missingFor;
        bool hadLeft, hadRight;
        TextMeshPro note;

        static bool Present(XRController c) { return c != null && c.added; }

        void Update()
        {
            bool left = Present(XRController.leftHand), right = Present(XRController.rightHand);
            if (left != hadLeft) Debug.Log("[VR Launch] Left Quest controller " + (left ? "connected." : "lost (put down, asleep, or the Quest switched to hand tracking)."));
            if (right != hadRight) Debug.Log("[VR Launch] Right Quest controller " + (right ? "connected." : "lost (put down, asleep, or the Quest switched to hand tracking)."));
            hadLeft = left; hadRight = right;

            bool none = XRSettings.isDeviceActive && !left && !right;
            missingFor = none ? missingFor + Time.unscaledDeltaTime : 0f;
            Show(missingFor > Delay);
        }

        void Show(bool on)
        {
            var cam = Camera.main;
            if (on && cam != null && (note == null || note.transform.parent != cam.transform)) Build(cam.transform);
            if (note != null) note.gameObject.SetActive(on);
        }

        // TextMeshPro, not TextMesh: its shaders draw in both eyes with single-pass instanced rendering
        void Build(Transform head)
        {
            if (note != null) Destroy(note.gameObject);
            var go = new GameObject("Controller Prompt");
            go.transform.SetParent(head, false);
            go.transform.localPosition = new Vector3(0f, -0.05f, 1.2f);
            note = go.AddComponent<TextMeshPro>();
            note.text = Message;
            note.fontSize = 0.6f;
            note.rectTransform.sizeDelta = new Vector2(1.4f, 0.5f);
            note.alignment = TextAlignmentOptions.Center;
            note.color = new Color(1f, 0.85f, 0.2f);
        }
    }
}
