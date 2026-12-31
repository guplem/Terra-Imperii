using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Work;

/// <summary>What people promised to take from a place and to bring to it. It only reads the list of the rules.</summary>
public static class Bookings
{
    public static (Amounts Taken, Amounts Coming) Of(World world, Entity place)
    {
        var ledger = new Ledger(world);
        var (taken, coming) = (Amounts.Empty, Amounts.Empty);
        foreach (var good in GoodKinds.All)
        {
            taken = taken.With(good, ledger.Taken(place, good));
            coming = coming.With(good, ledger.Coming(place, good));
        }
        return (taken, coming);
    }
}
