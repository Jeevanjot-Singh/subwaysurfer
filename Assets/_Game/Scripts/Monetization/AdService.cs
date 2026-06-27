using System;
using UnityEngine;

namespace Game.Monetization
{
    public enum AdResult { Completed, Skipped, Failed }

    /// <summary>Rewarded + interstitial ads. Gameplay (e.g. the revive flow) depends only on this.</summary>
    public interface IAdService
    {
        bool IsRewardedReady { get; }
        void ShowRewarded(Action<AdResult> onResult);
        void ShowInterstitial(Action<AdResult> onResult = null);
    }

    /// <summary>No-op for editor/tests: rewarded "completes" instantly so flows can be exercised.</summary>
    public sealed class NullAdService : IAdService
    {
        public bool IsRewardedReady => true;
        public void ShowRewarded(Action<AdResult> onResult) => onResult?.Invoke(AdResult.Completed);
        public void ShowInterstitial(Action<AdResult> onResult = null) => onResult?.Invoke(AdResult.Completed);
    }

    /// <summary>
    /// Unity Ads (Advertisement) implementation SEAM, guarded behind the UNITY_ADS define.
    /// Provide your Game IDs / placement IDs in the inspector before enabling.
    /// </summary>
    public sealed class UnityAdsService : MonoBehaviour, IAdService
    {
        [SerializeField] private string _androidGameId = "";
        [SerializeField] private string _iosGameId = "";
        [SerializeField] private string _rewardedPlacement = "Rewarded_Android";
        [SerializeField] private string _interstitialPlacement = "Interstitial_Android";
        [SerializeField] private bool _testMode = true;

        private Action<AdResult> _rewardedCallback;

        public bool IsRewardedReady
        {
#if UNITY_ADS
            get => true; // query Advertisement.Load state in production
#else
            get => false;
#endif
        }

        public void ShowRewarded(Action<AdResult> onResult)
        {
            _rewardedCallback = onResult;
#if UNITY_ADS
            // Advertisement.Show(_rewardedPlacement, new ShowOptions { ... });
            // Map the SDK's onUnityAdsShowComplete -> AdResult and invoke _rewardedCallback.
#else
            Debug.Log("[UnityAdsService] (stub) ShowRewarded. Define UNITY_ADS to enable.");
            onResult?.Invoke(AdResult.Completed);
#endif
        }

        public void ShowInterstitial(Action<AdResult> onResult = null)
        {
#if UNITY_ADS
            // Advertisement.Show(_interstitialPlacement, ...);
#else
            onResult?.Invoke(AdResult.Completed);
#endif
        }
    }
}
