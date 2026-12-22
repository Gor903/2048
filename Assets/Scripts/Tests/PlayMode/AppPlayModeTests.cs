using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Tilevault.Core;
using Tilevault.Game;
using Tilevault.Game.Localisation;
using Tilevault.Game.Presentation;
using Tilevault.Game.Screens;
using Tilevault.Game.Services;
using Tilevault.Game.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Tilevault.Tests.PlayMode
{
    // Checks what only a running player shows: the UI is built, input reaches the rules, a game survives a kill.
    public class AppPlayModeTests
    {
        App app;

        static string SavePath => Path.Combine(Application.persistentDataPath, "tilevault.save.json");

        static void WipeSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            WipeSave();
            app = NewApp();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            App.AdServiceOverride = null;
            if (app != null) Object.Destroy(app.gameObject);
            yield return null;
            WipeSave();
        }

        static App NewApp()
        {
            var go = new GameObject("App");
            return go.AddComponent<App>();
        }

        GameScreen Screen => app.GetComponentInChildren<GameScreen>(true);
        SwipeInput Input => Screen.GetComponent<SwipeInput>();

        static string Describe(Board board)
        {
            var sb = new System.Text.StringBuilder();
            for (int y = 0; y < board.Size; y++)
            for (int x = 0; x < board.Size; x++)
                sb.Append(board[x, y]).Append(',');
            return sb.ToString();
        }

        static int CountTiles(Board b)
        {
            int n = 0;
            for (int y = 0; y < b.Size; y++)
            for (int x = 0; x < b.Size; x++)
                if (b[x, y].IsTile) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator App_BuildsItsCanvasAndLandsOnHome()
        {
            yield return null;

            var canvas = app.GetComponentInChildren<Canvas>();
            Assert.IsNotNull(canvas, "No canvas was built.");
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);

            Assert.IsNotNull(app.SafeRoot);
            Assert.IsInstanceOf<HomeScreen>(app.Stack.Current);
        }

        [UnityTest]
        public IEnumerator App_HasExactlyOneEnabledAudioListener()
        {
            yield return null;

            AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude);
            int enabled = listeners.Count(l => l.isActiveAndEnabled);
            Assert.AreEqual(1, enabled, "Without exactly one listener the game is silent.");
        }

        [UnityTest]
        public IEnumerator App_RendersTextWithAUsableFont()
        {
            yield return null;

            Text[] labels = app.GetComponentsInChildren<Text>(true);
            Assert.Greater(labels.Length, 0, "No labels were built at all.");

            foreach (Text label in labels)
                Assert.IsNotNull(label.font, $"Label '{label.name}' has no font, so it would render blank.");
        }

        [UnityTest]
        public IEnumerator BannerInset_LiftsTheUiAboveTheBanner()
        {
            const float BannerShare = 0.1f;
            var fitter = app.SafeRoot.GetComponent<SafeAreaFitter>();
            float before = app.SafeRoot.anchorMin.y;

            fitter.BottomInsetPixels = UnityEngine.Screen.height * BannerShare;
            yield return null;
            Assert.AreEqual(before + BannerShare, app.SafeRoot.anchorMin.y, 0.001f);

            fitter.BottomInsetPixels = 0;
            yield return null;
            Assert.AreEqual(before, app.SafeRoot.anchorMin.y, 0.001f);
        }

        [UnityTest]
        public IEnumerator StartingAGame_DealsTheOpeningPosition()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;

            Assert.IsInstanceOf<GameScreen>(app.Stack.Current);
            Assert.AreEqual(2, CountTiles(Screen.Game.Board));
            Assert.AreEqual(0, Screen.Game.Score);
        }

        [UnityTest]
        public IEnumerator Swiping_MovesTilesAndSpawnsAReplacement()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;

            string before = Describe(Screen.Game.Board);

            // Try each direction until one is a legal move from this opening.
            foreach (Direction d in new[] { Direction.Left, Direction.Up, Direction.Right, Direction.Down })
            {
                Input.Simulate(d);
                yield return new WaitForSeconds(BoardView.MoveDuration + 0.25f);

                if (Describe(Screen.Game.Board) != before)
                {
                    // Equal opening tiles in line merge on the first move, which scores and leaves one fewer.
                    int merged = Screen.Game.Score > 0 ? 1 : 0;
                    Assert.AreEqual(2 - merged + 1, CountTiles(Screen.Game.Board),
                        "Two opening tiles, less any merge, plus one spawned.");
                    yield break;
                }
            }

            Assert.Fail("No direction produced a legal move from the opening position.");
        }

        [UnityTest]
        public IEnumerator BoardView_DrawsOneObjectPerOccupiedCell()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;
            yield return null;   // let the layout pass settle the grid

            var view = app.GetComponentInChildren<BoardView>(true);
            TileView[] drawn = view.GetComponentsInChildren<TileView>(false);

            Assert.AreEqual(CountTiles(Screen.Game.Board), drawn.Length,
                "The view and the rules disagree about how many tiles exist.");
        }

        // A moved view leaves `tiles` during the slide, so a pooling leak only shows once the board is played.
        [UnityTest]
        public IEnumerator BoardView_LeavesNothingBehindOnceThePositionIsPlayed()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;
            yield return null;

            var view = app.GetComponentInChildren<BoardView>(true);
            var order = new[] { Direction.Left, Direction.Up, Direction.Right, Direction.Down };

            for (int move = 0; move < 12; move++)
            {
                Input.Simulate(order[move % order.Length]);
                yield return new WaitForSeconds(BoardView.MoveDuration + 0.25f);

                TileView[] drawn = view.GetComponentsInChildren<TileView>(false);
                Assert.AreEqual(CountTiles(Screen.Game.Board), drawn.Length,
                    $"After move {move + 1} the view shows tiles the rules do not hold. " +
                    "A view that slid must be pooled, not abandoned where it landed.");
            }
        }

        [UnityTest]
        public IEnumerator AGameInProgress_SurvivesTheProcessBeingKilled()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;

            // Make a real move so the saved state is not just the opening.
            foreach (Direction d in new[] { Direction.Left, Direction.Up, Direction.Right, Direction.Down })
            {
                Input.Simulate(d);
                yield return new WaitForSeconds(BoardView.MoveDuration + 0.25f);
                if (Screen.Game.MovesMade > 0) break;
            }

            Assert.Greater(Screen.Game.MovesMade, 0, "Could not make a move to save.");

            string expected = Describe(Screen.Game.Board);
            int expectedScore = Screen.Game.Score;

            Screen.PersistIfPlaying();

            // Kill it the way the OS would, then start over from the save file.
            Object.Destroy(app.gameObject);
            yield return null;

            app = NewApp();
            yield return null;

            Assert.IsTrue(app.Save.Data.hasSavedGame, "Nothing was written to disk.");

            app.ResumeSavedGame();
            yield return null;

            Assert.AreEqual(expected, Describe(Screen.Game.Board), "The restored board differs.");
            Assert.AreEqual(expectedScore, Screen.Game.Score, "The restored score differs.");
        }

        [UnityTest]
        public IEnumerator PlayButton_StartsPreferredModeInsteadOfResumingAnotherMode()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;

            foreach (Direction d in new[] { Direction.Left, Direction.Up, Direction.Right, Direction.Down })
            {
                Input.Simulate(d);
                yield return new WaitForSeconds(BoardView.MoveDuration + 0.25f);
                if (Screen.Game.MovesMade > 0) break;
            }

            Screen.PersistIfPlaying();
            Assert.IsTrue(app.Save.Data.hasSavedGame, "Nothing was saved to resume.");

            app.GoHome();
            app.Save.Data.preferredMode = (int)GameMode.Stones;
            yield return null;

            Transform play = app.GetComponentInChildren<HomeScreen>(true).transform.Find("Menu/Button_" + Strings.Get(Strings.Key.Play));
            Assert.IsNotNull(play, "Play button not found.");
            play.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.AreEqual(GameMode.Stones, Screen.Game.Mode, "Play resumed the saved game of another mode.");
            Assert.AreEqual(0, Screen.Game.MovesMade, "A fresh game was expected.");
        }

        [UnityTest]
        public IEnumerator SettingsSurviveARestart()
        {
            app.Audio.Enabled = false;
            app.Haptics.Enabled = false;
            yield return null;

            Object.Destroy(app.gameObject);
            yield return null;

            app = NewApp();
            yield return null;

            Assert.IsFalse(app.Audio.Enabled, "Sound setting was not persisted.");
            Assert.IsFalse(app.Haptics.Enabled, "Vibration setting was not persisted.");
        }

        [UnityTest]
        public IEnumerator BestScoreIsKeptPerSizeAndMode()
        {
            app.Save.SubmitScore(4, GameMode.Classic, 5000);
            yield return null;

            Assert.AreEqual(5000, app.Save.BestScore(4, GameMode.Classic));
            Assert.AreEqual(0, app.Save.BestScore(4, GameMode.Stones), "Modes must not share a slot.");
            Assert.AreEqual(0, app.Save.BestScore(5, GameMode.Classic), "Sizes must not share a slot.");
        }

        [UnityTest]
        public IEnumerator ChangingTheme_RepaintsAndPersists()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;

            Assert.AreEqual("classic", app.Theme.Id);

            app.Themes.Select(Theme.Dark);
            yield return null;

            Assert.AreEqual("dark", app.Theme.Id);

            Object.Destroy(app.gameObject);
            yield return null;
            app = NewApp();
            yield return null;

            Assert.AreEqual("dark", app.Theme.Id, "Theme choice was not persisted.");
        }

        [UnityTest]
        public IEnumerator ChangingTheme_RecoloursPauseControlAndOverlays()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;

            app.Themes.Select(Theme.Dark);
            yield return null;

            Transform root = Screen.transform;
            Transform pause = root.Find("Controls/Button_" + Strings.Get(Strings.Key.Pause));
            Assert.IsNotNull(pause, "Pause button not found.");
            Assert.AreEqual(Theme.Dark.ButtonFill, pause.GetComponent<Image>().color, "pause fill");
            Assert.AreEqual(Theme.Dark.ButtonText, pause.GetComponentInChildren<Text>(true).color, "pause text");

            foreach (string overlay in new[] { "PauseOverlay", "GameOverOverlay", "WinOverlay" })
            {
                Transform panel = root.Find(overlay + "/Panel");
                Assert.IsNotNull(panel, overlay + " panel not found.");
                Assert.AreEqual(Theme.Dark.PanelBackground, panel.GetComponent<Image>().color, overlay + " panel");
                Assert.AreEqual(Theme.Dark.HeadingText, panel.Find("Title").GetComponent<Text>().color, overlay + " title");

                Transform buttons = panel.Find("Buttons");
                Assert.Greater(buttons.childCount, 0, overlay + " has no buttons.");
                foreach (Transform button in buttons)
                {
                    Assert.AreEqual(Theme.Dark.ButtonFill, button.GetComponent<Image>().color, $"{overlay} {button.name} fill");
                    Assert.AreEqual(Theme.Dark.ButtonText, button.GetComponentInChildren<Text>(true).color, $"{overlay} {button.name} text");
                }
            }
        }

        // Scripted consent scope and ad loading: the real service only reports them on a device.
        sealed class FakeAdService : IAdService
        {
            public float BannerHeightPixels => 0;
            public bool PrivacyOptionsRequired { get; private set; }
            public event System.Action BannerHeightChanged { add { } remove { } }
            public event System.Action PrivacyOptionsRequiredChanged;

            public void Set(bool required)
            {
                PrivacyOptionsRequired = required;
                PrivacyOptionsRequiredChanged?.Invoke();
            }

            public event System.Action ReadinessChanged;

            bool ready;
            public int Shown { get; private set; }

            public void SetReady(bool value)
            {
                ready = value;
                ReadinessChanged?.Invoke();
            }

            public bool IsRewardedReady(RewardedPlacement placement) => ready;

            public void Init() { }

            public void ShowRewarded(RewardedPlacement placement, System.Action<bool> onReward)
            {
                Shown++;
                onReward?.Invoke(ready);
            }

            public void ShowPrivacyOptions() { }
        }

        GameObject PrivacyRow => app.GetComponentsInChildren<SettingsScreen>(true)[0].transform.Find("Options/Privacy")?.gameObject;

        FakeAdService fake;

        IEnumerator RestartWithFakeAds()
        {
            Object.Destroy(app.gameObject);
            yield return null;

            fake = new FakeAdService();
            App.AdServiceOverride = () => fake;
            app = NewApp();
            yield return null;
        }

        static void Click(Transform button)
        {
            Assert.IsNotNull(button, "Button not found.");
            button.GetComponent<Button>().onClick.Invoke();
        }

        Transform Control(string key) => Screen.transform.Find("Controls/Button_" + Strings.Get(key));
        Transform OpenDialog => app.OverlayRoot.Find("Dialog");
        Transform DialogButton(string key) => OpenDialog.Find("Panel/Buttons/Button_" + Strings.Get(key));

        [UnityTest]
        public IEnumerator BackArrow_IsOnEveryScreenButHome()
        {
            yield return null;
            Assert.IsNull(app.GetComponentInChildren<HomeScreen>(true).transform.Find("Back"));

            foreach (System.Action open in new System.Action[] { app.OpenMode, app.OpenThemes, app.OpenSettings })
            {
                open();
                Transform arrow = app.Stack.Current.transform.Find("Back");
                Click(arrow);
                yield return null;
                Assert.IsInstanceOf<HomeScreen>(app.Stack.Current, "The arrow did not lead back to Home.");
            }
        }

        [UnityTest]
        public IEnumerator BackArrow_InAGameOpensThePauseMenu()
        {
            app.StartGame(4, GameMode.Classic);
            yield return null;

            Click(Screen.transform.Find("Back"));
            yield return null;

            Assert.IsInstanceOf<GameScreen>(app.Stack.Current, "One tap must not throw a game away.");
            Assert.IsTrue(Screen.transform.Find("PauseOverlay").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Back_ClosesAnOpenDialogFirst()
        {
            yield return null;
            app.Back();
            Assert.IsNotNull(OpenDialog, "Back on Home asks before leaving.");

            app.Back();
            yield return null;
            Assert.IsNull(OpenDialog, "A second back must close the dialog, not stack another.");
        }

        [UnityTest]
        public IEnumerator ContinueOffer_ShowsOnlyWhileAnAdIsLoaded()
        {
            yield return RestartWithFakeAds();
            GameObject offer = Screen.transform.Find("GameOverOverlay/Panel/Buttons/Button_" + Strings.Get(Strings.Key.KeepPlaying)).gameObject;

            Assert.IsFalse(offer.activeSelf, "Hidden before an ad loads.");
            fake.SetReady(true);
            Assert.IsTrue(offer.activeSelf, "Shown once an ad loads.");
            fake.SetReady(false);
            Assert.IsFalse(offer.activeSelf, "Hidden again once the ad is used.");
        }

        [UnityTest]
        public IEnumerator LockedTheme_OffersAnAdOnlyWhileOneIsLoaded()
        {
            yield return RestartWithFakeAds();
            app.OpenThemes();
            Transform card = app.Stack.Current.GetComponentsInChildren<Transform>(true).First(t => t.name == "Theme_neon");
            Button action = card.GetComponentInChildren<Button>(true);
            Text label = action.GetComponentInChildren<Text>(true);

            Assert.IsFalse(action.interactable);
            Assert.AreEqual(Strings.Get(Strings.Key.ThemeLocked), label.text);

            fake.SetReady(true);
            Assert.IsTrue(action.interactable);
            Assert.AreEqual(Strings.Get(Strings.Key.WatchAdToUnlock), label.text);
        }

        [UnityTest]
        public IEnumerator EmptyPowerUp_AsksBeforePlayingAnAd()
        {
            yield return RestartWithFakeAds();
            app.StartGame(4, GameMode.Classic);
            yield return null;
            fake.SetReady(true);
            SpendShuffles();

            Click(Control(Strings.Key.Shuffle));
            Assert.AreEqual(0, fake.Shown, "The ad started without asking.");
            Assert.IsNotNull(OpenDialog, "No offer was shown.");
            Assert.IsFalse(Input.Enabled, "Swipes must not move tiles under the dialog.");

            Click(DialogButton(Strings.Key.Cancel));
            yield return null;
            Assert.AreEqual(0, fake.Shown);
            Assert.IsTrue(Input.Enabled, "Cancel must give the board back.");

            Click(Control(Strings.Key.Shuffle));
            Click(DialogButton(Strings.Key.WatchAd));
            Assert.AreEqual(1, fake.Shown);
            Assert.AreEqual(GameConfig.ChargesPerRewardedAd, Screen.Game.ChargesOf(PowerUp.Shuffle));
            Assert.IsTrue(Input.Enabled);
        }

        [UnityTest]
        public IEnumerator EmptyPowerUp_OffersNothingWithoutAnAd()
        {
            yield return RestartWithFakeAds();
            app.StartGame(4, GameMode.Classic);
            yield return null;
            SpendShuffles();

            Click(Control(Strings.Key.Shuffle));
            Assert.IsNull(OpenDialog);
            Assert.AreEqual(0, fake.Shown);
            Assert.IsNotNull(app.SafeRoot.Find("Toast"), "The message must sit above the banner, inside the safe area.");
        }

        [UnityTest]
        public IEnumerator UndoWithNothingToUndo_OffersNoAd()
        {
            yield return RestartWithFakeAds();
            app.StartGame(4, GameMode.Classic);
            yield return null;
            fake.SetReady(true);

            Click(Control(Strings.Key.Undo));
            Assert.IsNull(OpenDialog, "Charges are left, so an ad would buy nothing.");
            Assert.AreEqual(0, fake.Shown);
        }

        void SpendShuffles()
        {
            while (Screen.Game.ChargesOf(PowerUp.Shuffle) > 0) Assert.IsTrue(Screen.Game.UseShuffle());
        }

        [UnityTest]
        public IEnumerator PrivacyPolicyRow_IsAlwaysShown()
        {
            yield return null;

            Transform row = app.GetComponentsInChildren<SettingsScreen>(true)[0].transform.Find("Options/Policy");
            Assert.IsNotNull(row, "Privacy policy row was not built.");
            Assert.IsTrue(row.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator PrivacyRow_FollowsConsentScope()
        {
            yield return RestartWithFakeAds();

            Assert.IsNotNull(PrivacyRow, "Privacy row was not built.");
            Assert.IsFalse(PrivacyRow.activeSelf, "Hidden until consent applies.");

            fake.Set(true);
            Assert.IsTrue(PrivacyRow.activeSelf, "Shown once the privacy form is required.");

            fake.Set(false);
            Assert.IsFalse(PrivacyRow.activeSelf, "Hidden again when it stops being required.");
        }

        [UnityTest]
        public IEnumerator PrivacyRow_HiddenWithoutAdSdk()
        {
            yield return null;

            Assert.IsNotNull(PrivacyRow, "Privacy row was not built.");
            Assert.IsFalse(PrivacyRow.activeSelf);
        }

        [UnityTest]
        public IEnumerator LockedThemesCannotBeSelected()
        {
            yield return null;

            Assert.IsFalse(app.Themes.IsUnlocked(Theme.Sunset));
            Assert.IsFalse(app.Themes.Select(Theme.Sunset), "A locked theme must refuse selection.");
            Assert.AreEqual("classic", app.Theme.Id);

            Assert.IsFalse(app.Themes.IsUnlocked(Theme.Neon));
            Assert.IsFalse(app.Themes.Select(Theme.Neon), "A locked catalog theme must refuse selection.");
            Assert.AreEqual("classic", app.Theme.Id);
        }

        [UnityTest]
        public IEnumerator ThemeInUse_StaysUnlockedAfterItBecomesLocked()
        {
            Object.Destroy(app.gameObject);
            yield return null;

            File.WriteAllText(SavePath, JsonUtility.ToJson(new SaveData { themeId = "neon" }));
            app = NewApp();
            yield return null;

            Assert.AreEqual("neon", app.Theme.Id);
            Assert.IsTrue(app.Themes.IsUnlocked(Theme.Neon), "A theme in use must stay unlocked.");
            Assert.IsFalse(app.Themes.IsUnlocked(Theme.Ocean), "Other locked themes must stay locked.");
        }

        [UnityTest]
        public IEnumerator DailyChallenge_IsTheSameBoardTwiceRunning()
        {
            app.StartDaily();
            yield return null;
            string first = Describe(Screen.Game.Board);

            app.StartDaily();
            yield return null;
            string second = Describe(Screen.Game.Board);

            Assert.AreEqual(first, second, "The daily board must not change between attempts.");
        }

        [UnityTest]
        public IEnumerator DailyChallenge_IsNotSavedAsAResumableGame()
        {
            app.StartDaily();
            yield return null;

            Screen.PersistIfPlaying();

            Assert.IsFalse(app.Save.Data.hasSavedGame,
                "Resuming the daily from a save would let a player retry a scored attempt.");
        }
    }
}
