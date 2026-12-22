using System;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // Live unit IDs are written at build time from env vars (Tilevault.Editor.AdIdsBuildStep); without them a build serves Google's test ads.
    [Serializable]
    public sealed class AdSettings
    {
        public const string ResourceName = "AdUnitIds";

        public const string PrivacyPolicyUrl = "https://tilevault-privacy.gor-beglaryan-rw.workers.dev/";

        // Apple shows this sentence in the tracking prompt; an iOS build without it crashes when the prompt opens.
        public const string TrackingUsageDescription =
            "This lets Google show you ads that are more relevant to you. The game plays the same either way.";

        // How often a missing ad is asked for again, so one no-fill does not hide an offer for the whole session.
        public const int ReloadSeconds = 60;

        public string Banner = AdIds.Current.TestBannerId;
        // One unit per placement, so AdMob reports each placement's earnings on its own.
        public string RewardedExtraCharges = AdIds.Current.TestRewardedId;
        public string RewardedContinue = AdIds.Current.TestRewardedId;
        public string RewardedUnlockTheme = AdIds.Current.TestRewardedId;

        public string RewardedId(RewardedPlacement placement) => placement switch
        {
            RewardedPlacement.ExtraCharges => RewardedExtraCharges,
            RewardedPlacement.ContinueAfterGameOver => RewardedContinue,
            RewardedPlacement.UnlockTheme => RewardedUnlockTheme,
            _ => throw new ArgumentOutOfRangeException(nameof(placement), placement, null),
        };

        public static AdSettings Load()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            return asset != null ? JsonUtility.FromJson<AdSettings>(asset.text) : new AdSettings();
        }

        // env returns a variable's value or null; blank counts as unset.
        public static AdSettings FromEnvironment(Func<string, string> env, AdIds ids) => new AdSettings
        {
            Banner = Read(env, ids.BannerIdVar) ?? ids.TestBannerId,
            RewardedExtraCharges = Read(env, ids.RewardedExtraChargesIdVar) ?? ids.TestRewardedId,
            RewardedContinue = Read(env, ids.RewardedContinueIdVar) ?? ids.TestRewardedId,
            RewardedUnlockTheme = Read(env, ids.RewardedUnlockThemeIdVar) ?? ids.TestRewardedId,
        };

        public static string AppIdFrom(Func<string, string> env, AdIds ids) => Read(env, ids.AppIdVar) ?? ids.TestAppId;

        public static bool HasLiveIds(Func<string, string> env, AdIds ids)
        {
            foreach (string name in ids.RequiredVars)
                if (Read(env, name) == null) return false;
            return true;
        }

        static string Read(Func<string, string> env, string name) =>
            env(name) is string value && value.Trim().Length > 0 ? value.Trim() : null;
    }
}
