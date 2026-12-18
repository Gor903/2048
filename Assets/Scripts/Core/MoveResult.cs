using System.Collections.Generic;

namespace Tilevault.Core
{
    public readonly struct TileMove
    {
        public readonly int FromX;
        public readonly int FromY;
        public readonly int ToX;
        public readonly int ToY;

        public readonly int Value;

        public readonly bool Merged;

        public readonly int ResultValue;

        public TileMove(int fromX, int fromY, int toX, int toY, int value, bool merged, int resultValue)
        {
            FromX = fromX;
            FromY = fromY;
            ToX = toX;
            ToY = toY;
            Value = value;
            Merged = merged;
            ResultValue = resultValue;
        }
    }

    public readonly struct TileSpawn
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Value;

        public TileSpawn(int x, int y, int value)
        {
            X = x;
            Y = y;
            Value = value;
        }
    }

    public readonly struct GridPos
    {
        public readonly int X;
        public readonly int Y;

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    // Changed is the validity test: an unchanged move scores nothing, spawns nothing and ages no stones.
    public sealed class MoveResult
    {
        public bool Changed { get; internal set; }
        public int ScoreGained { get; internal set; }
        public List<TileMove> Moves { get; } = new List<TileMove>();
        public List<GridPos> StonesRemoved { get; } = new List<GridPos>();

        public TileSpawn? Spawn { get; internal set; }

        public int HighestMerge { get; internal set; }
    }
}
