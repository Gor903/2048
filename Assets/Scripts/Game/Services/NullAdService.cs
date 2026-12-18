using System;
using Tilevault.Core;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // No SDK, no network: rewarded calls fail like a no-fill, and the real pacing policy still runs.
    public sealed class NullAdService : IAdService
    {
        readonly InterstitialPolicy policy = new InterstitialPolicy();

        public bool Initialised { get; private set; }
        public bool ConsentResolved => true;

        public void Init(Action onReady)
        {
            Initialised = true;
            onReady?.Invoke();
        }

        public void ShowBanner() { }
        public void HideBanner() { }

        public bool TryShowInterstitial()
        {
            if (!policy.ShouldShow(Time.realtimeSinceStartupAsDouble)) return false;

            // Advanced anyway so pacing matches what players would see with an SDK.
            policy.NoteShown(Time.realtimeSinceStartupAsDouble);
            return false;
        }

        public void ShowRewarded(RewardedPlacement placement, Action<bool> onReward)
        {
            onReward?.Invoke(false);
        }

        // Without an ad SDK there is no consent form, so the privacy entry shows the policy itself.
        public void ShowPrivacyOptions() => Application.OpenURL(PrivacyPolicyUrl);

        const string PrivacyPolicyUrl = "https://tilevault-privacy.gor-beglaryan-rw.workers.dev/";

        public void NoteGameFinished() => policy.NoteGameFinished();
    }
}
