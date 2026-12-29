using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Homes;

public sealed class FarPlaceYearsTests
{
    // The bread of the old homes is given, because this is not a test of the farms.
    [Fact, Trait("Time", "Long")]
    public void Families_live_for_two_years_at_a_quarry_800_metres_away_and_its_stone_comes_home()
    {
        var far = new FarPlace(400, (Good.Bread, 75), (Good.Wood, 75), (Good.StonePick, 4));
        var quarry = far.Town.Building(BuildingType.Quarry, far.FarColumn + 14, far.Column - 6);
        var (old, pioneers) = far.Settle(5);
        var second = far.Town.Couple(far.FarColumn + 4, far.Column);
        far.Give(new MoveHome(second.Man.Id, far.SecondHut.Id));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 16), (Good.Wood, 12), (Good.StonePick, 2))));
        Entity[] families = [pioneers.Man, pioneers.Woman, second.Man, second.Woman];
        var stone = far.Town.Stored(far.Store, Good.Stone);
        var trips = new int[old.Length * 2];
        var wasAway = new bool[trips.Length];
        Entity[] others = [.. old.SelectMany(couple => new[] { couple.Woman, couple.Man })];
        var middle = (far.Column + far.FarColumn) / 2;
        var low = 1000;
        for (var tick = 0; tick < 2 * Calendar.TicksPerYear; tick++)
        {
            if (tick % Calendar.TicksPerDay == 0)
            {
                var held = far.World.Get<Stock>(far.Store).Held;
                far.World.Set(far.Store, new Stock(held.With(Good.Bread, 75).With(Good.Wood, 75)));
            }
            far.Town.Run(1);
            low = Math.Min(low, families.Min(person => far.World.TryGet<Needs>(person, out var needs) ? needs.Health : 0));
            for (var i = 0; i < others.Length; i++)
            {
                var isAway = far.World.Has<Citizen>(others[i]) && Cell.Of(far.World.Get<Position>(others[i])).C > middle;
                trips[i] += isAway && !wasAway[i] ? 1 : 0;
                wasAway[i] = isAway;
            }
        }
        // Who walks in the cold of a winter evening feels it, and is well again a day later.
        Assert.True(low > 500, $"The worst health was {low}.");
        Assert.All(families, person => Assert.Contains(far.Town.HomeOf(person), new[] { far.FarHut.Id, far.SecondHut.Id }));
        Assert.True(far.Town.Stored(far.Store, Good.Stone) > stone + 10);

        // Only who carries for the store goes there, and nobody each day.
        Assert.All(trips, count => Assert.InRange(count, 0, 6));
        Assert.Empty(Terra.Sim.Work.HireSystem.Workers(far.World, quarry).Except(families));
    }
}
