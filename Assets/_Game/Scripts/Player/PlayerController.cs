using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Physics-perfect endless-runner controller. The player moves forward through the world
    /// (the world does not scroll past a stationary player), switching between 3 lanes, jumping,
    /// and sliding. Vertical motion uses a derived gravity so the arc is exactly tunable, plus
    /// apex hang-time, coyote time, and jump buffering for a tight-but-forgiving feel.
    ///
    /// Movement state is deliberately readable in isolation: dependencies (<see cref="IClock"/>,
    /// <see cref="IInputSource"/>, <see cref="IAnimationDriver"/>) are injectable so the state
    /// machine can be exercised in play-mode tests with mocks. Call <see cref="Initialize"/> to
    /// inject; otherwise sensible Unity defaults are auto-wired in Awake.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerConfigSO _config;
        [SerializeField] private GameConfigSO _gameConfig;

        private CharacterController _cc;
        private IClock _clock;
        private IInputSource _input;
        private IAnimationDriver _anim;

        // ---- Lane state ----
        private int _currentLane = 1;             // 0=left, 1=center, 2=right
        private float _laneStartX, _laneTargetX;
        private float _laneChangeElapsed;
        private bool _changingLane;

        // ---- Vertical state ----
        private float _verticalVelocity;
        private int _jumpsUsed;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _apexHangRemaining;
        private bool _wasGrounded;

        // ---- Slide state ----
        private bool _sliding;
        private float _slideElapsed;

        // ---- Forward motion ----
        private float _distance;
        private float _lastReportedSpeed;
        private bool _controlEnabled;

        /// <summary>External speed multiplier (Speed-Boost powerup, etc.). 1 = normal.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        // ---- Powerup override hooks (don't mutate the shared config asset) ----
        /// <summary>Enables double-jump for the duration of a Super-Jump powerup.</summary>
        public bool DoubleJumpOverride { get; set; }
        /// <summary>Hoverboard speeds up lane changes; 1 = normal, >1 = faster.</summary>
        public float LaneSpeedMultiplier { get; set; } = 1f;
        /// <summary>Jetpack: when true the player holds a fixed altitude instead of obeying gravity.</summary>
        public bool Flying { get; set; }
        public float FlyHeight { get; set; } = 3.5f;
        /// <summary>Super-Jump: scales jump height for limited uses. 1 = normal.</summary>
        public float JumpHeightMultiplier { get; set; } = 1f;

        private bool DoubleJumpAllowed => _config.DoubleJumpUnlocked || DoubleJumpOverride;

        /// <summary>Total meters traveled this run. Drives speed ramp + distance score.</summary>
        public float Distance => _distance;
        public int CurrentLane => _currentLane;
        public bool IsSliding => _sliding;
        public bool IsGrounded => _cc.isGrounded || _coyoteTimer > 0f;

        public float CurrentSpeed =>
            _gameConfig.SpeedAtDistance(_distance) * SpeedMultiplier;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _clock ??= new UnityClock();
            _input ??= GetComponent<IInputSource>();
            _anim  ??= GetComponent<IAnimationDriver>() ?? NullAnimationDriver.Instance;
            ApplyStandingCollider();
        }

        /// <summary>Dependency injection seam for tests / composition root.</summary>
        public void Initialize(IClock clock, IInputSource input, IAnimationDriver anim,
                               PlayerConfigSO config, GameConfigSO gameConfig)
        {
            _clock = clock; _input = input; _anim = anim;
            _config = config; _gameConfig = gameConfig;
        }

        private void OnEnable()  => EventBus.Subscribe<GameStateChanged>(OnGameStateChanged);
        private void OnDisable() => EventBus.Unsubscribe<GameStateChanged>(OnGameStateChanged);

        private void OnGameStateChanged(GameStateChanged e)
        {
            _controlEnabled = e.Current == GameState.Running;
            if (e.Current == GameState.Running && e.Previous == GameState.Countdown)
                ResetForRun();
        }

        public void ResetForRun()
        {
            _currentLane = 1;
            _verticalVelocity = 0f;
            _jumpsUsed = 0;
            _sliding = false;
            _distance = 0f;
            transform.position = new Vector3(LaneX(1), transform.position.y, transform.position.z);
            ApplyStandingCollider();
            _anim.SetRunning(true);
        }

        private void Update()
        {
            if (!_controlEnabled || _config == null || _gameConfig == null) return;

            float dt = _clock.DeltaTime;
            var frame = _input.Poll();

            UpdateGroundState(dt);
            HandleLaneInput(frame);
            HandleSlide(frame, dt);
            HandleJump(frame, dt);

            Vector3 delta = ComposeMovement(dt);
            _cc.Move(delta);

            UpdateAnimation();
            ReportSpeed();
        }

        // ---- Ground / coyote -------------------------------------------------------------------

        private void UpdateGroundState(float dt)
        {
            bool grounded = _cc.isGrounded;

            if (grounded)
            {
                _coyoteTimer = _config.CoyoteTime;
                if (_verticalVelocity < 0f) _verticalVelocity = -2f; // keep snapped to ground
                if (!_wasGrounded)
                {
                    _jumpsUsed = 0;
                    _anim.PlayLand();
                    EventBus.Publish(new PlayerLanded());
                }
            }
            else
            {
                _coyoteTimer -= dt;
            }

            _wasGrounded = grounded;
        }

        // ---- Lanes -----------------------------------------------------------------------------

        private void HandleLaneInput(InputFrame frame)
        {
            if (frame.SwipeLeft && _currentLane > 0) BeginLaneChange(_currentLane - 1, LaneMove.Left);
            else if (frame.SwipeRight && _currentLane < 2) BeginLaneChange(_currentLane + 1, LaneMove.Right);
        }

        private void BeginLaneChange(int targetLane, LaneMove dir)
        {
            _laneStartX = transform.position.x;
            _laneTargetX = LaneX(targetLane);
            _laneChangeElapsed = 0f;
            _changingLane = true;
            _currentLane = targetLane;
            EventBus.Publish(new PlayerLaneChanged(targetLane, dir));
        }

        private float LaneX(int lane) => (lane - 1) * _config.LaneWidth;

        /// <summary>Returns the absolute X the player should occupy this frame (eased lerp).</summary>
        private float ResolveLaneX(float dt)
        {
            if (!_changingLane) return LaneX(_currentLane);

            _laneChangeElapsed += dt * Mathf.Max(0.01f, LaneSpeedMultiplier);
            float t = Mathf.Clamp01(_laneChangeElapsed / _config.LaneChangeTime);
            float eased = _config.LaneChangeCurve.Evaluate(t);
            float x = Mathf.Lerp(_laneStartX, _laneTargetX, eased);
            if (t >= 1f) _changingLane = false;
            return x;
        }

        // ---- Jump ------------------------------------------------------------------------------

        private void HandleJump(InputFrame frame, float dt)
        {
            // Buffer the request so a slightly-early swipe still fires on landing.
            if (frame.SwipeUp) _jumpBufferTimer = _config.JumpBufferTime;
            else _jumpBufferTimer -= dt;

            if (_jumpBufferTimer <= 0f) { ApplyGravity(dt); return; }

            bool canGroundJump = _coyoteTimer > 0f && _jumpsUsed == 0;
            bool canDoubleJump = DoubleJumpAllowed && !_cc.isGrounded
                                 && _jumpsUsed >= 1 && _jumpsUsed < 2;

            if (canGroundJump || canDoubleJump)
            {
                bool isDouble = !canGroundJump;
                float heightScale = isDouble ? _config.DoubleJumpHeightScale : 1f;
                // v = sqrt(2 * |g| * h) keeps the apex correct even when height is scaled.
                _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(_config.RisingGravity) * _config.JumpHeight * heightScale * JumpHeightMultiplier);
                _apexHangRemaining = _config.ApexHangTime;
                _jumpsUsed++;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;

                if (_sliding) EndSlide();              // jumping out of a slide
                _anim.PlayJump(isDouble);
                EventBus.Publish(new PlayerJumped(isDouble));
            }

            ApplyGravity(dt);
        }

        private void ApplyGravity(float dt)
        {
            if (_cc.isGrounded && _verticalVelocity <= 0f) return;

            float g = _config.RisingGravity; // negative
            bool nearApex = Mathf.Abs(_verticalVelocity) < _config.ApexVelocityThreshold;

            if (_verticalVelocity < 0f)
            {
                g *= _config.FallGravityMultiplier;           // snappy descent
            }
            else if (nearApex && _apexHangRemaining > 0f)
            {
                g *= _config.ApexHangGravityMultiplier;        // floaty hang at the top
                _apexHangRemaining -= dt;
            }

            _verticalVelocity += g * dt;
        }

        // ---- Slide -----------------------------------------------------------------------------

        private void HandleSlide(InputFrame frame, float dt)
        {
            if (frame.SwipeDown && !_sliding && _cc.isGrounded)
                BeginSlide();

            if (!_sliding) return;

            _slideElapsed += dt;
            if (_slideElapsed >= _config.SlideDuration)
                EndSlide();
        }

        private void BeginSlide()
        {
            _sliding = true;
            _slideElapsed = 0f;
            ApplySlideCollider();
            _anim.SetSliding(true);
            EventBus.Publish(new PlayerSlideStarted());
        }

        private void EndSlide()
        {
            _sliding = false;
            ApplyStandingCollider();
            _anim.SetSliding(false);
            EventBus.Publish(new PlayerSlideEnded());
        }

        /// <summary>True if a jump is allowed to cancel the current slide (after the lockout window).</summary>
        public bool CanJumpCancelSlide => _sliding && _slideElapsed >= _config.SlideJumpCancelAfter;

        private void ApplyStandingCollider()
        {
            _cc.height = _config.StandingHeight;
            _cc.center = new Vector3(0f, _config.StandingHeight * 0.5f, 0f);
            _cc.radius = _config.StandingRadius;
        }

        private void ApplySlideCollider()
        {
            float h = _config.StandingHeight * _config.SlideHeightFraction;
            _cc.height = h;
            _cc.center = new Vector3(0f, h * 0.5f, 0f);
        }

        // ---- Movement composition --------------------------------------------------------------

        private Vector3 ComposeMovement(float dt)
        {
            float targetX = ResolveLaneX(dt);
            float lateral = targetX - transform.position.x;          // snap toward eased lane X
            float forward = CurrentSpeed * dt;

            float vertical;
            if (Flying)
            {
                // Jetpack: ease to a fixed cruising altitude, ignore gravity/jump.
                _verticalVelocity = 0f;
                float targetY = FlyHeight;
                vertical = Mathf.Lerp(transform.position.y, targetY, 1f - Mathf.Exp(-6f * dt)) - transform.position.y;
            }
            else
            {
                vertical = _verticalVelocity * dt;
            }
            return new Vector3(lateral, vertical, forward);
        }

        private int _lastReportedMeters;
        private void ReportSpeed()
        {
            _distance = transform.position.z; // forward axis == distance traveled
            float s = CurrentSpeed;
            if (!Mathf.Approximately(s, _lastReportedSpeed))
            {
                _lastReportedSpeed = s;
                EventBus.Publish(new SpeedChanged(s));
            }

            int meters = Mathf.FloorToInt(_distance);
            if (meters != _lastReportedMeters)
            {
                _lastReportedMeters = meters;
                EventBus.Publish(new DistanceChanged(meters));
            }
        }

        private void UpdateAnimation()
        {
            _anim.SetSpeed01(_gameConfig.NormalizedSpeed(CurrentSpeed));
            float tilt = _changingLane
                ? Mathf.Sign(_laneTargetX - _laneStartX) * (1f - _laneChangeElapsed / _config.LaneChangeTime)
                : 0f;
            _anim.SetLaneTilt(tilt);
        }

        /// <summary>Applies a non-fatal stumble: lose forward momentum briefly.</summary>
        public void ApplyStumble()
        {
            _anim.PlayStumble();
            // Momentary speed bleed is modeled via SpeedMultiplier so the ramp recovers naturally.
            SpeedMultiplier = Mathf.Max(0.25f, SpeedMultiplier - 0.25f);
        }
    }

    /// <summary>No-op animation driver so the controller runs headlessly (tests, bring-up).</summary>
    public sealed class NullAnimationDriver : IAnimationDriver
    {
        public static readonly NullAnimationDriver Instance = new();
        public void SetRunning(bool running) { }
        public void PlayJump(bool doubleJump) { }
        public void PlayLand() { }
        public void SetSliding(bool sliding) { }
        public void PlayStumble() { }
        public void PlayKnockdown(Vector3 impulse) { }
        public void SetSpeed01(float normalizedSpeed) { }
        public void SetLaneTilt(float tiltNormalized) { }
    }
}
