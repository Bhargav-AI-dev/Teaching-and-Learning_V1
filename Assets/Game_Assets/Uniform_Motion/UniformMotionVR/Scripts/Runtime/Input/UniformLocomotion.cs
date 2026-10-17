using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>One walkable floor area (deck or boardwalk): an oriented rectangle on the ground plane.</summary>
    [Serializable]
    public struct UniformWalkArea
    {
        public Vector3 center;
        public Vector2 halfSize;
        public float yaw;

        public UniformWalkArea(Vector3 c, Vector2 half, float yawDegrees) { center = c; halfSize = half; yaw = yawDegrees; }

        public Vector3 Clamp(Vector3 p)
        {
            Quaternion r = Quaternion.Euler(0f, yaw, 0f);
            Vector3 local = Quaternion.Inverse(r) * (p - center);
            local.x = Mathf.Clamp(local.x, -halfSize.x, halfSize.x);
            local.z = Mathf.Clamp(local.z, -halfSize.y, halfSize.y);
            local.y = 0f;
            Vector3 w = center + r * local;
            w.y = p.y;
            return w;
        }

        public bool Contains(Vector3 p)
        {
            Vector3 c = Clamp(p);
            return (c - p).sqrMagnitude < 1e-6f;
        }
    }

    /// <summary>
    /// VR travel around the arena: smooth move (left stick / WASD) relative to where the head looks, snap or smooth
    /// turn about the head (right stick), and teleport to a pointed floor spot. The player is kept on the walkable
    /// deck and boardwalks. Only the XR Origin moves; assessed motion never depends on it.
    /// </summary>
    public sealed class UniformLocomotion : MonoBehaviour
    {
        [SerializeField] internal Transform origin;
        [SerializeField] internal Transform head;
        [SerializeField] internal UniformWalkArea[] areas = new UniformWalkArea[0];
        [SerializeField] internal float moveSpeed = 1.6f;
        [SerializeField] internal float snapAngle = 45f;
        [SerializeField] internal float smoothTurnSpeed = 90f;
        [SerializeField] internal float deadZone = 0.2f;

        bool snapLatched;

        public bool SmoothTurn { get; set; }
        public bool MovementEnabled { get; set; } = true;
        public Transform Origin => origin;
        public Vector3 HeadFloor { get { Vector3 h = head.position; return new Vector3(h.x, origin.position.y, h.z); } }
        public UniformWalkArea[] Areas => areas;

        public void Move(Vector2 input, float dt)
        {
            if (!MovementEnabled || input.sqrMagnitude < deadZone * deadZone) return;
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 f = head.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) f = origin.forward;
            f.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, f);
            MoveHeadTo(HeadFloor + (f * input.y + r * input.x) * moveSpeed * dt);
        }

        public void Turn(float axis, float dt)
        {
            if (!MovementEnabled) return;
            if (SmoothTurn)
            {
                if (Mathf.Abs(axis) > deadZone) RotateAroundHead(axis * smoothTurnSpeed * dt);
                return;
            }
            if (!snapLatched && Mathf.Abs(axis) > 0.75f) { snapLatched = true; RotateAroundHead(Mathf.Sign(axis) * snapAngle); }
            else if (snapLatched && Mathf.Abs(axis) < 0.3f) snapLatched = false;
        }

        public void RotateAroundHead(float degrees)
        {
            Vector3 pivot = head.position;
            origin.RotateAround(new Vector3(pivot.x, origin.position.y, pivot.z), Vector3.up, degrees);
        }

        /// <summary>Moves the player so the head stands over the given floor point (clamped to walkable areas).</summary>
        public bool TeleportTo(Vector3 point)
        {
            if (!MovementEnabled) return false;
            MoveHeadTo(point);
            return true;
        }

        void MoveHeadTo(Vector3 floorPoint)
        {
            Vector3 c = ClampToAreas(floorPoint);
            Vector3 h = HeadFloor;
            origin.position += new Vector3(c.x - h.x, 0f, c.z - h.z);
        }

        public bool IsWalkable(Vector3 p)
        {
            for (int i = 0; i < areas.Length; i++) if (areas[i].Contains(p)) return true;
            return areas.Length == 0;
        }

        public Vector3 ClampToAreas(Vector3 p)
        {
            if (areas.Length == 0) return p;
            Vector3 best = p;
            float bestD = float.MaxValue;
            for (int i = 0; i < areas.Length; i++)
            {
                Vector3 c = areas[i].Clamp(p);
                float d = (c - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }
    }
}