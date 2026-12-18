using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // AdMob behind the seam: a bottom banner on every screen plus rewarded ads, both held until UMP allows ad requests.
    public sealed class AdMobAdService : IAdService
    {
        readonly AdSettings settings = AdSettings.Load();
        BannerView banner;
        RewardedAd rewarded;
        bool started, loadingRewarded;

        public float BannerHeightPixels { get; private set; }
        public event Action BannerHeightChanged;

        public void Init()
        {
            MobileAdsEventExecutor.Initialize();

            ConsentInformation.Update(new ConsentRequestParameters(), updateError => OnMain(() =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning($"Consent update failed: {updateError.Message}");
                    StartIfAllowed();
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
                {
                    if (formError != null) Debug.LogWarning($"Consent form failed: {formError.Message}");
                    StartIfAllowed();
                }));
            }));

            // Consent given in an earlier session already allows requests, so ads need not wait for the round-trip.
            StartIfAllowed();
        }

        // The SDK calls back on its own threads; the game's UI and state are main-thread only.
        static void OnMain(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

        void StartIfAllowed()
        {
            if (started || !ConsentInformation.CanRequestAds()) return;
            started = true;
            MobileAds.Initialize(_ => OnMain(() =>
            {
                LoadBanner();
                LoadRewarded();
            }));
        }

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

        void LoadRewarded()
        {
            if (!started || loadingRewarded || rewarded != null) return;
            loadingRewarded = true;
            RewardedAd.Load(settings.Rewarded, new AdRequest(), (ad, error) => OnMain(() =>
            {
                loadingRewarded = false;
                if (error != null) Debug.LogWarning($"Rewarded ad failed to load: {error.GetMessage()}");
                rewarded = ad;
            }));
        }

        public void ShowRewarded(RewardedPlacement placement, Action<bool> onReward)
        {
            if (rewarded == null || !rewarded.CanShowAd())
            {
                LoadRewarded();
                onReward?.Invoke(false);
                return;
            }

            RewardedAd ad = rewarded;
            rewarded = null;
            bool earned = false, finished = false;

            // Close and fail can both arrive for one ad, and the reward lands before either.
            void Finish()
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                onReward?.Invoke(earned);
                LoadRewarded();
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
                if (error != null) Application.OpenURL(AdSettings.PrivacyPolicyUrl);
                StartIfAllowed();
            }));
        }
    }
}
