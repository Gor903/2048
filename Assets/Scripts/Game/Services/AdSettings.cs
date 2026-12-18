using System;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // Live unit IDs are written at build time from env vars (Tilevault.Editor.AdIdsBuildStep); without them a build serves Google's test ads.
    [Serializable]
    public sealed class AdSettings
    {
        public const string ResourceName = "AdUnitIds";

        public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestBannerId = "ca-app-pub-3940256099942544/9214589741";
        public const string TestRewardedId = "ca-app-pub-3940256099942544/5224354917";

        public const string PrivacyPolicyUrl = "https://tilevault-privacy.gor-beglaryan-rw.workers.dev/";

        public string Banner = TestBannerId;
        public string Rewarded = TestRewardedId;

        public static AdSettings Load()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            return asset != null ? JsonUtility.FromJson<AdSettings>(asset.text) : new AdSettings();
        }
    }
}
