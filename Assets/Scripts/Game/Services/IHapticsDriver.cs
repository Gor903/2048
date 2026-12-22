namespace Tilevault.Game.Services
{
    // The vibration seam, so the game never knows which phone it runs on.
    public interface IHapticsDriver
    {
        // Amplitude is 1..255, Android's scale.
        void Vibrate(long milliseconds, int amplitude);
    }
}
