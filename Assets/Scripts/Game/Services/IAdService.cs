using System;

namespace Tilevault.Game.Services
{
    public enum RewardedPlacement
    {
        ExtraCharges,
        ContinueAfterGameOver,
        UnlockTheme
    }

    // The single ad seam, so the game builds, runs and tests with no ad SDK present.
    public interface IAdService
    {
        // Screen pixels the bottom banner covers; the UI sits above it.
        float BannerHeightPixels { get; }
        event Action BannerHeightChanged;

        // True only where a consent form must stay reachable, so the settings entry shows nowhere else.
        bool PrivacyOptionsRequired { get; }
        event Action PrivacyOptionsRequiredChanged;

        // Raised when an ad finishes loading or is used up, so offers can appear or hide.
        event Action ReadinessChanged;

        void Init();

        bool IsRewardedReady(RewardedPlacement placement);

        // Called with false on no fill, no network or a dismissed ad.
        void ShowRewarded(RewardedPlacement placement, Action<bool> onReward);

        void ShowPrivacyOptions();
    }
}
