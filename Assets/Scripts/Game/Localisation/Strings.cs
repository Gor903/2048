using System.Collections.Generic;
using Tilevault.Core;

namespace Tilevault.Game.Localisation
{
    // Views never hold a literal, so adding a language is a new table rather than a search through the scene.
    public static class Strings
    {
        public const string Lang_English = "en";

        static string current = Lang_English;

        static readonly Dictionary<string, Dictionary<string, string>> Tables;

        // A static constructor, not an initialiser: initialisers run in textual order and the tables sit below.
        static Strings()
        {
            Tables = new Dictionary<string, Dictionary<string, string>>
            {
                [Lang_English] = English
            };
        }

        public static string CurrentLanguage => current;

        public static IEnumerable<string> AvailableLanguages => Tables.Keys;

        public static void SelectLanguage(string twoLetterIsoCode)
        {
            current = Tables.ContainsKey(twoLetterIsoCode) ? twoLetterIsoCode : Lang_English;
        }

        public static string Get(string key)
        {
            Dictionary<string, string> table = Tables[current];
            if (table.TryGetValue(key, out string value)) return value;

            // A missing translation is a content bug, not a crash: English, then the key so a screenshot shows it.
            if (current != Lang_English && English.TryGetValue(key, out value)) return value;
            return key;
        }

        public static string Get(string key, object arg0) => string.Format(Get(key), arg0);
        public static string Get(string key, object arg0, object arg1) => string.Format(Get(key), arg0, arg1);

        // Translated entries, not formatted numbers: languages differ in separators and digits.
        public static string SizeLabel(int size)
        {
            switch (size)
            {
                case 3: return Get(Key.Size3);
                case 4: return Get(Key.Size4);
                case 5: return Get(Key.Size5);
                case 6: return Get(Key.Size6);
                default: return size + "×" + size;
            }
        }

        public static string ModeName(GameMode mode) => Get(mode == GameMode.Stones ? Key.ModeStones : Key.ModeClassic);

        public static IReadOnlyDictionary<string, string> TableFor(string lang) => Tables[lang];

        static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            [Key.AppName] = "Tilevault",
            [Key.AppSubtitle] = "2048",
            [Key.Play] = "Play",
            [Key.DailyChallenge] = "Daily Challenge",
            [Key.Mode] = "Mode",
            [Key.Themes] = "Themes",
            [Key.Settings] = "Settings",

            [Key.Score] = "SCORE",
            [Key.Best] = "BEST",
            [Key.Undo] = "Undo",
            [Key.Delete] = "Delete",
            [Key.Shuffle] = "Shuffle",

            [Key.GameOver] = "Game Over",
            [Key.ScoreValue] = "Score {0}",
            [Key.NewBest] = "New Best!",
            [Key.Retry] = "Retry",
            [Key.Home] = "Home",
            [Key.KeepPlaying] = "Watch ad to keep playing",

            [Key.YouReached] = "You reached {0}!",
            [Key.KeepGoing] = "Keep going",

            [Key.Pause] = "Pause",
            [Key.Paused] = "Paused",
            [Key.Resume] = "Resume",
            [Key.Restart] = "Restart",

            [Key.Sound] = "Sound",
            [Key.Vibration] = "Vibration",
            [Key.PrivacySettings] = "Privacy settings",
            [Key.PrivacyPolicy] = "Privacy policy",
            [Key.ResetProgress] = "Reset progress",
            [Key.ResetConfirm] = "Reset progress? This deletes every score and unlock.",
            [Key.Cancel] = "Cancel",
            [Key.Reset] = "Reset",

            [Key.ModeClassic] = "Classic",
            [Key.ModeStones] = "Stones",
            [Key.BoardSize] = "Board size",
            [Key.Size3] = "3×3",
            [Key.Size4] = "4×4",
            [Key.Size5] = "5×5",
            [Key.Size6] = "6×6",

