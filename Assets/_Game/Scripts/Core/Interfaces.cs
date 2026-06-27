using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Abstracts time so gameplay can be unit-tested deterministically and so slow-motion
    /// (revive) is a first-class concept rather than scattered Time.timeScale writes.
    /// </summary>
    public interface IClock
    {
        float DeltaTime { get; }       // scaled by current timescale (affected by slow-mo / pause)
        float UnscaledDeltaTime { get; }
        float Time { get; }
        float TimeScale { get; set; }
    }

    public sealed class UnityClock : IClock
    {
        public float DeltaTime => UnityEngine.Time.deltaTime;
        public float UnscaledDeltaTime => UnityEngine.Time.unscaledDeltaTime;
        public float Time => UnityEngine.Time.time;
        public float TimeScale
        {
            get => UnityEngine.Time.timeScale;
            set => UnityEngine.Time.timeScale = value;
        }
    }

    /// <summary>
    /// Discrete per-frame intent produced by an input source. Decouples the controller from
    /// touch/mouse/keyboard specifics so it can be driven by a test harness or replay system.
    /// </summary>
    public readonly struct InputFrame
    {
        public readonly bool SwipeLeft;
        public readonly bool SwipeRight;
        public readonly bool SwipeUp;
        public readonly bool SwipeDown;

        public InputFrame(bool left, bool right, bool up, bool down)
        {
            SwipeLeft = left; SwipeRight = right; SwipeUp = up; SwipeDown = down;
        }

        public bool Any => SwipeLeft || SwipeRight || SwipeUp || SwipeDown;
    }

    public interface IInputSource
    {
        /// <summary>Polls and consumes this frame's gestures. Call exactly once per Update.</summary>
        InputFrame Poll();
    }

    /// <summary>Drives visual character animation. Implemented by an Animator-backed driver, and
    /// trivially mockable in tests so the controller's state logic can be verified in isolation.</summary>
    public interface IAnimationDriver
    {
        void SetRunning(bool running);
        void PlayJump(bool doubleJump);
        void PlayLand();
        void SetSliding(bool sliding);
        void PlayStumble();
        void PlayKnockdown(Vector3 impulse);
        void SetSpeed01(float normalizedSpeed);   // for blend-tree run-cycle speed
        void SetLaneTilt(float tiltNormalized);    // -1..1 lean during lane changes
    }
}
