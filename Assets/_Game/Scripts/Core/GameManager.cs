using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Owns the high-level game state machine and nothing else. It does not know about the
    /// player, track, or UI — those systems react to <see cref="GameStateChanged"/> on the bus.
    /// State transitions are validated so illegal jumps fail loudly in development.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Boot;

        private readonly IClock _clock = new UnityClock();
        public IClock Clock => _clock;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerKnockdown>(OnKnockdown);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerKnockdown>(OnKnockdown);
        }

        private void Start() => SetState(GameState.MainMenu);

        // ---- Public intents (called by UI buttons, flow controllers) --------------------------

        public void OpenAvatarCreator() => SetState(GameState.AvatarCreator);
        public void ReturnToMenu()      => SetState(GameState.MainMenu);
        public void BeginCountdown()    => SetState(GameState.Countdown);
        public void StartRun()
        {
            SetState(GameState.Running);
            EventBus.Publish(new RunStarted());
        }

        public void TogglePause()
        {
            if (State == GameState.Running) { SetState(GameState.Paused); _clock.TimeScale = 0f; }
            else if (State == GameState.Paused) { SetState(GameState.Running); _clock.TimeScale = 1f; }
        }

        /// <summary>Begin the slow-mo revive window. Caller (revive flow) drives the actual respawn.</summary>
        public void BeginRevive() => SetState(GameState.Reviving);
        public void ResumeAfterRevive()
        {
            _clock.TimeScale = 1f;
            SetState(GameState.Running);
        }

        // ---- Internals ------------------------------------------------------------------------

        private void OnKnockdown(PlayerKnockdown _)
        {
            if (State == GameState.Running) SetState(GameState.GameOver);
        }

        private void SetState(GameState next)
        {
            if (next == State) return;
            if (!IsLegalTransition(State, next))
            {
                Debug.LogWarning($"[GameManager] Illegal transition {State} -> {next} ignored.");
                return;
            }

            var prev = State;
            State = next;
            EventBus.Publish(new GameStateChanged(prev, next));
        }

        private static bool IsLegalTransition(GameState from, GameState to) => from switch
        {
            GameState.Boot          => to == GameState.MainMenu,
            GameState.MainMenu      => to is GameState.AvatarCreator or GameState.Countdown,
            GameState.AvatarCreator => to == GameState.MainMenu,
            GameState.Countdown     => to is GameState.Running or GameState.MainMenu,
            GameState.Running       => to is GameState.Paused or GameState.GameOver,
            GameState.Paused        => to is GameState.Running or GameState.MainMenu,
            GameState.GameOver      => to is GameState.Reviving or GameState.MainMenu,
            GameState.Reviving      => to is GameState.Running or GameState.GameOver,
            _ => false
        };
    }
}