            [Key.ThemeClassic] = "Classic",
            [Key.ThemeDark] = "Dark",
            [Key.ThemeSunset] = "Sunset",
            [Key.ThemeForest] = "Forest",
            [Key.ThemeMinimalLight] = "Minimal Light",
            [Key.ThemeMinimalDark] = "Minimal Dark",
            [Key.ThemeNeon] = "Neon",
            [Key.ThemeDeco] = "Deco",
            [Key.ThemeSumie] = "Sumi-e",
            [Key.ThemeOcean] = "Ocean",
            [Key.ThemeBauhaus] = "Bauhaus",
            [Key.ThemeCrt] = "CRT",
            [Key.ThemeEmber] = "Ember",
            [Key.ThemeInUse] = "In use",
            [Key.ThemeUse] = "Use",
            [Key.WatchAdToUnlock] = "Watch ad to unlock",
            [Key.ThemeLocked] = "Locked",

            [Key.OfferCharges] = "Watch an ad to get {0} more {1}?",
            [Key.WatchAd] = "Watch ad",
            [Key.OutOfCharges] = "Out of charges",
            [Key.TapTileToRemove] = "Tap a tile to remove it",

            [Key.AdNotReady] = "Ad not ready",
            [Key.ExitGame] = "Exit game?",
            [Key.Yes] = "Yes",
            [Key.No] = "No",

            [Key.Streak] = "Streak: {0}",

            [Key.SwipeHint] = "Swipe to move the tiles",
        };

        // Constants, so a typo is a compile error rather than a blank label.
        public static class Key
        {
            public const string AppName = "app.name";
            public const string AppSubtitle = "app.subtitle";
            public const string Play = "home.play";
            public const string DailyChallenge = "home.daily";
            public const string Mode = "home.mode";
            public const string Themes = "home.themes";
            public const string Settings = "home.settings";

            public const string Score = "hud.score";
            public const string Best = "hud.best";
            public const string Undo = "hud.undo";
            public const string Delete = "hud.delete";
            public const string Shuffle = "hud.shuffle";

            public const string GameOver = "over.title";
            public const string ScoreValue = "over.score";
            public const string NewBest = "over.newbest";
            public const string Retry = "over.retry";
            public const string Home = "over.home";
            public const string KeepPlaying = "over.keepplaying";

            public const string YouReached = "win.reached";
            public const string KeepGoing = "win.keepgoing";

            public const string Pause = "pause.action";
            public const string Paused = "pause.title";
            public const string Resume = "pause.resume";
            public const string Restart = "pause.restart";

            public const string Sound = "settings.sound";
            public const string Vibration = "settings.vibration";
            public const string PrivacySettings = "settings.privacy";
            public const string PrivacyPolicy = "settings.policy";
            public const string ResetProgress = "settings.reset";
            public const string ResetConfirm = "settings.resetconfirm";
            public const string Cancel = "settings.cancel";
            public const string Reset = "settings.resetyes";

            public const string ModeClassic = "mode.classic";
            public const string ModeStones = "mode.stones";
            public const string BoardSize = "mode.size";
            public const string Size3 = "mode.size3";
            public const string Size4 = "mode.size4";
            public const string Size5 = "mode.size5";
            public const string Size6 = "mode.size6";

            public const string ThemeClassic = "theme.classic";
            public const string ThemeDark = "theme.dark";
            public const string ThemeSunset = "theme.sunset";
            public const string ThemeForest = "theme.forest";
            public const string ThemeMinimalLight = "theme.minimallight";
            public const string ThemeMinimalDark = "theme.minimaldark";
            public const string ThemeNeon = "theme.neon";
            public const string ThemeDeco = "theme.deco";
            public const string ThemeSumie = "theme.sumie";
            public const string ThemeOcean = "theme.ocean";
            public const string ThemeBauhaus = "theme.bauhaus";
            public const string ThemeCrt = "theme.crt";
            public const string ThemeEmber = "theme.ember";
            public const string ThemeInUse = "theme.inuse";
            public const string ThemeUse = "theme.use";
            public const string WatchAdToUnlock = "theme.watchad";
            public const string ThemeLocked = "theme.locked";

            public const string OfferCharges = "power.offer";
            public const string WatchAd = "power.watchad";
            public const string OutOfCharges = "power.empty";
            public const string TapTileToRemove = "power.taptile";

            public const string AdNotReady = "sys.adnotready";
            public const string ExitGame = "sys.exit";
            public const string Yes = "sys.yes";
            public const string No = "sys.no";

            public const string Streak = "daily.streak";

            public const string SwipeHint = "hint.swipe";
        }
    }
}
