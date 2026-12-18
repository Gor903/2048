namespace Tilevault.Core
{
    // Pure so the ad pacing players notice first stays under test; the caller consults it only at game over.
    public sealed class InterstitialPolicy
    {
        public const int FreeGamesAtSessionStart = 2;

        public const int GamesBetweenAds = 3;

        public const double SecondsBetweenAds = 120.0;

        int gamesThisSession;
        int gamesSinceLastAd;
        double lastAdTime;
        bool everShown;

        public int GamesThisSession => gamesThisSession;

        public void NoteGameFinished()
        {
            gamesThisSession++;
            gamesSinceLastAd++;
        }

        public bool ShouldShow(double now)
        {
            if (gamesThisSession <= FreeGamesAtSessionStart) return false;

            if (everShown)
            {
                if (gamesSinceLastAd < GamesBetweenAds) return false;
                if (now - lastAdTime < SecondsBetweenAds) return false;
            }

            return true;
        }

        public void NoteShown(double now)
        {
            lastAdTime = now;
            gamesSinceLastAd = 0;
            everShown = true;
        }

        public void ResetSession()
        {
            gamesThisSession = 0;
            gamesSinceLastAd = 0;
            lastAdTime = 0;
            everShown = false;
        }
    }
}
