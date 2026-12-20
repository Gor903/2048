using System;
using Tilevault.Core;

namespace Tilevault.Game.Services
{
    // Flat arrays only: JsonUtility handles no dictionaries and no ulong, so the RNG state travels as a long.
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;
        public const string DefaultThemeId = "classic";
        public static readonly string[] DefaultUnlockedThemes = Theme.FreeThemeIds;
        public static readonly int BestScoreSlots = (GameConfig.MaxSize - GameConfig.MinSize + 1) * GameConfig.ModeCount;

        public int version = CurrentVersion;

        public bool soundOn = true;
        public bool vibrationOn = true;
        public string themeId = DefaultThemeId;
        public string[] unlockedThemes = (string[])DefaultUnlockedThemes.Clone();
        public bool hasSeenSwipeHint;

        public int preferredSize = GameConfig.DefaultSize;
        public int preferredMode;

        public int[] bestScores = new int[BestScoreSlots];

        public int dailyLastPlayedDay;
        public int dailyBestScore;
        public int dailyStreak;
        public int dailyLastCompletedDay;

        public bool hasSavedGame;
        public int savedSize = GameConfig.DefaultSize;
        public int savedMode;
        public int savedScore;
        public int savedMoves;
        public bool savedHasWon;
        public long savedRngState;
        public int[] savedCellValues = Array.Empty<int>();
        public int[] savedStoneTimers = Array.Empty<int>();
        public int[] savedCharges = Array.Empty<int>();

        // A save of another mode or size would silently replace the game the player picked.
        public bool CanResumePreferred =>
            hasSavedGame && savedSize == preferredSize && savedMode == preferredMode;

        public static int SlotFor(int size, GameMode mode) => (size - GameConfig.MinSize) * GameConfig.ModeCount + (int)mode;
    }
}
