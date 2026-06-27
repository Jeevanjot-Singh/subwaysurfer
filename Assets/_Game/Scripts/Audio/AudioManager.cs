using Game.Core;
using Game.Data;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Translates gameplay bus events into audio + haptic calls. Adaptive music intensity tracks
    /// normalized speed; biome changes push a music transition. Holds no gameplay references —
    /// purely a subscriber. Inject concrete services via <see cref="Configure"/> (composition root).
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private GameConfigSO _config;

        private IAudioService _audio = NullAudioService.Instance;
        private IHapticService _haptics;
        private string _lastBiomeKey;

        public void Configure(IAudioService audio, IHapticService haptics)
        {
            _audio = audio ?? NullAudioService.Instance;
            _haptics = haptics;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GameStateChanged>(OnState);
            EventBus.Subscribe<CoinCollected>(OnCoin);
            EventBus.Subscribe<PlayerJumped>(OnJump);
            EventBus.Subscribe<PlayerLanded>(OnLand);
            EventBus.Subscribe<PlayerSlideStarted>(OnSlide);
            EventBus.Subscribe<NearMiss>(OnNearMiss);
            EventBus.Subscribe<PlayerHit>(OnHit);
            EventBus.Subscribe<PlayerKnockdown>(OnKnockdown);
            EventBus.Subscribe<PowerupActivated>(OnPowerup);
            EventBus.Subscribe<SpeedChanged>(OnSpeed);
            EventBus.Subscribe<LeveledUp>(OnLevelUp);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStateChanged>(OnState);
            EventBus.Unsubscribe<CoinCollected>(OnCoin);
            EventBus.Unsubscribe<PlayerJumped>(OnJump);
            EventBus.Unsubscribe<PlayerLanded>(OnLand);
            EventBus.Unsubscribe<PlayerSlideStarted>(OnSlide);
            EventBus.Unsubscribe<NearMiss>(OnNearMiss);
            EventBus.Unsubscribe<PlayerHit>(OnHit);
            EventBus.Unsubscribe<PlayerKnockdown>(OnKnockdown);
            EventBus.Unsubscribe<PowerupActivated>(OnPowerup);
            EventBus.Unsubscribe<SpeedChanged>(OnSpeed);
            EventBus.Unsubscribe<LeveledUp>(OnLevelUp);
        }

        private void OnState(GameStateChanged e)
        {
            if (e.Current == GameState.Running && e.Previous == GameState.Countdown) _audio.StartMusic();
            else if (e.Current == GameState.GameOver) _audio.StopMusic();
        }

        private void OnCoin(CoinCollected _) { _audio.PlayOneShot(FMODEvents.CoinCollect); _haptics?.Play(HapticPattern.Light); }
        private void OnJump(PlayerJumped e)  => _audio.PlayOneShot(e.IsDoubleJump ? FMODEvents.DoubleJump : FMODEvents.Jump);
        private void OnLand(PlayerLanded _)  => _audio.PlayOneShot(FMODEvents.Land);
        private void OnSlide(PlayerSlideStarted _) => _audio.PlayOneShot(FMODEvents.Slide);
        private void OnNearMiss(NearMiss _)  => _audio.PlayOneShot(FMODEvents.NearMiss);

        private void OnHit(PlayerHit e)
        {
            if (e.ShieldAbsorbed) return;
            _audio.PlayOneShot(FMODEvents.Stumble, e.ImpactPoint);
            _haptics?.Play(HapticPattern.Medium);
        }

        private void OnKnockdown(PlayerKnockdown e)
        {
            _audio.PlayOneShot(FMODEvents.Knockdown, e.ImpactPoint);
            _haptics?.Play(HapticPattern.Heavy);
        }

        private void OnPowerup(PowerupActivated _) { _audio.PlayOneShot(FMODEvents.PowerupPickup); _haptics?.Play(HapticPattern.Medium); }
        private void OnLevelUp(LeveledUp _) => _audio.PlayOneShot(FMODEvents.LevelUp);

        private void OnSpeed(SpeedChanged e)
        {
            if (_config != null) _audio.SetMusicIntensity(_config.NormalizedSpeed(e.Speed));
        }
    }
}
