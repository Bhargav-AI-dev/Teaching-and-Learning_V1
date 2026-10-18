// DesktopRig: optional mouse + keyboard mode. Walk the whole warehouse with WASD / arrow keys (Shift = faster, Q/E turn),
// right-mouse drag looks around, middle-click levels the view, Home returns to the station. A CharacterController keeps
// you out of racks, walls, belts and bins. Keys: 1-5 speeds, Tab belt, Space START, R restart, Esc menu, H help.
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpeedParcelSort
{
    [RequireComponent(typeof(CharacterController))]
    public class DesktopRig : MonoBehaviour
    {
        public Camera cam;
        public MouseHandInput hand;
        public Vector3 eye = new Vector3(0f, 1.58f, -0.15f);
        public float fieldOfView = 68f;
        public float defaultLookDown = 10f;
        public float sensitivity = 0.15f;
        public float walkSpeed = 1.6f, runSpeed = 3.2f, turnSpeed = 90f;
        public bool readKeyboard = true;

        CharacterController body;
        float yaw, lookDown, fallSpeed;
        bool placed;

        void Awake() { body = GetComponent<CharacterController>(); }

        void OnEnable()
        {
            if (!placed) { ReturnToStation(); placed = true; }
            Apply();
        }

        public void ReturnToStation()
        {
            if (!body) body = GetComponent<CharacterController>();
            body.enabled = false;
            transform.position = new Vector3(eye.x, 0f, eye.z);
            body.enabled = true;
            yaw = 0f; lookDown = defaultLookDown;
            Apply();
        }

        public void Recentre() { lookDown = defaultLookDown; Apply(); }

        void Apply()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (!cam) return;
            cam.transform.localPosition = new Vector3(0f, eye.y, 0f);
            cam.transform.localRotation = Quaternion.Euler(lookDown, 0f, 0f);
            cam.fieldOfView = fieldOfView;
        }

        void Update()
        {
            var m = Mouse.current;
            var k = Keyboard.current;
            if (m != null)
            {
                if (m.rightButton.isPressed)
                {
                    Vector2 d = m.delta.ReadValue();
                    yaw += d.x * sensitivity;
                    lookDown = Mathf.Clamp(lookDown - d.y * sensitivity, -40f, 60f);
                }
                if (m.middleButton.wasPressedThisFrame) Recentre();
            }
            if (k != null)
            {
                Vector2 mv = Vector2.zero;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) mv.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) mv.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) mv.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) mv.x -= 1f;
                if (k.qKey.isPressed) yaw -= turnSpeed * Time.deltaTime;
                if (k.eKey.isPressed) yaw += turnSpeed * Time.deltaTime;
                if (k.homeKey.wasPressedThisFrame) ReturnToStation();
                float speed = k.leftShiftKey.isPressed ? runSpeed : walkSpeed;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(mv.x, 0f, mv.y);
                if (dir.sqrMagnitude > 1f) dir.Normalize();
                fallSpeed = body.isGrounded ? -1f : fallSpeed - 9.81f * Time.deltaTime;
                if (body.enabled) body.Move((dir * speed + Vector3.up * fallSpeed) * Time.deltaTime);
            }
            Apply();

            if (!readKeyboard || k == null) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) gm.KeySpeed(0);
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) gm.KeySpeed(1);
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) gm.KeySpeed(2);
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) gm.KeySpeed(3);
            if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) gm.KeySpeed(4);
            if (k.tabKey.wasPressedThisFrame) gm.ToggleActiveBelt();
            if (k.spaceKey.wasPressedThisFrame) gm.PressStart();
            if (k.rKey.wasPressedThisFrame) gm.RestartLevel();
            if (k.escapeKey.wasPressedThisFrame) gm.GoMenu();
            if (k.hKey.wasPressedThisFrame) gm.ToggleHelp();
        }
    }
}