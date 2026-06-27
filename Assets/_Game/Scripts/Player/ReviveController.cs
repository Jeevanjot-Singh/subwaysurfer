using System.Collections;
using Game.Backend;
using Game.Core;
using Game.Monetization;
using UnityEngine;

namespace Game.Player
{
    public enum ReviveMethod { Key, RewardedAd }

    /// <summary>
    /// Drives the revive sequence requested from the game-over screen: spend a key (or watch a
    /// rewarded ad), enter the slow-mo window, restore the player, then resume the run. Slow-motion
    /// is 0.4× for 0.5s on revive, exactly per the camera/feel spec.
    /// </summary>
    public sealed class ReviveController : MonoBehaviour
    {
        [SerializeField] private CollisionHandler _collision;
        [SerializeField] private float _slowMoScale = 0.4f;
        [SerializeField] private float _slowMoDuration = 0.5f;
        [SerializeField] private float _reviveInvulnerability = 2.5f;

        private LocalSaveService _save;
        private IAdService _ads = new NullAdService();

        public void Configure(LocalSaveService save, IAdService ads)
        {
            _save = save;
            _ads = ads ?? new NullAdService();
        }

        public bool CanReviveWithKey => _save != null && _save.Keys > 0;

        /// <summary>Entry point the GameOverScreen wires to its revive button.</summary>
        public void RequestRevive(ReviveMethod method)
        {
            switch (method)
            {
                case ReviveMethod.Key:
                    if (_save != null && _save.TrySpendKey()) BeginRevive();
                    break;
                case ReviveMethod.RewardedAd:
                    _ads.ShowRewarded(result => { if (result == AdResult.Completed) BeginRevive(); });
                    break;
            }
        }

        private void BeginRevive()
        {
            GameManager.Instance.BeginRevive();      // GameOver -> Reviving
            StartCoroutine(SlowMoSequence());
        }

        private IEnumerator SlowMoSequence()
        {
            var clock = GameManager.Instance.Clock;
            clock.TimeScale = _slowMoScale;

            _collision?.GrantRevive(_reviveInvulnerability);

            // Real-time wait so the slow-mo lasts a fixed wall-clock 0.5s regardless of timescale.
            yield return new WaitForSecondsRealtime(_slowMoDuration);

            GameManager.Instance.ResumeAfterRevive(); // timescale back to 1, Reviving -> Running
        }
    }
}
