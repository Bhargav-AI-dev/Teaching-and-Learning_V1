using System;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR
{
    /// <summary>Plays the last recorded run on separate ghost objects; the live ball and target are never moved.</summary>
    public sealed class UniformReplayController : MonoBehaviour
    {
        [SerializeField] internal UniformReplayRecorder recorder;
        [SerializeField] internal Transform ghostBall;
        [SerializeField] internal UniformTargetView ghostTarget;
        [SerializeField] internal float playbackSpeed = 1f;
        [SerializeField] internal float endHold = 0.6f;

        float time;
        bool playing;
        bool paused;
        Action onDone;

        public bool IsPlaying => playing;

        public bool Play(Action done)
        {
            Stop();
            if (recorder == null || recorder.Count == 0) { done?.Invoke(); return false; }
            onDone = done;
            time = 0f;
            playing = true;
            Apply();
            return true;
        }

        public void SetPaused(bool value) { paused = value; }

        public void Stop()
        {
            playing = false;
            if (ghostBall != null) ghostBall.gameObject.SetActive(false);
            if (ghostTarget != null) ghostTarget.SetState(UniformTargetVisualState.Hidden);
        }

        void Update()
        {
            if (!playing || paused) return;
            time += Time.deltaTime * playbackSpeed;
            Apply();
            if (time >= recorder.Duration + endHold)
            {
                var done = onDone;
                onDone = null;
                Stop();
                done?.Invoke();
            }
        }

        void Apply()
        {
            if (!recorder.TrySample(Mathf.Min(time, recorder.Duration), out var s)) return;
            if (ghostBall != null)
            {
                if (ghostBall.gameObject.activeSelf != s.BallVisible) ghostBall.gameObject.SetActive(s.BallVisible);
                ghostBall.position = s.Ball;
            }
            if (ghostTarget != null)
            {
                ghostTarget.SetState(s.TargetVisible ? UniformTargetVisualState.Ghost : UniformTargetVisualState.Hidden);
                ghostTarget.transform.position = s.Target;
            }
        }
    }
}