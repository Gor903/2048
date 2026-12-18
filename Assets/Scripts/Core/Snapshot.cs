namespace Tilevault.Core
{
    // Carries the RNG state so undo-then-replay reproduces the same spawns instead of re-rolling a bad one.
    public sealed class Snapshot
    {
        public Cell[] Cells { get; }
        public int Score { get; }
        public ulong RngState { get; }
        public int[] Charges { get; }
        public int MovesMade { get; }

        public Snapshot(Cell[] cells, int score, ulong rngState, int[] charges, int movesMade)
        {
            Cells = cells;
            Score = score;
            RngState = rngState;
            Charges = charges;
            MovesMade = movesMade;
        }
    }
}
