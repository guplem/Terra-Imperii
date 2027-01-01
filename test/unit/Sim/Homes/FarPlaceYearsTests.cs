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
    private const int FarPeople = 4;

    // The limits of the trips are for the mean of these distances, in cells. The walks of one town follow chance: with one distance
    // alone, a third of all distances were over a limit, before and after a change that has nothing to do with it.
    private static readonly int[] Distances = [380, 390, 400, 410, 420];

    // Both places have a field. The old store has food for a hard winter, because this is not a test of the mills. Each day it gets
    // more bread than its own people eat, but less than the people of both places.
    [Fact, Trait("Time", "Long")]
    public void Families_live_for_two_years_at_a_quarry_800_metres_away_and_its_stone_comes_home()
    {
        var (trips, health) = (new int[Distances.Length][], new int[Distances.Length]);
        Parallel.For(0, Distances.Length, i => (trips[i], health[i]) = Live(Distances[i]));

        // Who walks in the cold of a winter evening feels it, and is well again a day later. Nobody dies. The worst day follows chance too:
        // of 20 distances, one has a night that is hard, and the mean is about 770.
        Assert.True(health.Min() > 0 && health.Average() > 600, $"The worst health: {string.Join(' ', health)}.");

        // Only who brings a load or a tool goes to the other place, and most people stay at home on most days.
        const int days = 2 * Calendar.TicksPerYear / Calendar.TicksPerDay;
        var told = $"The trips of each person: {string.Join(" | ", trips.Select(town => string.Join(' ', town)))}.";
        Assert.True(trips.Average(town => town.Take(FarPeople).Sum()) <= FarPeople * days / 2, told);
        Assert.All(trips, town => Assert.True(town.Max() < days, told));
        Assert.True(trips.Average(town => town.Sum()) <= trips[0].Length * days / 2, told);
    }

    // The trips of each person in two years, and the worst health of the far families. These come first.
    private static (int[] Trips, int Health) Live(int cells)
    {
        var far = new FarPlace(cells, (Good.Bread, 250), (Good.Grain, 60), (Good.Wood, 75), (Good.StonePick, 4), (Good.StoneFieldTools, 6));
        far.Town.Farm(far.Column - 24, far.Column + 20, 60);
        far.Town.Farm(far.FarColumn - 20, far.Column + 20, 40);
        // Two small pits have work for all four people of the far place.
        Entity[] quarries = [.. Enumerable.Range(0, 2).Select(i => far.Town.Building(BuildingType.Quarry, far.FarColumn + 14, far.Column - 6 - (8 * i)))];
        var (old, pioneers) = far.Settle(5);
        var second = far.Town.Couple(far.FarColumn + 4, far.Column);
        far.Give(new MoveHome(second.Man.Id, far.SecondHut.Id));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 16), (Good.Wood, 12), (Good.StonePick, 2), (Good.StoneFieldTools, 2))));
        Entity[] families = [pioneers.Man, pioneers.Woman, second.Man, second.Woman];
        var stone = far.Town.Stored(far.Store, Good.Stone);
        Entity[] others = [.. old.SelectMany(couple => new[] { couple.Woman, couple.Man })];
        Entity[] all = [.. families, .. others];
        var trips = new int[all.Length];
        var wasAway = new bool[trips.Length];
        var middle = (far.Column + far.FarColumn) / 2;
        var low = 1000;
        for (var tick = 0; tick < 2 * Calendar.TicksPerYear; tick++)
        {
            if (tick % Calendar.TicksPerDay == 0)
            {
                var held = far.World.Get<Stock>(far.Store).Held;
                far.World.Set(far.Store, new Stock(held.With(Good.Bread, 50).With(Good.Wood, 40)));
            }
            far.Town.Run(1);
            low = Math.Min(low, families.Min(person => far.World.TryGet<Needs>(person, out var needs) ? needs.Health : 0));
            for (var i = 0; i < all.Length; i++)
            {
                // The far families are away in the old place, and the others in the far one.
                var isAway = far.World.Has<Citizen>(all[i]) && (Cell.Of(far.World.Get<Position>(all[i])).C > middle) == (i >= families.Length);
                trips[i] += isAway && !wasAway[i] ? 1 : 0;
                wasAway[i] = isAway;
            }
        }
        Assert.All(families, person => Assert.Contains(far.Town.HomeOf(person), new[] { far.FarHut.Id, far.SecondHut.Id }));
        Assert.True(far.Town.Stored(far.Store, Good.Stone) > stone + 10);

        Assert.Empty(quarries.SelectMany(quarry => Terra.Sim.Work.HireSystem.Workers(far.World, quarry)).Except(families));
        return (trips, low);
    }
}
