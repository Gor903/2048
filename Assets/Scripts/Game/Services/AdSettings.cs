using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // Live unit IDs are written at build time from env vars (Tilevault.Editor.AdIdsBuildStep); without them a build serves Google's test ads.
    [Serializable]
    public sealed class AdSettings
    {
        public const string ResourceName = "AdUnitIds";

        public const string AppIdVar = "TILEVAULT_ADMOB_APP_ID";
        public const string BannerIdVar = "TILEVAULT_ADMOB_BANNER_ID";
        public const string RewardedExtraChargesIdVar = "TILEVAULT_ADMOB_REWARDED_EXTRA_CHARGES_ID";
        public const string RewardedContinueIdVar = "TILEVAULT_ADMOB_REWARDED_CONTINUE_ID";
        public const string RewardedUnlockThemeIdVar = "TILEVAULT_ADMOB_REWARDED_UNLOCK_THEME_ID";

        public static readonly IReadOnlyList<string> RequiredVars = new[]
        {
            AppIdVar, BannerIdVar, RewardedExtraChargesIdVar, RewardedContinueIdVar, RewardedUnlockThemeIdVar,
        };

        public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestBannerId = "ca-app-pub-3940256099942544/9214589741";
        public const string TestRewardedId = "ca-app-pub-3940256099942544/5224354917";

        public const string PrivacyPolicyUrl = "https://tilevault-privacy.gor-beglaryan-rw.workers.dev/";

        public string Banner = TestBannerId;
        // One unit per placement, so AdMob reports each placement's earnings on its own.
        public string RewardedExtraCharges = TestRewardedId;
        public string RewardedContinue = TestRewardedId;
        public string RewardedUnlockTheme = TestRewardedId;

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
        public static AdSettings FromEnvironment(Func<string, string> env) => new AdSettings
        {
            Banner = Read(env, BannerIdVar) ?? TestBannerId,
            RewardedExtraCharges = Read(env, RewardedExtraChargesIdVar) ?? TestRewardedId,
            RewardedContinue = Read(env, RewardedContinueIdVar) ?? TestRewardedId,
            RewardedUnlockTheme = Read(env, RewardedUnlockThemeIdVar) ?? TestRewardedId,
        };

        public static string AppIdFrom(Func<string, string> env) => Read(env, AppIdVar) ?? TestAppId;

        public static bool HasLiveIds(Func<string, string> env)
        {
            foreach (string name in RequiredVars)
                if (Read(env, name) == null) return false;
            return true;
        }

        static string Read(Func<string, string> env, string name) =>
            env(name) is string value && value.Trim().Length > 0 ? value.Trim() : null;
    }
}
