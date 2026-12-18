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

        void Init();

        // Called with false on no fill, no network or a dismissed ad.
        void ShowRewarded(RewardedPlacement placement, Action<bool> onReward);

        void ShowPrivacyOptions();
    }
}
