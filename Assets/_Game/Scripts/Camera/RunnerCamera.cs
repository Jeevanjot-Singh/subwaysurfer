using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.GameCamera
{
    /// <summary>
    /// Third-person chase camera with a spring arm. The arm is sphere-cast from the pivot toward
    /// the desired camera position so geometry can't clip through the lens. FOV widens with speed
    /// for a sense of acceleration, and impacts/near-misses add Perlin-noise shake (smooth, not
    /// jittery). Reacts entirely to bus events — it holds no reference to gameplay managers.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RunnerCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _pivotOffset = new(0f, 1.4f, 0f);
        [SerializeField] private Vector3 _armOffset = new(0f, 0.6f, -6f); // local: up + behind

        [Header("Follow")]
        [Tooltip("Position smoothing time (smaller = snappier).")]
        [SerializeField] private float _followDamp = 0.12f;
        [SerializeField] private float _lookDamp = 0.1f;

        [Header("Anti-clip")]
        [SerializeField] private LayerMask _collisionMask = ~0;
        [SerializeField] private float _cameraRadius = 0.3f;

        [Header("Dynamic FOV")]
        [SerializeField] private GameConfigSO _gameConfig;
        [SerializeField] private float _fovAtBase = 65f;
        [SerializeField] private float _fovAtMax = 85f;
        [SerializeField] private float _fovDamp = 0.25f;

        [Header("Shake")]
        [SerializeField] private float _nearMissShake = 0.15f;
        [SerializeField] private float _hitShake = 0.6f;
        [SerializeField] private float _shakeFrequency = 18f;
        [SerializeField] private float _shakeDecay = 2.5f;

        private Camera _cam;
        private Vector3 _posVel;       // SmoothDamp scratch
        private float _fovVel;
        private float _shakeAmplitude;
        private float _seedX, _seedY;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _seedX = 0.137f; _seedY = 0.911f; // fixed seeds (Random unavailable to keep deterministic)
            if (_gameConfig != null) _cam.fieldOfView = _fovAtBase;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<NearMiss>(OnNearMiss);
            EventBus.Subscribe<PlayerHit>(OnHit);
            EventBus.Subscribe<PlayerKnockdown>(OnKnockdown);
            EventBus.Subscribe<SpeedChanged>(OnSpeed);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NearMiss>(OnNearMiss);
            EventBus.Unsubscribe<PlayerHit>(OnHit);
            EventBus.Unsubscribe<PlayerKnockdown>(OnKnockdown);
            EventBus.Unsubscribe<SpeedChanged>(OnSpeed);
        }

        public void SetTarget(Transform target) => _target = target;

        /// <summary>Composition-root / bootstrap injection.</summary>
        public void Bind(Transform target, GameConfigSO gameConfig, LayerMask collisionMask)
        {
            _target = target; _gameConfig = gameConfig; _collisionMask = collisionMask;
        }

        private float _targetFov;
        private void OnSpeed(SpeedChanged e)
        {
            if (_gameConfig == null) return;
            float t = _gameConfig.NormalizedSpeed(e.Speed);
            _targetFov = Mathf.Lerp(_fovAtBase, _fovAtMax, t);
        }

        private void OnNearMiss(NearMiss _) => AddShake(_nearMissShake);
        private void OnHit(PlayerHit _)     => AddShake(_hitShake);
        private void OnKnockdown(PlayerKnockdown _) => AddShake(_hitShake * 1.5f);

        private void AddShake(float amount) => _shakeAmplitude = Mathf.Max(_shakeAmplitude, amount);

        private void LateUpdate()
        {
            if (_target == null) return;

            // Use unscaled time so slow-mo (revive) doesn't freeze the camera follow feel.
            float dt = Time.unscaledDeltaTime;

            Vector3 pivot = _target.position + _pivotOffset;
            Vector3 desired = pivot + _target.TransformVector(_armOffset);

            // Spring arm: cast from pivot toward desired, pull in on hit so we never clip.
            Vector3 dir = desired - pivot;
            float dist = dir.magnitude;
            if (dist > 0.001f &&
                Physics.SphereCast(pivot, _cameraRadius, dir.normalized, out var hit, dist, _collisionMask, QueryTriggerInteraction.Ignore))
            {
                desired = pivot + dir.normalized * (hit.distance - _cameraRadius * 0.5f);
            }

            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _posVel, _followDamp, Mathf.Infinity, dt);
            smoothed += ComputeShake(dt);
            transform.position = smoothed;

            // Look at the pivot with a touch of damping.
            Quaternion lookRot = Quaternion.LookRotation((pivot - transform.position).normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 1f - Mathf.Exp(-dt / Mathf.Max(0.0001f, _lookDamp)));

            // Dynamic FOV.
            if (_gameConfig != null)
                _cam.fieldOfView = Mathf.SmoothDamp(_cam.fieldOfView, Mathf.Max(_targetFov, _fovAtBase), ref _fovVel, _fovDamp, Mathf.Infinity, dt);
        }

        private Vector3 ComputeShake(float dt)
        {
            if (_shakeAmplitude <= 0.0001f) return Vector3.zero;
            float t = Time.unscaledTime * _shakeFrequency;
            // Perlin in [-1,1], smooth and continuous (no per-frame random pops).
            float x = (Mathf.PerlinNoise(_seedX, t) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(_seedY, t) - 0.5f) * 2f;
            _shakeAmplitude = Mathf.MoveTowards(_shakeAmplitude, 0f, _shakeDecay * dt);
            return transform.right * x * _shakeAmplitude + transform.up * y * _shakeAmplitude;
        }
    }
}
