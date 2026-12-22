using System;
using System.IO;

namespace Tilevault.Editor
{
    // Apply writes and Verify checks these same values, so the two can never drift apart.
    public static class ReleaseSettings
    {
        // Irreversible once published — see docs/DECISIONS.md.
        public const string ApplicationId = "com.gor903.tilevault2048";
        public const string ProductName = "Tilevault";
        public const string CompanyName = "Gor903";

        public const string VersionName = "1.1.0";

        // Unity 6000.6's AndroidSdkVersions starts at 26, so a lower value would be silently clamped.
        public const int MinSdk = 26;
        public const int TargetSdk = 36;     // Play rejects new submissions below this since 31 August 2026

        public const string ScenePath = "Assets/Scenes/Main.unity";

        // Its absence blocks the build: deleting it silently changes the permissions the store shows.
        public const string ManifestPath = "Assets/Plugins/Android/AndroidManifest.xml";

        // Paired with the GameActivity application entry; switching that setting changes this too.
        public const string ActivityClass = "com.unity3d.player.UnityPlayerGameActivity";

        public const string IconPath = "Assets/Art/Generated/icon_1024.png";
        public const string AdaptiveForegroundPath = "Assets/Art/Generated/icon_fg.png";
        public const string AdaptiveBackgroundPath = "Assets/Art/Generated/icon_bg.png";

        // CI uploads from the in-repo Build/ (see unity/_shared/CI.md); local builds are artifacts and live outside the repo.
        public static string OutputDirectory =>
            Environment.GetEnvironmentVariable("CI") == "true" ? "Build" : Path.Combine(ArtifactsDirectory, "builds");

        public const string BundleName = "tilevault.aab";

        // The one place tooling learns where game-artifacts/2048 is; TILEVAULT_ARTIFACTS overrides it.
        public static string ArtifactsDirectory =>
            Environment.GetEnvironmentVariable("TILEVAULT_ARTIFACTS") is string overridden && overridden.Length > 0
                ? overridden
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Desktop", "games", "game-artifacts", "2048");

        public static string StoreArtDirectory => Path.Combine(ArtifactsDirectory, "docs", "publishing", "art");

        // AdMob needs the network; this moves with the manifest, the ads and advertising-ID declarations, Data safety and the privacy policy.
        public const bool RequiresInternet = true;
    }
}
