using System;
using System.IO;
using Tilevault.Core;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // Writes go to a temp file that is then moved into place, so a kill mid-write keeps the previous save.
    public class SaveService
    {
        const string FileName = "tilevault.save.json";

        readonly string path;
        public SaveData Data { get; private set; }

        public SaveService()
        {
            path = Path.Combine(Application.persistentDataPath, FileName);
            Load();
        }

        public void Load()
        {
            try
            {
                Data = File.Exists(path) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(path)) : null;
            }
            catch (Exception e)
            {
                // A corrupt save must not brick the game.
                Debug.LogWarning($"[Save] Unreadable save, starting fresh: {e.Message}");
                Data = null;
            }

            Data ??= new SaveData();
            Normalise();
        }

        void Normalise()
        {
            if (Data.bestScores == null || Data.bestScores.Length != SaveData.BestScoreSlots)
                Data.bestScores = new int[SaveData.BestScoreSlots];
            if (Data.unlockedThemes == null || Data.unlockedThemes.Length == 0)
                Data.unlockedThemes = (string[])SaveData.DefaultUnlockedThemes.Clone();
            if (string.IsNullOrEmpty(Data.themeId))
                Data.themeId = SaveData.DefaultThemeId;
            if (!GameConfig.IsValidSize(Data.savedSize))
                Data.savedSize = GameConfig.DefaultSize;
            if (!GameConfig.IsValidSize(Data.preferredSize))
                Data.preferredSize = GameConfig.DefaultSize;
            if (!IsValidMode(Data.preferredMode))
                Data.preferredMode = (int)GameMode.Classic;
        }

        static bool IsValidMode(int mode) => mode >= 0 && mode < GameConfig.ModeCount;

        public void Save()
        {
            try
            {
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(Data));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Could not write save: {e.Message}");
            }
        }

        public int BestScore(int size, GameMode mode) => Data.bestScores[SaveData.SlotFor(size, mode)];

        public bool SubmitScore(int size, GameMode mode, int score)
        {
            int slot = SaveData.SlotFor(size, mode);
            if (score <= Data.bestScores[slot]) return false;

            Data.bestScores[slot] = score;
            Save();
            return true;
        }

        public void StoreGame(GameState game)
        {
            Snapshot s = game.Capture();
            var values = new int[s.Cells.Length];
            var timers = new int[s.Cells.Length];
            for (int i = 0; i < s.Cells.Length; i++)
            {
                values[i] = s.Cells[i].Value;
                timers[i] = s.Cells[i].StoneMovesLeft;
            }

            Data.hasSavedGame = true;
            Data.savedSize = game.Size;
            Data.savedMode = (int)game.Mode;
            Data.savedScore = s.Score;
            Data.savedMoves = s.MovesMade;
            Data.savedHasWon = game.HasWon;
            Data.savedRngState = unchecked((long)s.RngState);
            Data.savedCellValues = values;
            Data.savedStoneTimers = timers;
            Data.savedCharges = s.Charges;
            Save();
        }

        public bool TryRestoreGame(out GameState game)
        {
            game = null;
            if (!Data.hasSavedGame) return false;

            try
            {
                game = new GameState();
                game.Restore(ReadSnapshot(), Data.savedSize, (GameMode)Data.savedMode, Data.savedHasWon);
                return true;
            }
            catch (ArgumentException e)
            {
                // A save from an older or damaged file is dropped rather than crashing the resume.
                Debug.LogWarning($"[Save] Saved game unreadable, discarding it: {e.Message}");
                game = null;
                ClearGame();
                return false;
            }
        }

        Snapshot ReadSnapshot()
        {
            int expected = Data.savedSize * Data.savedSize;
            if (Data.savedCellValues == null || Data.savedCellValues.Length != expected ||
                Data.savedStoneTimers == null || Data.savedStoneTimers.Length != expected ||
                !IsValidMode(Data.savedMode))
                throw new ArgumentException("saved board does not match its size or mode");

            var cells = new Cell[expected];
            for (int i = 0; i < expected; i++)
            {
                int v = Data.savedCellValues[i];
                cells[i] = v == 0 ? Cell.Empty
                    : v == Cell.StoneValue ? Cell.Stone(Math.Max(1, Data.savedStoneTimers[i]))
                    : Cell.Tile(v);
            }

            int[] charges = Data.savedCharges != null && Data.savedCharges.Length == GameConfig.PowerUpCount
                ? Data.savedCharges
                : FullCharges();

            return new Snapshot(cells, Data.savedScore, unchecked((ulong)Data.savedRngState), charges, Data.savedMoves);
        }

        static int[] FullCharges()
        {
            var charges = new int[GameConfig.PowerUpCount];
            for (int i = 0; i < charges.Length; i++) charges[i] = GameConfig.PowerUpChargesPerGame;
            return charges;
        }

        public void ClearGame()
        {
            Data.hasSavedGame = false;
            Data.savedCellValues = Array.Empty<int>();
            Data.savedStoneTimers = Array.Empty<int>();
            Save();
        }

        public void RecordDaily(int dayNumber, int score)
        {
            if (Data.dailyLastPlayedDay != dayNumber)
            {
                Data.dailyLastPlayedDay = dayNumber;
                Data.dailyBestScore = score;
            }
            else if (score > Data.dailyBestScore)
            {
                Data.dailyBestScore = score;
            }

            if (Data.dailyLastCompletedDay != dayNumber)
            {
                // A streak survives only when yesterday was also completed.
                Data.dailyStreak = IsPreviousDay(Data.dailyLastCompletedDay, dayNumber) ? Data.dailyStreak + 1 : 1;
                Data.dailyLastCompletedDay = dayNumber;
            }

            Save();
        }

        static bool IsPreviousDay(int previous, int current)
        {
            if (previous == 0) return false;
            try
            {
                return (DailySeed.FromDayNumber(current) - DailySeed.FromDayNumber(previous)).Days == 1;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        public bool IsThemeUnlocked(string id) => Array.IndexOf(Data.unlockedThemes, id) >= 0;

        public void UnlockTheme(string id)
        {
            if (IsThemeUnlocked(id)) return;
            string[] themes = Data.unlockedThemes;
            Array.Resize(ref themes, themes.Length + 1);
            themes[themes.Length - 1] = id;
            Data.unlockedThemes = themes;
            Save();
        }

        public void ResetAll()
        {
            Data = new SaveData();
            Save();
        }
    }
}
