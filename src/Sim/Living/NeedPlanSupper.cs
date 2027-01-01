using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Living;

/// <summary>The supper of the family: who cooks it, who waits for it, and how much one person takes.</summary>
internal sealed partial class NeedPlan
{
    /// <summary>A jar costs no walk of its own when the water is so near, in the cost of a way.</summary>
    private const int AtTheWater = 60;

    // With less food than this, the person eats now.
    private int EatsBelow(Entity person, Needs needs, bool isBedtime, bool isCalled) =>
        Suppers.Waits(world, person, needs) ? 0
        : isCalled ? Suppers.TakesAPlace
        : isBedtime ? EveningFood : Needs.Low;

    // A family that shares the pot leaves something for who comes late.
    private int Bowls(Needs needs, Entity home) => ledger.Available(home, Good.Stew) is > 0 and var left
        ? Math.Min(Math.Min(needs.Appetite(Good.Stew), left), world.TryGet<Supper>(home, out var supper) ? supper.Share : left) : 0;

    // At day, only a keeper with nothing else to do begins. In the evening, it comes before the free time and the bed.
    private Errand? CookOrFetch(Entity person, Errand? now, Needs needs, Hands hands, Entity home, bool isBedtime)
    {
        if (now is not null && !isBedtime)
        {
            return null;
        }
        return Suppers.Begins(world, person, isBedtime) ? new(ErrandKind.Cook, home.Id)
            : needs.Water > Needs.Full * 9 / 10 && hands.Load == Good.None && hands.Free > 0 && Suppers.NeedsAJar(world, person)
                && springs.Nearest(world, Cell.Of(world.Get<Position>(person)), Cities.Ownership.Of(world, person)) is { Cost: < AtTheWater } ? new(ErrandKind.Cook, home.Id)
            : null;
    }
}
