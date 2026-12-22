using System.Collections.Generic;
using Tilevault.Game.Localisation;
using Tilevault.Game.Services;
using Tilevault.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Tilevault.Game.Screens
{
    public sealed class ThemesScreen : UiScreen
    {
        sealed class Row
        {
            public Theme Theme;
            public Image Card;
            public Text Name;
            public UiButton Action;
            public Image[] Swatches;
        }

        Text heading;
        const float HeadingCentre = 105;
        Image back;
        IAdService ads;
        readonly List<Row> rows = new List<Row>();

        const float ListTop = 190, ListBottom = 40, RowSpacing = 20;
        const int SidePadding = 60;

        // Thirteen cards outgrow a phone screen, so the list scrolls under the heading.
        VerticalLayoutGroup ScrollingColumn()
        {
            RectTransform viewport = UIFactory.Fill(UIFactory.Rect("Viewport", Root), 0, 0, ListTop, ListBottom);
            viewport.gameObject.AddComponent<RectMask2D>();
            // A clear Image gives the drag a raycast target in the gaps between cards.
            viewport.gameObject.AddComponent<Image>().color = Color.clear;

            VerticalLayoutGroup column = UIFactory.Column(viewport, RowSpacing,
                new RectOffset(SidePadding, SidePadding, 0, 0), "Themes");
            column.childAlignment = TextAnchor.UpperCenter;
            var content = (RectTransform)column.transform;
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            column.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;
            scroll.content = content;
            return column;
        }

        protected override void BuildContent()
        {
            Theme theme = App.I.Theme;

            heading = UIFactory.TopLabel(Root, Strings.Get(Strings.Key.Themes), 64, theme.HeadingText, 60, 90);

            VerticalLayoutGroup column = ScrollingColumn();
            foreach (Theme t in Theme.All)
                rows.Add(BuildRow(column.transform, t));

            ads = App.I.Ads;
            ads.ReadinessChanged += Refresh;

            back = UIFactory.BackArrow(Root, theme.HeadingText, HeadingCentre, () =>
            {
                App.I.Audio.PlayButton();
                App.I.Back();
            });
        }

        void OnDestroy()
        {
            if (ads != null) ads.ReadinessChanged -= Refresh;
        }

        Row BuildRow(Transform parent, Theme t)
        {
            Image card = UIFactory.Panel(parent, t.GridBackground, 16, $"Theme_{t.Id}");
            UIFactory.SizedAs(card.gameObject, 170);

            Text name = UIFactory.Label(card.transform, Strings.Get(t.NameKey), 38, t.CardText,
                TextAnchor.MiddleLeft, FontStyle.Bold, "Name");
            name.rectTransform.anchorMin = new Vector2(0, 1);
            name.rectTransform.anchorMax = new Vector2(1, 1);
            name.rectTransform.pivot = new Vector2(0.5f, 1f);
            name.rectTransform.offsetMin = new Vector2(28, 0);
            name.rectTransform.offsetMax = new Vector2(-28, -16);
            name.rectTransform.sizeDelta = new Vector2(name.rectTransform.sizeDelta.x, 50);

            // A strip of the palette, so the choice is visible before committing.
            var swatches = new Image[5];
            for (int i = 0; i < swatches.Length; i++)
            {
                Image swatch = UIFactory.Panel(card.transform, t.TileFills[i * 2], 8, $"Swatch{i}");
                swatch.raycastTarget = false;
                var rect = (RectTransform)swatch.transform;
                rect.anchorMin = new Vector2(0, 0);
                rect.anchorMax = new Vector2(0, 0);
                rect.pivot = new Vector2(0, 0);
                rect.sizeDelta = new Vector2(56, 56);
                rect.anchoredPosition = new Vector2(28 + i * 64, 26);
                swatches[i] = swatch;
            }

            UiButton action = UIFactory.Button(card.transform, "", t.ButtonFill, t.ButtonText,
                () => OnRowClicked(t), 30, 12);
            action.RectTransform.anchorMin = new Vector2(1, 0);
            action.RectTransform.anchorMax = new Vector2(1, 0);
            action.RectTransform.pivot = new Vector2(1, 0);
            action.RectTransform.anchoredPosition = new Vector2(-28, 26);
            action.RectTransform.sizeDelta = new Vector2(260, 68);

            return new Row { Theme = t, Card = card, Name = name, Action = action, Swatches = swatches };
        }

        void OnRowClicked(Theme t)
        {
            App app = App.I;
            app.Audio.PlayButton();

            if (app.Themes.IsUnlocked(t))
            {
                app.Themes.Select(t);
                Refresh();
                return;
            }

            app.Ads.ShowRewarded(RewardedPlacement.UnlockTheme, granted =>
            {
                if (granted)
                {
                    app.Themes.Unlock(t);
                    app.Themes.Select(t);
                }
                else
                {
                    Dialog.Toast(this, app.SafeRoot, app.Theme, Strings.Get(Strings.Key.AdNotReady));
                }
                Refresh();
            });
        }

        protected override void OnShow() => Refresh();

        void Refresh()
        {
            App app = App.I;
            bool adReady = app.Ads.IsRewardedReady(RewardedPlacement.UnlockTheme);
            foreach (Row row in rows)
            {
                bool unlocked = app.Themes.IsUnlocked(row.Theme);
                bool active = app.Theme.Id == row.Theme.Id;

                row.Action.Text = Strings.Get(active ? Strings.Key.ThemeInUse
                    : unlocked ? Strings.Key.ThemeUse
                    : adReady ? Strings.Key.WatchAdToUnlock
                    : Strings.Key.ThemeLocked);
                // No ad, no offer: the row says it is locked instead of a button that would fail.
                row.Action.Button.interactable = unlocked || adReady;

                row.Action.Label.fontSize = unlocked || !adReady ? 30 : 24;
                row.Card.color = row.Theme.GridBackground;
                row.Name.color = row.Theme.CardText;
                row.Action.Tint(row.Theme.ButtonFill, row.Theme.ButtonText);

                // The active theme gets a brighter card so it reads as selected.
                var outline = row.Card.GetComponent<Outline>();
                if (active && outline == null)
                {
                    outline = row.Card.gameObject.AddComponent<Outline>();
                    outline.effectDistance = new Vector2(4, -4);
                }
                if (outline != null)
                {
                    outline.enabled = active;
                    outline.effectColor = row.Theme.Accent;
                }
            }
        }

        public override void ApplyTheme()
        {
            heading.color = App.I.Theme.HeadingText;
            back.color = App.I.Theme.HeadingText;
            Refresh();
        }
    }
}
