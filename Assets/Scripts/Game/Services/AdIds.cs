using System.Collections.Generic;

namespace Tilevault.Game.Services
{
    // One platform's env-var names and Google test IDs. AdMob treats Android and iOS as separate apps, so an ID is never shared.
    public sealed class AdIds
    {
        public readonly string AppIdVar;
        public readonly string BannerIdVar;
        public readonly string RewardedExtraChargesIdVar;
        public readonly string RewardedContinueIdVar;
        public readonly string RewardedUnlockThemeIdVar;

        public readonly string TestAppId;
        public readonly string TestBannerId;
        public readonly string TestRewardedId;

        public readonly IReadOnlyList<string> RequiredVars;

        public static readonly AdIds Android = new AdIds("TILEVAULT_ADMOB_",
            "ca-app-pub-3940256099942544~3347511713",
            "ca-app-pub-3940256099942544/9214589741",
            "ca-app-pub-3940256099942544/5224354917");

        public static readonly AdIds Ios = new AdIds("TILEVAULT_ADMOB_IOS_",
            "ca-app-pub-3940256099942544~1458002511",
            "ca-app-pub-3940256099942544/2435281174",
            "ca-app-pub-3940256099942544/1712485313");

#if UNITY_IOS
        public static AdIds Current => Ios;
#else
        public static AdIds Current => Android;
#endif

        AdIds(string prefix, string testAppId, string testBannerId, string testRewardedId)
        {
            AppIdVar = prefix + "APP_ID";
            BannerIdVar = prefix + "BANNER_ID";
            RewardedExtraChargesIdVar = prefix + "REWARDED_EXTRA_CHARGES_ID";
            RewardedContinueIdVar = prefix + "REWARDED_CONTINUE_ID";
            RewardedUnlockThemeIdVar = prefix + "REWARDED_UNLOCK_THEME_ID";
            RequiredVars = new[]
            {
                AppIdVar, BannerIdVar, RewardedExtraChargesIdVar, RewardedContinueIdVar, RewardedUnlockThemeIdVar,
            };
            TestAppId = testAppId;
            TestBannerId = testBannerId;
            TestRewardedId = testRewardedId;
        }
    }
}
