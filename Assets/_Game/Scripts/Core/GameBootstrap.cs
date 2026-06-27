using Game.Audio;
using Game.Avatar;
using Game.Backend;
using Game.Data;
using Game.Missions;
using Game.Monetization;
using Game.Player;
using Game.Scoring;
using Game.UI;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Composition root. The ONE place concrete services are constructed and injected into the
    /// scene's MonoBehaviours. Everything else depends on interfaces, so swapping local↔Firebase,
    /// dummy↔real IAP, or null↔FMOD audio happens here and nowhere else. Runs right after the
    /// <see cref="GameManager"/> so injected services exist before any state transition fires.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Configs")]
        [SerializeField] private GameConfigSO _gameConfig;
        [SerializeField] private AvatarCatalogSO _avatarCatalog;

        [Header("Toggles")]
        [SerializeField] private bool _useFirebaseLeaderboard;
        [SerializeField] private bool _useFmodAudio;

        [Header("Scene services (MonoBehaviours)")]
        [SerializeField] private ScoreService _scoreService;
        [SerializeField] private AudioManager _audioManager;
        [SerializeField] private MissionService _missionService;
        [SerializeField] private ReviveController _reviveController;
        [SerializeField] private AvatarCreator _avatarCreator;
        [SerializeField] private UnityAdsService _unityAds;   // optional; null -> NullAdService

        [Header("UI")]
        [SerializeField] private MainMenuUI _mainMenu;
        [SerializeField] private GameOverScreen _gameOver;
        [SerializeField] private ShopUI _shop;
        [SerializeField] private AvatarCreatorUI _avatarUI;

        // Constructed services.
        private LocalSaveService _save;
        private ILeaderboardService _leaderboard;
        private IAudioService _audio;
        private IHapticService _haptics;
        private IAdService _ads;
        private IIapService _iap;

        private void Awake()
        {
            // --- Construct services ---
            _save = new LocalSaveService(_gameConfig);
            _leaderboard = _useFirebaseLeaderboard ? new FirebaseLeaderboardService() : new LocalLeaderboardService();
            _audio = _useFmodAudio ? new FmodAudioService() : NullAudioService.Instance;
            _haptics = new HapticService();
            _ads = _unityAds != null ? _unityAds : new NullAdService();
            _iap = new DummyIapService();

            // --- Inject into scene systems ---
            _scoreService?.SetSaveService(_save);
            _audioManager?.Configure(_audio, _haptics);
            _missionService?.Configure(_save);
            _reviveController?.Configure(_save, _ads);

            _mainMenu?.Bind(_save);
            _shop?.Configure(_iap, _save, _avatarCatalog);
            if (_avatarCreator != null) _avatarUI?.Configure(_avatarCreator);
            _gameOver?.Configure(
                onRevive: () => _reviveController?.RequestRevive(ReviveMethod.Key),
                onShare:  ShareRun);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RunEnded>(OnRunEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RunEnded>(OnRunEnded);
        }

        private void OnRunEnded(RunEnded e)
        {
            _leaderboard.SubmitScore(e.FinalScore);
        }

        private void ShareRun()
        {
            // Compose a social card (avatar + score + logo) and hand to the native share sheet.
            // Capture handled by a ScreenCapture-based ShareService; stubbed here.
            Debug.Log("[GameBootstrap] Share requested — generate social card + native share sheet.");
        }
    }
}
