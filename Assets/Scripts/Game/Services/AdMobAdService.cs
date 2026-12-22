using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // AdMob behind the seam: a bottom banner on every screen plus one rewarded unit per placement, all held until UMP allows ad requests.
    public sealed class AdMobAdService : IAdService
    {
        readonly AdSettings settings = AdSettings.Load();
        readonly Dictionary<RewardedPlacement, RewardedAd> rewarded = new Dictionary<RewardedPlacement, RewardedAd>();
        readonly HashSet<RewardedPlacement> loadingRewarded = new HashSet<RewardedPlacement>();
        readonly ITrackingPrompt tracking;
        BannerView banner;
        bool started;

        public float BannerHeightPixels { get; private set; }
        public event Action BannerHeightChanged;

        public bool PrivacyOptionsRequired { get; private set; }
        public event Action PrivacyOptionsRequiredChanged;

        public event Action ReadinessChanged;

        public AdMobAdService(ITrackingPrompt tracking) => this.tracking = tracking;

        public void Init()
        {
            MobileAdsEventExecutor.Initialize();

            ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMain(() =>
            {
                RefreshPrivacyRequirement();
                if (updateError != null)
                {
                    Debug.LogWarning($"Consent update failed: {updateError.Message}");
                    StartIfAllowed();
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
                {
                    RefreshPrivacyRequirement();
                    if (formError != null) Debug.LogWarning($"Consent form failed: {formError.Message}");
                    StartIfAllowed();
                }));
            }));

            // Consent given in an earlier session already allows requests, so ads need not wait for the round-trip.
            StartIfAllowed();
            RefreshPrivacyRequirement();
        }

        void RefreshPrivacyRequirement()
        {
            bool required = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
            if (required == PrivacyOptionsRequired) return;
            PrivacyOptionsRequired = required;
            PrivacyOptionsRequiredChanged?.Invoke();
        }

        // The SDK calls back on its own threads; the game's UI and state are main-thread only.
        static void OnMain(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

        void StartIfAllowed()
        {
            if (started || !ConsentInformation.CanRequestAds()) return;
            started = true;
            tracking.Ask(() => MobileAds.Initialize(_ => OnMain(() =>
            {
                LoadBanner();
                KeepRewardedLoaded();
            })));
        }

        // Offers hide without an ad, so nobody can tap to retry a failed load; this asks again instead.
        async void KeepRewardedLoaded()
        {
            while (Application.isPlaying)
            {
                foreach (RewardedPlacement placement in Enum.GetValues(typeof(RewardedPlacement)))
                    LoadRewarded(placement);
                await Task.Delay(TimeSpan.FromSeconds(AdSettings.ReloadSeconds));
            }
        }

        public bool IsRewardedReady(RewardedPlacement placement) =>
            rewarded.TryGetValue(placement, out RewardedAd ad) && ad.CanShowAd();

        void LoadBanner()
        {
            AdSize size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            banner = new BannerView(settings.Banner, size, AdPosition.Bottom);
            // Space is reserved only once an ad fills, so a no-fill never leaves an empty strip.
            banner.OnBannerAdLoaded += () => OnMain(() => SetBannerHeight(banner.GetHeightInPixels()));
            banner.OnBannerAdLoadFailed += error => Debug.LogWarning($"Banner failed to load: {error.GetMessage()}");
            banner.LoadAd(new AdRequest());
        }

        void SetBannerHeight(float pixels)
        {
            if (Mathf.Approximately(pixels, BannerHeightPixels)) return;
            BannerHeightPixels = pixels;
            BannerHeightChanged?.Invoke();
        }

        void LoadRewarded(RewardedPlacement placement)
        {
            if (!started || loadingRewarded.Contains(placement) || IsRewardedReady(placement)) return;
            // An expired ad can no longer show, so it is dropped before a fresh one is requested.
            if (rewarded.TryGetValue(placement, out RewardedAd stale))
            {
                rewarded.Remove(placement);
                stale.Destroy();
                ReadinessChanged?.Invoke();
            }
            loadingRewarded.Add(placement);
            RewardedAd.Load(settings.RewardedId(placement), new AdRequest(), (ad, error) => OnMain(() =>
            {
                loadingRewarded.Remove(placement);
                if (error != null) Debug.LogWarning($"Rewarded ad for {placement} failed to load: {error.GetMessage()}");
                if (ad == null) return;
                rewarded[placement] = ad;
                ReadinessChanged?.Invoke();
            }));
        }

        public void ShowRewarded(RewardedPlacement placement, Action<bool> onReward)
        {
            if (!IsRewardedReady(placement))
            {
                LoadRewarded(placement);
                onReward?.Invoke(false);
                return;
            }

            RewardedAd ad = rewarded[placement];
            rewarded.Remove(placement);
            bool earned = false, finished = false;

            // Close and fail can both arrive for one ad, and the reward lands before either.
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                onReward?.Invoke(earned);
                LoadRewarded(placement);
                ReadinessChanged?.Invoke();
            }

            ad.OnAdFullScreenContentClosed += () => OnMain(Finish);
            ad.OnAdFullScreenContentFailed += _ => OnMain(Finish);
            ad.Show(_ => OnMain(() => earned = true));
        }

        public void ShowPrivacyOptions()
        {
            if (ConsentInformation.PrivacyOptionsRequirementStatus != PrivacyOptionsRequirementStatus.Required)
            {
                Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                return;
            }

            ConsentForm.ShowPrivacyOptionsForm(error => OnMain(() =>
            {
                RefreshPrivacyRequirement();
                if (error != null) Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                StartIfAllowed();
            }));
        }
    }
}
