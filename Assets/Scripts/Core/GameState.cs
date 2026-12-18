using System;
using System.Collections.Generic;

namespace Tilevault.Core
{
    // Engine-free, so a whole game can be played out in a unit test without a scene.
    public sealed class GameState
    {
        readonly List<Snapshot> history = new List<Snapshot>(GameConfig.UndoDepth + 1);
        readonly List<GridPos> scratchPositions = new List<GridPos>();
        readonly List<GridPos> scratchTiles = new List<GridPos>();
        readonly int[] charges = new int[GameConfig.PowerUpCount];

        public Board Board { get; private set; }
        public IRng Rng { get; private set; }
        public GameMode Mode { get; private set; }
        public int Size => Board.Size;
        public int Score { get; private set; }
        public int WinTarget { get; private set; }
        public int MovesMade { get; private set; }

        // Stays true for the session once the target tile appears, even if undo takes it away.
        public bool HasWon { get; private set; }

        public bool WinAcknowledged { get; set; }

        public bool IsGameOver => !Board.HasMoves();

        public GameState(int size = GameConfig.DefaultSize, GameMode mode = GameMode.Classic, ulong seed = 1)
        {
            NewGame(size, mode, seed);
        }

        public void NewGame(int size, GameMode mode, ulong seed)
        {
            Reset(size, mode, new SplitMix64Rng(seed));
            for (int i = 0; i < charges.Length; i++)
                charges[i] = GameConfig.PowerUpChargesPerGame;

            if (mode == GameMode.Stones)
                SeedStones();

            SpawnTile();
            SpawnTile();
        }

        void Reset(int size, GameMode mode, IRng rng)
        {
            GameConfig.RequireValidSize(size);
            Board = new Board(size);
            Rng = rng;
            Mode = mode;
            WinTarget = GameConfig.WinTarget(size);
            Score = 0;
            MovesMade = 0;
            HasWon = false;
            WinAcknowledged = false;
            history.Clear();
        }

        public int ChargesOf(PowerUp powerUp) => charges[(int)powerUp];

        public void AddCharges(PowerUp powerUp, int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            charges[(int)powerUp] += count;
        }

        bool TrySpendCharge(PowerUp powerUp)
        {
            if (charges[(int)powerUp] <= 0) return false;
            charges[(int)powerUp]--;
            return true;
        }

        public bool CanUndo => history.Count > 0 && ChargesOf(PowerUp.Undo) > 0;

        public Snapshot Capture() => new Snapshot(Board.ToArray(), Score, Rng.State, (int[])charges.Clone(), MovesMade);

        void Push(Snapshot snapshot)
        {
            history.Add(snapshot);
            if (history.Count > GameConfig.UndoDepth)
                history.RemoveAt(0);
        }

        // The charge is spent after the restore, so undoing a Delete returns that charge but still costs an undo.
        public bool Undo()
        {
            if (!CanUndo) return false;

            Snapshot s = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);
            Apply(s);
            charges[(int)PowerUp.Undo]--;
            return true;
        }

        void Apply(Snapshot s)
        {
            Board.LoadFrom(s.Cells);
            Score = s.Score;
            Rng.State = s.RngState;
            MovesMade = s.MovesMade;
            Array.Copy(s.Charges, charges, charges.Length);
        }

        public MoveResult Move(Direction direction)
        {
            if (IsGameOver) return new MoveResult();

            Snapshot before = Capture();
            MoveResult result = Board.Move(direction);
            if (!result.Changed)
                return result;

            Push(before);
            Score += result.ScoreGained;
            MovesMade++;

            if (Mode == GameMode.Stones)
                Board.AgeStones(result.StonesRemoved);

            result.Spawn = SpawnTile();

            if (Board.MaxTileValue() >= WinTarget)
                HasWon = true;

            return result;
        }

        // Not a move: nothing spawns.
        public bool UseDelete(int x, int y)
        {
            if (!Board[x, y].IsTile || ChargesOf(PowerUp.Delete) <= 0) return false;

            Push(Capture());
            TrySpendCharge(PowerUp.Delete);
            Board[x, y] = Cell.Empty;
            return true;
        }

        // Not a move: stones keep their cells and timers, tiles are redistributed over the rest.
        public bool UseShuffle()
        {
            if (ChargesOf(PowerUp.Shuffle) <= 0) return false;

            Board.CollectTiles(scratchTiles);
            if (scratchTiles.Count == 0) return false;

            Push(Capture());
            TrySpendCharge(PowerUp.Shuffle);

            var values = new int[scratchTiles.Count];
            for (int i = 0; i < values.Length; i++)
                values[i] = Board[scratchTiles[i].X, scratchTiles[i].Y].Value;

            Cell[] original = Board.ToArray();
            for (int attempt = 0; attempt < GameConfig.ShuffleRetries; attempt++)
            {
                ApplyShuffle(values);
                if (!SameLayout(original, Board.ToArray()))
                    break;
            }
            return true;
        }

        void ApplyShuffle(int[] values)
        {
            scratchPositions.Clear();
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                if (!Board[x, y].IsStone)
                    scratchPositions.Add(new GridPos(x, y));

            // Fisher-Yates from the game's own stream, so a shuffle replays identically after undo.
            for (int i = scratchPositions.Count - 1; i > 0; i--)
            {
                int j = Rng.NextInt(i + 1);
                (scratchPositions[i], scratchPositions[j]) = (scratchPositions[j], scratchPositions[i]);
            }

            for (int i = 0; i < scratchPositions.Count; i++)
            {
                GridPos p = scratchPositions[i];
                Board[p.X, p.Y] = i < values.Length ? Cell.Tile(values[i]) : Cell.Empty;
            }
        }

        static bool SameLayout(Cell[] a, Cell[] b)
        {
            for (int i = 0; i < a.Length; i++)
                if (!a[i].Equals(b[i])) return false;
            return true;
        }

        // The reward for continuing after a game over: the smallest tiles go, lowest first.
        public void ClearSmallestTiles(int count)
        {
            Board.CollectTiles(scratchTiles);
            scratchTiles.Sort((a, b) => Board[a.X, a.Y].Value.CompareTo(Board[b.X, b.Y].Value));
            for (int i = 0; i < count && i < scratchTiles.Count; i++)
                Board[scratchTiles[i].X, scratchTiles[i].Y] = Cell.Empty;
        }

        TileSpawn? SpawnTile()
        {
            if (!TryPickEmpty(out GridPos p)) return null;

            int value = Rng.NextDouble() < GameConfig.RareSpawnProbability
                ? GameConfig.RareSpawnValue
                : GameConfig.SpawnValue;
            Board[p.X, p.Y] = Cell.Tile(value);
            return new TileSpawn(p.X, p.Y, value);
        }

        void SeedStones()
        {
            for (int i = 0; i < GameConfig.StoneCount(Size) && TryPickEmpty(out GridPos p); i++)
                Board[p.X, p.Y] = Cell.Stone(GameConfig.StoneLifetimeMoves);
        }

        bool TryPickEmpty(out GridPos picked)
        {
            Board.CollectEmpty(scratchPositions);
            picked = scratchPositions.Count > 0 ? scratchPositions[Rng.NextInt(scratchPositions.Count)] : default;
            return scratchPositions.Count > 0;
        }

        public void Restore(Snapshot s, int size, GameMode mode, bool hasWon)
        {
            Reset(size, mode, new SplitMix64Rng(s.RngState));
            Apply(s);
            HasWon = hasWon;
            WinAcknowledged = hasWon;
        }
    }
}
