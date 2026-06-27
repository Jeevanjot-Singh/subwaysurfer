using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Touch-swipe input with a keyboard fallback for in-editor play. Detects one discrete
    /// swipe per gesture (the flag is true for exactly the frame the swipe is recognized).
    /// Implements <see cref="IInputSource"/> so the controller never touches Input directly.
    /// </summary>
    public sealed class SwipeInputSource : MonoBehaviour, IInputSource
    {
        [Tooltip("Minimum gesture distance (in inches) to register as a swipe — DPI-normalized.")]
        [SerializeField] private float _swipeInches = 0.25f;
        [Tooltip("Max gesture time to still count as a swipe (vs. a slow drag).")]
        [SerializeField] private float _maxSwipeTime = 0.5f;

        private Vector2 _startPos;
        private float _startTime;
        private bool _tracking;

        // Latched results, consumed on Poll().
        private bool _l, _r, _u, _d;

        private float SwipePixels => _swipeInches * (Screen.dpi > 0 ? Screen.dpi : 160f);

        private void Update()
        {
            DetectTouch();
#if UNITY_EDITOR || UNITY_STANDALONE
            DetectKeyboard();
#endif
        }

        public InputFrame Poll()
        {
            var frame = new InputFrame(_l, _r, _u, _d);
            _l = _r = _u = _d = false;   // consume
            return frame;
        }

        private void DetectTouch()
        {
            if (Input.touchCount == 0) return;
            var t = Input.GetTouch(0);

            switch (t.phase)
            {
                case TouchPhase.Began:
                    _startPos = t.position;
                    _startTime = Time.unscaledTime;
                    _tracking = true;
                    break;

                case TouchPhase.Ended when _tracking:
                    Resolve(t.position - _startPos, Time.unscaledTime - _startTime);
                    _tracking = false;
                    break;

                case TouchPhase.Canceled:
                    _tracking = false;
                    break;
            }
        }

        private void Resolve(Vector2 delta, float duration)
        {
            if (duration > _maxSwipeTime) return;
            if (delta.magnitude < SwipePixels) return;

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                if (delta.x > 0) _r = true; else _l = true;
            }
            else
            {
                if (delta.y > 0) _u = true; else _d = true;
            }
        }

        private void DetectKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)  || Input.GetKeyDown(KeyCode.A)) _l = true;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) _r = true;
            if (Input.GetKeyDown(KeyCode.UpArrow)    || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) _u = true;
            if (Input.GetKeyDown(KeyCode.DownArrow)  || Input.GetKeyDown(KeyCode.S)) _d = true;
        }
    }
}
