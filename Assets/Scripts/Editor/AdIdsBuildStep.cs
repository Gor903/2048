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
        const string IdsPath = "Assets/Resources/" + AdSettings.ResourceName + ".json";
        const string PluginSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        const string PluginSettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor";
        const string PluginAndroidAppIdField = "adMobAndroidAppId";
        const string PluginIosAppIdField = "adMobIOSAppId";
        const string PluginTrackingField = "userTrackingUsageDescription";

        // Before the plugin's manifest step (order 0), which reads the app ID written here.
        public int callbackOrder => -10;

        public static bool HasLiveIds(AdIds ids) => AdSettings.HasLiveIds(Environment.GetEnvironmentVariable, ids);

        public void OnPreprocessBuild(BuildReport report) => Write(report.summary.platform);

        static void Write(BuildTarget target)
        {
            bool ios = target == BuildTarget.iOS;
            AdIds platform = ios ? AdIds.Ios : AdIds.Android;
            AdSettings ids = AdSettings.FromEnvironment(Environment.GetEnvironmentVariable, platform);
            Directory.CreateDirectory(Path.GetDirectoryName(IdsPath));
            File.WriteAllText(IdsPath, JsonUtility.ToJson(ids));
            AssetDatabase.ImportAsset(IdsPath);

            SetPluginField(ios ? PluginIosAppIdField : PluginAndroidAppIdField,
                AdSettings.AppIdFrom(Environment.GetEnvironmentVariable, platform));
            if (ios) SetPluginField(PluginTrackingField, AdSettings.TrackingUsageDescription);
        }

        // The plugin's settings class is internal, so its fields are set through serialization.
        static void SetPluginField(string name, string value)
        {
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PluginSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance(Type.GetType(PluginSettingsType, true));
                Directory.CreateDirectory(Path.GetDirectoryName(PluginSettingsPath));
                AssetDatabase.CreateAsset(settings, PluginSettingsPath);
            }

            var serialized = new SerializedObject(settings);
            SerializedProperty field = serialized.FindProperty(name)
                ?? throw new BuildFailedException($"Google Mobile Ads settings have no '{name}' field; the plugin changed.");
            field.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }
}
