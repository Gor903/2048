using System;

namespace Tilevault.Core
{
    // Every number the rules depend on lives here, so balance changes never mean hunting through logic.
    public static class GameConfig
    {
        public const int MinSize = 3;
        public const int MaxSize = 6;
        public const int DefaultSize = 4;

        public const int SpawnValue = 2;
        public const int RareSpawnValue = 4;
        public const double RareSpawnProbability = 0.1;

        public const int UndoDepth = 10;
        public const int PowerUpChargesPerGame = 3;
        public const int ChargesPerRewardedAd = 1;

        public const int StoneLifetimeMoves = 15;

        // Bounded, so a shuffle that keeps reproducing its own layout cannot loop forever.
        public const int ShuffleRetries = 8;

        // How much room a rewarded "keep playing" buys after a game over.
        public const int TilesClearedOnContinue = 4;

        public static readonly int PowerUpCount = Enum.GetValues(typeof(PowerUp)).Length;
        public static readonly int ModeCount = Enum.GetValues(typeof(GameMode)).Length;

        // 2048 is not practically reachable on 3x3, so the target scales with the board.
        public static int WinTarget(int size)
        {
            switch (size)
            {
                case 3: return 256;
                case 4: return 2048;
                case 5: return 4096;
                case 6: return 8192;
                default: throw new ArgumentOutOfRangeException(nameof(size), size, "Unsupported board size.");
            }
        }

        public static int StoneCount(int size)
        {
            RequireValidSize(size);
            return size - 2;
        }

        public static bool IsValidSize(int size) => size >= MinSize && size <= MaxSize;

        public static void RequireValidSize(int size)
        {
            if (!IsValidSize(size))
                throw new ArgumentOutOfRangeException(nameof(size), size, $"Board size must be {MinSize}..{MaxSize}.");
        }
    }
}
