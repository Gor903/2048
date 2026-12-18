namespace Tilevault.Core
{
    // State is settable so it can ride in undo snapshots; otherwise undo re-rolls spawns and daily boards diverge.
    public interface IRng
    {
        ulong State { get; set; }

        int NextInt(int maxExclusive);

        double NextDouble();
    }
}
