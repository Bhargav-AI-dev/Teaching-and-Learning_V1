using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace DistanceDisplacement
{
    /// <summary>
    /// No headset: WASD walk (2 m/s), right-mouse drag (or arrow keys) to look, click to select, keys 1-4 for
    /// A-D, Enter/Space for the highlighted panel button, hold G to auto-walk along the active path.
    /// </summary>
    public sealed class DesktopFallbackRig : MonoBehaviour
    {
        public Camera eye;
        public Transform cameraOffset;
        public DDGameManager game;
        public List<GameObject> controllerRoots = new List<GameObject>();
        public float desktopEyeHeight = 1.6f;
        public float walkSpeed = 2.0f;
        public float lookSpeed = 0.12f;
        public float startPitch = 12f;
        public bool locked;
        TrackedPoseDriver poseDriver;
        AnswerButton hovered;
        bool configured, wasTracked;
        float yaw, pitch;

        public bool AutoWalkHeld => !DDXRRigSetup.IsXR && Keyboard.current != null && Keyboard.current.gKey.isPressed;

        void Awake()
        {
            if (eye != null) poseDriver = eye.GetComponent<TrackedPoseDriver>();
            yaw = transform.eulerAngles.y;
            pitch = startPitch;
        }

        void Update()
        {
            bool tracked = XRSettings.isDeviceActive;
            if (!configured || tracked != wasTracked)
            {
                configured = true;
                wasTracked = tracked;
                if (poseDriver != null) poseDriver.enabled = tracked;
                foreach (var c in controllerRoots) if (c != null) c.SetActive(tracked);
                if (!tracked)
                {
                    if (cameraOffset != null) cameraOffset.localPosition = Vector3.up * desktopEyeHeight;
                    eye.transform.localPosition = Vector3.zero;
                    ApplyLook();
                }
            }
            if (tracked) return;
            if (Mouse.current != null) MouseControls();
            if (Keyboard.current != null) KeyboardControls();
        }

        public void ResetLook(float newYaw)
        {
            yaw = newYaw;
            pitch = startPitch;
            if (!DDXRRigSetup.IsXR) ApplyLook();
        }

        void ApplyLook()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (eye != null) eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void MouseControls()
        {
            var mouse = Mouse.current;
            if (mouse.rightButton.isPressed)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * lookSpeed;
                pitch = Mathf.Clamp(pitch - d.y * lookSpeed, -70f, 70f);
                ApplyLook();
            }
            var target = Pick(mouse.position.ReadValue());
            if (target != hovered)
            {
                if (hovered != null) hovered.SetHovered(false);
                hovered = target;
                if (hovered != null) hovered.SetHovered(true);
            }
            if (target != null && mouse.leftButton.wasPressedThisFrame) target.Press();
        }

        AnswerButton Pick(Vector2 screen)
        {
            if (eye == null) return null;
            var hits = Physics.RaycastAll(eye.ScreenPointToRay(screen), 300f, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var b = hit.collider.GetComponentInParent<AnswerButton>();
                if (b != null && b.isActiveAndEnabled) return b;
                if (!hit.collider.isTrigger) break;
            }
            return null;
        }

        void KeyboardControls()
        {
            var k = Keyboard.current;
            float turn = (k.rightArrowKey.isPressed ? 1f : 0f) - (k.leftArrowKey.isPressed ? 1f : 0f);
            float tilt = (k.downArrowKey.isPressed ? 1f : 0f) - (k.upArrowKey.isPressed ? 1f : 0f);
            if (turn != 0f || tilt != 0f)
            {
                yaw += turn * 90f * Time.deltaTime;
                pitch = Mathf.Clamp(pitch + tilt * 60f * Time.deltaTime, -70f, 70f);
                ApplyLook();
            }
            var move = new Vector3((k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f), 0f, (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f));
            if (!locked && move.sqrMagnitude > 0f)
                transform.position += Quaternion.Euler(0f, yaw, 0f) * move.normalized * walkSpeed * Time.deltaTime;
            if (game == null) return;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) game.OnNumberKey(0);
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) game.OnNumberKey(1);
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) game.OnNumberKey(2);
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) game.OnNumberKey(3);
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) game.OnConfirmKey();
        }

        void OnDisable() { if (hovered != null) hovered.SetHovered(false); }
    }
}
