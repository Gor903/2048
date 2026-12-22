namespace Tilevault.Game.Services
{
    public sealed class HapticsService
    {
        const long LightMs = 12, MediumMs = 22, HeavyMs = 45;
        const int LightAmplitude = 60, MediumAmplitude = 120, HeavyAmplitude = 200;

        readonly SaveService save;
        readonly IHapticsDriver driver;

        public HapticsService(SaveService save, IHapticsDriver driver)
        {
            this.save = save;
            this.driver = driver;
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
            if (Enabled) driver.Vibrate(milliseconds, amplitude);
        }
    }
}
