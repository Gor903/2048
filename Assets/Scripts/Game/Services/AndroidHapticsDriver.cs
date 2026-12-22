using UnityEngine;

namespace Tilevault.Game.Services
{
    // VibrationEffect makes a merge a tick rather than Handheld.Vibrate's half-second buzz; minSdk 26 always has it.
    public sealed class AndroidHapticsDriver : IHapticsDriver
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        readonly AndroidJavaObject vibrator;

        public AndroidHapticsDriver()
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            catch (AndroidJavaException)
            {
                // A device without a vibrator is not an error; haptics just do nothing.
                vibrator = null;
            }
        }
#endif

        public void Vibrate(long milliseconds, int amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (vibrator == null) return;
            try
            {
                using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                    vibrator.Call("vibrate", effect);
            }
            catch (AndroidJavaException)
            {
                // Haptics are decoration, never a failure path.
            }
#endif
        }
    }
}
