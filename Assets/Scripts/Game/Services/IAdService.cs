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
        bool Initialised { get; }
        bool ConsentResolved { get; }

        void Init(Action onReady);

        void ShowBanner();
        void HideBanner();

        bool TryShowInterstitial();

        // Called with false on no fill, no network or a dismissed ad.
        void ShowRewarded(RewardedPlacement placement, Action<bool> onReward);

        void ShowPrivacyOptions();

        void NoteGameFinished();
    }
}
