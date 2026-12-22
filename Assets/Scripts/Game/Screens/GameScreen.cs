using System;
using System.Collections.Generic;
using Tilevault.Core;
using Tilevault.Game.Localisation;
using Tilevault.Game.Presentation;
using Tilevault.Game.Services;
using Tilevault.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Tilevault.Game.Screens
{
    // Owns the GameState; everything here reads it or calls into it and never reimplements a rule.
    public sealed class GameScreen : UiScreen
    {
        GameState game;
        BoardView board;
        SwipeInput input;

        // Delete has no sound of its own; it borrows the lowest merge tone.
        const int DeleteSoundValue = 4;

        Image scoreBox;
        Image bestBox;
        Text scoreCaption, scoreValue;
        Text bestCaption, bestValue;
        Text modeLabel;

        UiButton undo, delete, shuffle, pause, keepPlaying;
        Image back;
        IAdService ads;

        GameObject pauseOverlay, overOverlay, winOverlay;
        Text overTitle, overScore, overBest;
        Text winTitle;
        Text pauseTitle;
        readonly List<Image> overlayPanels = new List<Image>();
        readonly List<UiButton> panelButtons = new List<UiButton>();

        Text hint;

        bool deleteMode;
        bool isDaily;
        int dailyDay;
        bool scoreSubmitted;
        bool newBest;

        public GameState Game => game;

        protected override void BuildContent()
        {
            Theme theme = App.I.Theme;

            BuildHeader(theme);
            BuildControls(theme);
            BuildBoardArea(theme);
            BuildHint(theme);

            input = gameObject.AddComponent<SwipeInput>();
            input.Swiped += OnSwipe;

            pauseOverlay = BuildPauseOverlay(theme);
            overOverlay = BuildGameOverOverlay(theme);
            winOverlay = BuildWinOverlay(theme);

            ads = App.I.Ads;
            ads.ReadinessChanged += RefreshAdOffer;
            RefreshAdOffer();
        }

        void OnDestroy()
        {
            if (ads != null) ads.ReadinessChanged -= RefreshAdOffer;
        }

        void RefreshAdOffer() =>
            keepPlaying.GameObject.SetActive(ads.IsRewardedReady(RewardedPlacement.ContinueAfterGameOver));

        // The middle of the score boxes, which share this row.
        const float HeaderCentre = 84;

        void BuildHeader(Theme theme)
        {
            back = UIFactory.BackArrow(Root, theme.HeadingText, HeaderCentre, () => App.I.Back());

            modeLabel = UIFactory.Label(Root, "", 34, theme.HeadingText,
                TextAnchor.MiddleLeft, FontStyle.Bold, "ModeLabel");
            modeLabel.rectTransform.anchorMin = new Vector2(0, 1);
            modeLabel.rectTransform.anchorMax = new Vector2(0, 1);
            modeLabel.rectTransform.pivot = new Vector2(0, 0.5f);
            modeLabel.rectTransform.anchoredPosition = new Vector2(UIFactory.BackTapSize, -HeaderCentre);
            modeLabel.rectTransform.sizeDelta = new Vector2(420, 56);

            scoreBox = ScoreBox(theme, out scoreCaption, out scoreValue, Strings.Key.Score, -450);
            bestBox = ScoreBox(theme, out bestCaption, out bestValue, Strings.Key.Best, -230);
        }

        Image ScoreBox(Theme theme, out Text caption, out Text value, string captionKey, float xOffset)
        {
            Image box = UIFactory.Panel(Root, theme.GridBackground, 12, $"Box_{captionKey}");
            var rect = (RectTransform)box.transform;
            rect.anchorMin = new Vector2(1, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(xOffset, -28);
            rect.sizeDelta = new Vector2(200, 112);

            caption = UIFactory.Label(box.transform, Strings.Get(captionKey), 24, theme.ButtonText,
                TextAnchor.UpperCenter, FontStyle.Bold, "Caption");
            UIFactory.Fill(caption.rectTransform, 6, 6, 12, 60);

            value = UIFactory.Label(box.transform, "0", 40, theme.ButtonText,
                TextAnchor.LowerCenter, FontStyle.Bold, "Value");
            UIFactory.Fill(value.rectTransform, 6, 6, 44, 12);

            return box;
        }

        void BuildControls(Theme theme)
        {
            HorizontalLayoutGroup row = UIFactory.Row(Root, 16, new RectOffset(36, 36, 0, 0), "Controls");
            var rect = (RectTransform)row.transform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0, -170);
            rect.sizeDelta = new Vector2(0, 96);

            undo = Control(row.transform, theme, Strings.Key.Undo, OnUndo);
            delete = Control(row.transform, theme, Strings.Key.Delete, OnDelete);
            shuffle = Control(row.transform, theme, Strings.Key.Shuffle, OnShuffle);
            pause = Control(row.transform, theme, Strings.Key.Pause, OnPause);
        }

        UiButton Control(Transform parent, Theme theme, string key, Action onClick)
        {
            UiButton button = UIFactory.Button(parent, Strings.Get(key), theme.ButtonFill,
                theme.ButtonText, onClick, 26, 12);
            UIFactory.SizedAs(button.GameObject, 96);
            return button;
        }

        void BuildBoardArea(Theme theme)
        {
            RectTransform area = UIFactory.Rect("BoardArea", Root);
            area.anchorMin = new Vector2(0, 0);
            area.anchorMax = new Vector2(1, 1);
            // Leaves the header and controls above, and room for a banner below.
            area.offsetMin = new Vector2(36, 330);
            area.offsetMax = new Vector2(-36, -300);

            board = BoardView.Create(area, theme);
            UIFactory.Fill(board.GetComponent<RectTransform>());

            // Keeps the grid square on every aspect ratio without maths here.
            var fitter = board.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;

            board.TileTapped += OnTileTapped;
        }

        void BuildHint(Theme theme)
        {
            hint = UIFactory.Label(Root, Strings.Get(Strings.Key.SwipeHint), 30, theme.HeadingText,
                TextAnchor.MiddleCenter, FontStyle.Normal, "Hint");
            hint.rectTransform.anchorMin = new Vector2(0, 0);
            hint.rectTransform.anchorMax = new Vector2(1, 0);
            hint.rectTransform.pivot = new Vector2(0.5f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(0, 110);
            hint.rectTransform.sizeDelta = new Vector2(0, 50);
            hint.gameObject.SetActive(false);
        }

        RectTransform OverlayShade(string name, out Image panel, float panelHeight)
        {
            RectTransform shade = UIFactory.Rect(name, Root);
            UIFactory.Fill(shade);

            var blocker = shade.gameObject.AddComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0.6f);
            blocker.sprite = SpriteFactory.White;

            panel = UIFactory.Panel(shade, App.I.Theme.PanelBackground, 20, "Panel");
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(680, panelHeight);

            overlayPanels.Add(panel);
            shade.gameObject.SetActive(false);
            return shade;
        }

        static Transform ButtonColumn(Transform panel, float height)
        {
            VerticalLayoutGroup column = UIFactory.Column(panel, 18, new RectOffset(48, 48, 0, 0), "Buttons");
            var rect = (RectTransform)column.transform;
            rect.anchorMin = new Vector2(0, 0);
            rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0, 40);
            rect.sizeDelta = new Vector2(0, height);
            return column.transform;
        }

        GameObject BuildPauseOverlay(Theme theme)
        {
            RectTransform shade = OverlayShade("PauseOverlay", out Image panel, 540);
            pauseTitle = UIFactory.TopLabel(panel.transform, Strings.Get(Strings.Key.Paused), 56, theme.HeadingText, 36, 80, "Title");

            Transform buttons = ButtonColumn(panel.transform, 370);
            PanelButton(buttons, Strings.Key.Resume, () => SetPaused(false));
            PanelButton(buttons, Strings.Key.Restart, RestartSame);
            PanelButton(buttons, Strings.Key.Home, GoHome);

            return shade.gameObject;
        }

        GameObject BuildGameOverOverlay(Theme theme)
        {
            RectTransform shade = OverlayShade("GameOverOverlay", out Image panel, 640);
            overTitle = UIFactory.TopLabel(panel.transform, Strings.Get(Strings.Key.GameOver), 56, theme.HeadingText, 32, 76, "Title");
            overScore = UIFactory.TopLabel(panel.transform, "", 40, theme.HeadingText, 116, 56, "Score");
            overBest = UIFactory.TopLabel(panel.transform, "", 30, theme.Accent, 174, 44, "Best");

            Transform buttons = ButtonColumn(panel.transform, 370);
            keepPlaying = PanelButton(buttons, Strings.Key.KeepPlaying, OnContinueWithAd);
            PanelButton(buttons, Strings.Key.Retry, RestartSame);
            PanelButton(buttons, Strings.Key.Home, GoHome);

            return shade.gameObject;
        }

        GameObject BuildWinOverlay(Theme theme)
        {
            RectTransform shade = OverlayShade("WinOverlay", out Image panel, 460);
            winTitle = UIFactory.TopLabel(panel.transform, "", 48, theme.HeadingText, 44, 90, "Title");

            Transform buttons = ButtonColumn(panel.transform, 250);
            PanelButton(buttons, Strings.Key.KeepGoing, () =>
            {
                game.WinAcknowledged = true;
                winOverlay.SetActive(false);
                input.Enabled = true;
            });
            PanelButton(buttons, Strings.Key.Home, GoHome);

            return shade.gameObject;
        }

        UiButton PanelButton(Transform parent, string key, Action onClick)
        {
            UiButton button = UIFactory.Button(parent, Strings.Get(key), App.I.Theme.ButtonFill,
                App.I.Theme.ButtonText, () =>
                {
                    App.I.Audio.PlayButton();
                    onClick();
                }, 34, 14);
            UIFactory.SizedAs(button.GameObject, 100);
            panelButtons.Add(button);
            return button;
        }

        public void StartNew(int size, GameMode mode)
        {
            isDaily = false;
            dailyDay = 0;
            scoreSubmitted = false;

            ulong seed = (ulong)DateTime.UtcNow.Ticks;
            game = new GameState(size, mode, seed);
            AfterStart();
        }

        public void StartDaily()
        {
            isDaily = true;
            DateTime today = DateTime.UtcNow;
            dailyDay = DailySeed.DayNumber(today);
            scoreSubmitted = false;

            game = new GameState(GameConfig.DefaultSize, GameMode.Classic, DailySeed.ForDate(today));
            AfterStart();
        }

        public bool ResumeSaved()
        {
            if (!App.I.Save.TryRestoreGame(out GameState restored)) return false;

            isDaily = false;
            scoreSubmitted = false;
            game = restored;
            AfterStart();
            return true;
        }

        void AfterStart()
        {
            deleteMode = false;
            board.Build(game.Size);
            board.Track(game.Board);
            input.Enabled = true;

            pauseOverlay.SetActive(false);
            overOverlay.SetActive(false);
            winOverlay.SetActive(false);

            ShowHintIfFirstTime();
            Refresh();
            PersistIfPlaying();
        }

        void ShowHintIfFirstTime()
        {
            bool first = !App.I.Save.Data.hasSeenSwipeHint;
            hint.gameObject.SetActive(first);
            if (!first) return;

            App.I.Save.Data.hasSeenSwipeHint = true;
            App.I.Save.Save();
        }

        void OnSwipe(Direction direction)
        {
            if (game == null || board.Animating) return;
            if (pauseOverlay.activeSelf || overOverlay.activeSelf || winOverlay.activeSelf) return;

            if (deleteMode) { SetDeleteMode(false); return; }

            MoveResult result = game.Move(direction);
            if (!result.Changed) return;

            hint.gameObject.SetActive(false);
            input.Enabled = false;

            App.I.Audio.PlayMove();
            if (result.HighestMerge > 0)
            {
                App.I.Audio.PlayMerge(result.HighestMerge);
                App.I.Haptics.Light();
            }

            StartCoroutine(board.AnimateMove(result, game.Board, AfterMove));
            Refresh();
        }

        void AfterMove()
        {
            input.Enabled = true;
            Refresh();
            PersistIfPlaying();

            if (game.HasWon && !game.WinAcknowledged)
            {
                ShowWin();
                return;
            }

            if (game.IsGameOver) ShowGameOver();
        }

        void OnTileTapped(int x, int y)
        {
            if (!deleteMode || game == null) return;

            if (game.UseDelete(x, y))
            {
                App.I.Audio.PlayMerge(DeleteSoundValue);
                App.I.Haptics.Medium();
                board.Track(game.Board);
            }

            SetDeleteMode(false);
            Refresh();
            PersistIfPlaying();
        }

        void OnUndo()
        {
            if (game == null || board.Animating) return;
            App.I.Audio.PlayButton();

            // Charges left but no move to take back: an ad would buy nothing.
            if (!game.CanUndo && game.ChargesOf(PowerUp.Undo) > 0) return;

            if (!game.CanUndo)
            {
                OfferCharges(PowerUp.Undo, Strings.Key.Undo);
                return;
            }

            game.Undo();
            board.Track(game.Board);
            Refresh();
            PersistIfPlaying();
        }

        void OnDelete()
        {
            if (game == null || board.Animating) return;
            App.I.Audio.PlayButton();

            if (game.ChargesOf(PowerUp.Delete) <= 0)
            {
                OfferCharges(PowerUp.Delete, Strings.Key.Delete);
                return;
            }

            SetDeleteMode(!deleteMode);
        }

        void OnShuffle()
        {
            if (game == null || board.Animating) return;
            App.I.Audio.PlayButton();

            if (game.ChargesOf(PowerUp.Shuffle) <= 0)
            {
                OfferCharges(PowerUp.Shuffle, Strings.Key.Shuffle);
                return;
            }

            if (game.UseShuffle())
            {
                App.I.Haptics.Medium();
                board.Track(game.Board);
                Refresh();
                PersistIfPlaying();
            }
        }

        void SetDeleteMode(bool on)
        {
            deleteMode = on;
            hint.gameObject.SetActive(on);
            if (on) hint.text = Strings.Get(Strings.Key.TapTileToRemove);
            Refresh();
        }

        // Asks first: the last charge and the ad sit under the same button, so a fast tapper would start one by accident.
        void OfferCharges(PowerUp powerUp, string nameKey)
        {
            App app = App.I;
            if (!app.Ads.IsRewardedReady(RewardedPlacement.ExtraCharges))
            {
                Dialog.Toast(this, app.SafeRoot, app.Theme, Strings.Get(Strings.Key.OutOfCharges));
                return;
            }

            // Swipes are read straight from the pointer, so the dialog alone would not stop them.
            input.Enabled = false;
            Dialog.Confirm(app.OverlayRoot, app.Theme,
                Strings.Get(Strings.Key.OfferCharges, GameConfig.ChargesPerRewardedAd, Strings.Get(nameKey)),
                Strings.Get(Strings.Key.WatchAd),
                Strings.Get(Strings.Key.Cancel),
                () =>
                {
                    input.Enabled = true;
                    WatchForCharges(powerUp);
                },
                () => input.Enabled = true);
        }

        void WatchForCharges(PowerUp powerUp)
        {
            App app = App.I;
            app.Ads.ShowRewarded(RewardedPlacement.ExtraCharges, granted =>
            {
                if (granted)
                {
                    game.AddCharges(powerUp, GameConfig.ChargesPerRewardedAd);
                    Refresh();
                }
                else
                {
                    Dialog.Toast(this, app.SafeRoot, app.Theme, Strings.Get(Strings.Key.AdNotReady));
                }
            });
        }

        void OnPause() => SetPaused(true);

        void SetPaused(bool paused)
        {
            App.I.Audio.PlayButton();
            pauseOverlay.SetActive(paused);
            input.Enabled = !paused;
            if (paused) PersistIfPlaying();
        }

        void ShowWin()
        {
            input.Enabled = false;
            winTitle.text = Strings.Get(Strings.Key.YouReached, game.WinTarget);
            winOverlay.SetActive(true);
            App.I.Audio.PlayWin();
            App.I.Haptics.Heavy();
        }

        void ShowGameOver()
        {
            input.Enabled = false;
            App.I.Audio.PlayGameOver();
            App.I.Haptics.Heavy();

            SubmitScore();

            overScore.text = Strings.Get(Strings.Key.ScoreValue, game.Score);
            overBest.text = newBest ? Strings.Get(Strings.Key.NewBest) : "";
            overOverlay.SetActive(true);

            App.I.Save.ClearGame();
        }

        void SubmitScore()
        {
            if (scoreSubmitted) return;
            scoreSubmitted = true;

            if (isDaily)
            {
                App.I.Save.RecordDaily(dailyDay, game.Score);
                newBest = false;
                return;
            }

            newBest = App.I.Save.SubmitScore(game.Size, game.Mode, game.Score);
        }

        void OnContinueWithAd()
        {
            App app = App.I;
            app.Ads.ShowRewarded(RewardedPlacement.ContinueAfterGameOver, granted =>
            {
                if (!granted)
                {
                    Dialog.Toast(this, app.SafeRoot, app.Theme, Strings.Get(Strings.Key.AdNotReady));
                    return;
                }

                game.ClearSmallestTiles(GameConfig.TilesClearedOnContinue);
                scoreSubmitted = false;
                overOverlay.SetActive(false);
                input.Enabled = true;
                board.Track(game.Board);
                Refresh();
            });
        }

        void RestartSame()
        {
            if (isDaily) StartDaily();
            else StartNew(game.Size, game.Mode);
        }

        void GoHome()
        {
            PersistIfPlaying();
            App.I.GoHome();
        }

        // Called on pause, focus loss and quit, so a kill never loses a game.
        public void PersistIfPlaying()
        {
            if (game == null || isDaily) return;
            if (game.IsGameOver) return;
            App.I.Save.StoreGame(game);
        }

        void Refresh()
        {
            if (game == null) return;

            scoreValue.text = game.Score.ToString();
            bestValue.text = isDaily
                ? App.I.Save.Data.dailyBestScore.ToString()
                : App.I.Save.BestScore(game.Size, game.Mode).ToString();

            modeLabel.text = isDaily
                ? Strings.Get(Strings.Key.DailyChallenge)
                : $"{Strings.ModeName(game.Mode)} {Strings.SizeLabel(game.Size)}";

            Theme theme = App.I.Theme;
            Color dim = UIFactory.Dimmed(theme.ButtonFill);

            ShowCharges(undo, Strings.Key.Undo, PowerUp.Undo, game.CanUndo ? theme.ButtonFill : dim);
            ShowCharges(delete, Strings.Key.Delete, PowerUp.Delete,
                deleteMode ? theme.Accent : game.ChargesOf(PowerUp.Delete) > 0 ? theme.ButtonFill : dim);
            ShowCharges(shuffle, Strings.Key.Shuffle, PowerUp.Shuffle,
                game.ChargesOf(PowerUp.Shuffle) > 0 ? theme.ButtonFill : dim);
        }

        void ShowCharges(UiButton button, string key, PowerUp powerUp, Color fill)
        {
            button.Text = $"{Strings.Get(key)} {game.ChargesOf(powerUp)}";
            button.Tint(fill, App.I.Theme.ButtonText);
        }

        protected override void OnShow()
        {
            if (game == null) return;
            board.Track(game.Board);
            // A move interrupted by hiding the screen never ran AfterMove, so input is re-derived here.
            input.Enabled = !pauseOverlay.activeSelf && !overOverlay.activeSelf && !winOverlay.activeSelf;
            Refresh();
        }

        protected override void OnHide() => PersistIfPlaying();

        public override bool OnBack()
        {
            if (deleteMode) { SetDeleteMode(false); return true; }
            if (winOverlay.activeSelf) return true;

            if (overOverlay.activeSelf)
            {
                GoHome();
                return true;
            }

            if (pauseOverlay.activeSelf)
            {
                SetPaused(false);
                return true;
            }

            SetPaused(true);
            return true;
        }

        public override void ApplyTheme()
        {
            Theme theme = App.I.Theme;
            if (board != null) board.SetTheme(theme);

            foreach (UiButton b in new[] { undo, delete, shuffle, pause })
                b.Tint(theme.ButtonFill, theme.ButtonText);
            foreach (Image panel in overlayPanels) panel.color = theme.PanelBackground;
            foreach (UiButton b in panelButtons) b.Tint(theme.ButtonFill, theme.ButtonText);
            if (pauseTitle != null) pauseTitle.color = theme.HeadingText;

            scoreBox.color = theme.GridBackground;
            bestBox.color = theme.GridBackground;
            scoreCaption.color = theme.ButtonText;
            scoreValue.color = theme.ButtonText;
            bestCaption.color = theme.ButtonText;
            bestValue.color = theme.ButtonText;
            modeLabel.color = theme.HeadingText;
            back.color = theme.HeadingText;
            hint.color = theme.HeadingText;

            if (overTitle != null) overTitle.color = theme.HeadingText;
            if (overScore != null) overScore.color = theme.HeadingText;
            if (overBest != null) overBest.color = theme.Accent;
            if (winTitle != null) winTitle.color = theme.HeadingText;

            if (game != null)
            {
                board.Track(game.Board);
                Refresh();
            }
        }

#if UNITY_EDITOR
        // Screenshot seams, editor-only by compilation; captures play real seeded moves, not hand-placed boards.
        public void CaptureStart(int size, GameMode mode, ulong seed)
        {
            isDaily = false;
            scoreSubmitted = false;
            game = new GameState(size, mode, seed);
            deleteMode = false;
            board.Build(size);
            board.Track(game.Board);
            CaptureHideOverlays();
            hint.gameObject.SetActive(false);
            Refresh();
        }

        public void CapturePlay(Direction direction)
        {
            if (game == null) return;
            game.Move(direction);
            board.Track(game.Board);
            Refresh();
        }

        public void CaptureShowGameOver(int score)
        {
            overScore.text = Strings.Get(Strings.Key.ScoreValue, score);
            overBest.text = Strings.Get(Strings.Key.NewBest);
            overOverlay.SetActive(true);
        }

        public void CaptureShowWin(int target)
        {
            winTitle.text = Strings.Get(Strings.Key.YouReached, target);
            winOverlay.SetActive(true);
        }

        // In the editor no frame ticks, so the layout settles only when forced.
        public void CaptureRelayout()
        {
            if (game != null) board.Relayout(game.Board);
        }

        public void CaptureHideOverlays()
        {
            overOverlay.SetActive(false);
            winOverlay.SetActive(false);
            pauseOverlay.SetActive(false);
        }
#endif
    }
}
