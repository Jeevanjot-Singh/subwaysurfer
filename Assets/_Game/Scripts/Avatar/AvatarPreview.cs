using Game.Core;
using UnityEngine;

namespace Game.Avatar
{
    /// <summary>
    /// Rotates the avatar on its pedestal for the creator preview: a gentle idle spin, optional
    /// drag-to-rotate, and a quick "try-on" 360° flourish when a new item is applied
    /// (<see cref="AvatarTryOnSpin"/>). Dynamic lighting is a Light the artist parents under the
    /// pedestal; this only drives rotation.
    /// </summary>
    public sealed class AvatarPreview : MonoBehaviour
    {
        [SerializeField] private float _idleSpeed = 12f;        // deg/sec
        [SerializeField] private float _dragSensitivity = 0.3f;
        [SerializeField] private float _spinSpeed = 540f;       // try-on flourish

        private float _spinRemaining;
        private bool _dragging;
        private float _lastDragX;

        private void OnEnable()  => EventBus.Subscribe<AvatarTryOnSpin>(OnTryOn);
        private void OnDisable() => EventBus.Unsubscribe<AvatarTryOnSpin>(OnTryOn);

        private void OnTryOn(AvatarTryOnSpin _) => _spinRemaining = 360f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_spinRemaining > 0f)
            {
                float step = Mathf.Min(_spinRemaining, _spinSpeed * dt);
                transform.Rotate(Vector3.up, -step, Space.World);
                _spinRemaining -= step;
                return;
            }

            if (HandleDrag()) return;
            transform.Rotate(Vector3.up, -_idleSpeed * dt, Space.World);
        }

        private bool HandleDrag()
        {
            if (Input.GetMouseButtonDown(0)) { _dragging = true; _lastDragX = Input.mousePosition.x; }
            if (Input.GetMouseButtonUp(0)) _dragging = false;
            if (!_dragging) return false;

            float delta = Input.mousePosition.x - _lastDragX;
            _lastDragX = Input.mousePosition.x;
            transform.Rotate(Vector3.up, -delta * _dragSensitivity, Space.World);
            return true;
        }
    }
}
