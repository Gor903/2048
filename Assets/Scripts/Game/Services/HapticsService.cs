using UnityEngine;

namespace Tilevault.Game.Services
{
    // VibrationEffect makes a merge a tick rather than Handheld.Vibrate's half-second buzz; minSdk 26 always has it.
    public sealed class HapticsService
    {
        const long LightMs = 12, MediumMs = 22, HeavyMs = 45;
        const int LightAmplitude = 60, MediumAmplitude = 120, HeavyAmplitude = 200;

        readonly SaveService save;

#if UNITY_ANDROID && !UNITY_EDITOR
        readonly AndroidJavaObject vibrator;
#endif

        public HapticsService(SaveService save)
        {
            this.save = save;
#if UNITY_ANDROID && !UNITY_EDITOR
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
#endif
        }

        public bool Enabled
        {
            get => save.Data.vibrationOn;
            set
            {
                save.Data.vibrationOn = value;
                save.Save();
            }
        }

        public void Light() => Buzz(LightMs, LightAmplitude);
        public void Medium() => Buzz(MediumMs, MediumAmplitude);
        public void Heavy() => Buzz(HeavyMs, HeavyAmplitude);

        void Buzz(long milliseconds, int amplitude)
        {
            if (!Enabled) return;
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
