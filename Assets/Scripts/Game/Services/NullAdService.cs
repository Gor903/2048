using System;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // No SDK, no network: no banner, and rewarded calls fail like a no-fill.
    public sealed class NullAdService : IAdService
    {
        public float BannerHeightPixels => 0;

        public event Action BannerHeightChanged
        {
            add { }
            remove { }
        }

        public bool PrivacyOptionsRequired => false;

        public event Action PrivacyOptionsRequiredChanged
        {
            add { }
            remove { }
        }

        public event Action ReadinessChanged
        {
            add { }
            remove { }
        }

        public void Init() { }

        public bool IsRewardedReady(RewardedPlacement placement) => false;

        public void ShowRewarded(RewardedPlacement placement, Action<bool> onReward) => onReward?.Invoke(false);

        // Without an ad SDK there is no consent form, so the privacy entry shows the policy itself.
        public void ShowPrivacyOptions() => Application.OpenURL(AdSettings.PrivacyPolicyUrl);
    }
}
