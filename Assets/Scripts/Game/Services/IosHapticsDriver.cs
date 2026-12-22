#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Tilevault.Game.Services
{
    // Short taps through UIImpactFeedbackGenerator. Apple picks the length, so only the strength carries over.
    public sealed class IosHapticsDriver : IHapticsDriver
    {
#if UNITY_IOS && !UNITY_EDITOR
        const float MaxAmplitude = 255f;

        [DllImport("__Internal")]
        static extern void TilevaultImpact(float intensity);
#endif

        public void Vibrate(long milliseconds, int amplitude)
        {
#if UNITY_IOS && !UNITY_EDITOR
            TilevaultImpact(amplitude / MaxAmplitude);
#endif
        }
    }
}
