using Tilevault.Game.Localisation;
using Tilevault.Game.Services;
using Tilevault.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Tilevault.Game.Screens
{
    public sealed class SettingsScreen : UiScreen
    {
        Text heading;
        UiButton sound;
        UiButton vibration;
        UiButton privacy;
        UiButton policy;
        UiButton reset;
        const float HeadingCentre = 105;
        Image back;
        IAdService ads;

        protected override void BuildContent()
        {
            App app = App.I;
            Theme theme = app.Theme;

            heading = UIFactory.TopLabel(Root, Strings.Get(Strings.Key.Settings), 64, theme.HeadingText, 60, 90);

            VerticalLayoutGroup column = UIFactory.Column(Root, 24, new RectOffset(70, 70, 0, 0), "Options");
            // From the top, so the rows stay put when the consent row appears or goes.
            column.childAlignment = TextAnchor.UpperCenter;
            var columnRect = (RectTransform)column.transform;
            columnRect.anchorMin = new Vector2(0, 1);
            columnRect.anchorMax = new Vector2(1, 1);
            columnRect.pivot = new Vector2(0.5f, 1f);
            columnRect.anchoredPosition = new Vector2(0, -200);
            columnRect.sizeDelta = new Vector2(0, 640);

            sound = Option(column.transform, "Sound", () =>
            {
                app.Audio.Enabled = !app.Audio.Enabled;
                app.Audio.PlayButton();
                Refresh();
            });

            vibration = Option(column.transform, "Vibration", () =>
            {
                app.Haptics.Enabled = !app.Haptics.Enabled;
                if (app.Haptics.Enabled) app.Haptics.Medium();
                app.Audio.PlayButton();
                Refresh();
            });

            privacy = Option(column.transform, "Privacy", () =>
            {
                app.Audio.PlayButton();
                app.Ads.ShowPrivacyOptions();
            });

            policy = Option(column.transform, "Policy", () =>
            {
                app.Audio.PlayButton();
                Application.OpenURL(AdSettings.PrivacyPolicyUrl);
            });

            reset = Option(column.transform, "Reset", () =>
            {
                app.Audio.PlayButton();
                Dialog.Confirm(app.OverlayRoot, app.Theme,
                    Strings.Get(Strings.Key.ResetConfirm),
                    Strings.Get(Strings.Key.Reset),
                    Strings.Get(Strings.Key.Cancel),
                    () =>
                    {
                        app.Save.ResetAll();
                        app.Themes.Select(Theme.Classic);
                        app.ApplyTheme();
                        Refresh();
                    });
            });

            ads = app.Ads;
            ads.PrivacyOptionsRequiredChanged += Refresh;

            back = UIFactory.BackArrow(Root, theme.HeadingText, HeadingCentre, () =>
            {
                App.I.Audio.PlayButton();
                App.I.Back();
            });
        }

        void OnDestroy()
        {
            if (ads != null) ads.PrivacyOptionsRequiredChanged -= Refresh;
        }

        UiButton Option(Transform parent, string name, System.Action onClick)
        {
            UiButton button = UIFactory.Button(parent, "", App.I.Theme.ButtonFill,
                App.I.Theme.ButtonText, onClick, 34, 14, name);
            UIFactory.SizedAs(button.GameObject, 104);
            return button;
        }

        protected override void OnShow() => Refresh();

        void Refresh()
        {
            App app = App.I;
            string on = Strings.Get(Strings.Key.Yes);
            string off = Strings.Get(Strings.Key.No);

            sound.Text = $"{Strings.Get(Strings.Key.Sound)}: {(app.Audio.Enabled ? on : off)}";
            vibration.Text = $"{Strings.Get(Strings.Key.Vibration)}: {(app.Haptics.Enabled ? on : off)}";
            privacy.Text = Strings.Get(Strings.Key.PrivacySettings);
            policy.Text = Strings.Get(Strings.Key.PrivacyPolicy);
            reset.Text = Strings.Get(Strings.Key.ResetProgress);
            privacy.GameObject.SetActive(app.Ads.PrivacyOptionsRequired);

            Theme theme = app.Theme;
            Color dim = UIFactory.Dimmed(theme.ButtonFill);

            sound.Tint(app.Audio.Enabled ? theme.ButtonFill : dim,
                app.Audio.Enabled ? theme.ButtonText : theme.HeadingText);
            vibration.Tint(app.Haptics.Enabled ? theme.ButtonFill : dim,
                app.Haptics.Enabled ? theme.ButtonText : theme.HeadingText);
            privacy.Tint(dim, theme.HeadingText);
            policy.Tint(dim, theme.HeadingText);
            reset.Tint(dim, theme.HeadingText);
        }

        public override void ApplyTheme()
        {
            heading.color = App.I.Theme.HeadingText;
            back.color = App.I.Theme.HeadingText;
            Refresh();
        }
    }
}
