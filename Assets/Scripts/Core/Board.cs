using System;
using System.Collections.Generic;

namespace Tilevault.Core
{
    // The grid and the sliding rules; GameState owns scoring, spawning and undo on top of it.
    public sealed class Board
    {
        readonly Cell[] cells;

        // Reused across moves so a swipe allocates nothing but its result.
        readonly int[] srcX;
        readonly int[] srcY;
        readonly Cell[] lineIn;
        readonly Cell[] lineOut;

        public int Size { get; }

        public Board(int size)
        {
            GameConfig.RequireValidSize(size);
            Size = size;
            cells = new Cell[size * size];
            srcX = new int[size];
            srcY = new int[size];
            lineIn = new Cell[size];
            lineOut = new Cell[size];
        }

        public Cell this[int x, int y]
        {
            get => cells[IndexOf(x, y)];
            set => cells[IndexOf(x, y)] = value;
        }

        int IndexOf(int x, int y)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size)
                throw new ArgumentOutOfRangeException($"({x},{y}) is outside a {Size}x{Size} board.");
            return y * Size + x;
        }

        public Cell[] ToArray() => (Cell[])cells.Clone();

        public void LoadFrom(Cell[] source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (source.Length != cells.Length)
                throw new ArgumentException($"Expected {cells.Length} cells, got {source.Length}.", nameof(source));
            Array.Copy(source, cells, cells.Length);
        }

        public void Clear() => Array.Clear(cells, 0, cells.Length);

        public void CollectEmpty(List<GridPos> into) => Collect(into, c => c.IsEmpty);

        public void CollectTiles(List<GridPos> into) => Collect(into, c => c.IsTile);

        void Collect(List<GridPos> into, Predicate<Cell> match)
        {
            into.Clear();
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                if (match(this[x, y]))
                    into.Add(new GridPos(x, y));
        }

        public int MaxTileValue()
        {
            int max = 0;
            foreach (Cell c in cells)
                if (c.IsTile && c.Value > max)
                    max = c.Value;
            return max;
        }

        // Stones occupy space and never pair, so they can only ever remove options.
        public bool HasMoves()
        {
            foreach (Cell c in cells)
                if (c.IsEmpty) return true;

            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Cell c = this[x, y];
                if (!c.IsTile) continue;
                if (x + 1 < Size && SameTile(c, this[x + 1, y])) return true;
                if (y + 1 < Size && SameTile(c, this[x, y + 1])) return true;
            }
            return false;
        }

        static bool SameTile(Cell a, Cell b) => b.IsTile && a.Value == b.Value;

        // Slides and merges only; spawning and stone ageing are the caller's, and only when Changed.
        public MoveResult Move(Direction direction)
        {
            var result = new MoveResult();

            for (int line = 0; line < Size; line++)
            {
                BuildLine(direction, line);
                ResolveLine(result);
                WriteLineBack();
            }

            return result;
        }

        // Orders each line from the edge tiles travel toward, so the compaction below ignores direction.
        void BuildLine(Direction direction, int line)
        {
            for (int i = 0; i < Size; i++)
            {
                int x, y;
                switch (direction)
                {
                    case Direction.Left:  x = i;            y = line;         break;
                    case Direction.Right: x = Size - 1 - i; y = line;         break;
                    case Direction.Down:  x = line;         y = i;            break;
                    case Direction.Up:    x = line;         y = Size - 1 - i; break;
                    default: throw new ArgumentOutOfRangeException(nameof(direction));
                }
                srcX[i] = x;
                srcY[i] = y;
                lineIn[i] = this[x, y];
                lineOut[i] = Cell.Empty;
            }
        }

        void ResolveLine(MoveResult result)
        {
            int write = 0;
            int lastMerged = -1;

            for (int i = 0; i < Size; i++)
            {
                Cell c = lineIn[i];
                if (c.IsEmpty) continue;

                if (c.IsStone)
                {
                    // Immovable: it keeps its index, and nothing slides past or merges across it.
                    lineOut[i] = c;
                    write = i + 1;
                    lastMerged = -1;
                    continue;
                }

                int target = write - 1;
                bool canMerge = target >= 0 && target != lastMerged && SameTile(c, lineOut[target]);

                if (canMerge)
                {
                    int merged = c.Value * 2;
                    lineOut[target] = Cell.Tile(merged);
                    lastMerged = target;

                    result.Changed = true;
                    result.ScoreGained += merged;
                    if (merged > result.HighestMerge) result.HighestMerge = merged;
                    result.Moves.Add(new TileMove(srcX[i], srcY[i], srcX[target], srcY[target], c.Value, true, merged));
                    continue;
                }

                lineOut[write] = c;
                if (write != i)
                {
                    result.Changed = true;
                    result.Moves.Add(new TileMove(srcX[i], srcY[i], srcX[write], srcY[write], c.Value, false, c.Value));
                }
                write++;
            }
        }

        void WriteLineBack()
        {
            for (int i = 0; i < Size; i++)
                this[srcX[i], srcY[i]] = lineOut[i];
        }

        // Called once per valid move; stones that reach zero crumble into empty cells.
        public void AgeStones(List<GridPos> removed)
        {
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Cell c = this[x, y];
                if (!c.IsStone) continue;
                Cell aged = c.Aged();
                this[x, y] = aged;
                if (aged.IsEmpty)
                    removed?.Add(new GridPos(x, y));
            }
        }
    }
}
