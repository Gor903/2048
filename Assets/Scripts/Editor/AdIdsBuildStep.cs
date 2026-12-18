using System;
using System.IO;
using Tilevault.Game.Services;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tilevault.Editor
{
    // Ad network IDs never enter the repo: each build writes them from env vars into gitignored assets.
    public sealed class AdIdsBuildStep : IPreprocessBuildWithReport
    {
        public const string AppIdVar = "TILEVAULT_ADMOB_APP_ID";
        public const string BannerIdVar = "TILEVAULT_ADMOB_BANNER_ID";
        public const string RewardedIdVar = "TILEVAULT_ADMOB_REWARDED_ID";

        const string IdsPath = "Assets/Resources/" + AdSettings.ResourceName + ".json";
        const string PluginSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        const string PluginSettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor";
        const string PluginAppIdField = "adMobAndroidAppId";

        // Before the plugin's manifest step (order 0), which reads the app ID written here.
        public int callbackOrder => -10;

        public static bool HasLiveIds => Env(AppIdVar) != null && Env(BannerIdVar) != null && Env(RewardedIdVar) != null;

        public void OnPreprocessBuild(BuildReport report) => Write();

        public static void Write()
        {
            var ids = new AdSettings
            {
                Banner = Env(BannerIdVar) ?? AdSettings.TestBannerId,
                Rewarded = Env(RewardedIdVar) ?? AdSettings.TestRewardedId,
            };
            Directory.CreateDirectory(Path.GetDirectoryName(IdsPath));
            File.WriteAllText(IdsPath, JsonUtility.ToJson(ids));
            AssetDatabase.ImportAsset(IdsPath);

            SetPluginAppId(Env(AppIdVar) ?? AdSettings.TestAppId);
        }

        // The plugin's settings class is internal, so its one field is set through serialization.
        static void SetPluginAppId(string appId)
        {
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PluginSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance(Type.GetType(PluginSettingsType, true));
                Directory.CreateDirectory(Path.GetDirectoryName(PluginSettingsPath));
                AssetDatabase.CreateAsset(settings, PluginSettingsPath);
            }

            var serialized = new SerializedObject(settings);
            SerializedProperty field = serialized.FindProperty(PluginAppIdField)
                ?? throw new BuildFailedException($"Google Mobile Ads settings have no '{PluginAppIdField}' field; the plugin changed.");
            field.stringValue = appId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static string Env(string name) =>
            Environment.GetEnvironmentVariable(name) is string value && value.Trim().Length > 0 ? value.Trim() : null;
    }
}
