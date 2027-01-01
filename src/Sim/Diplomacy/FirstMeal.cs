using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// Who starts a very long way in the evening eats at home first, also when the family still waits for its supper. Nobody has food for
/// this person on the way. When the food in the body is enough for both ways, each moment of the light is worth more.
/// </summary>
internal static class FirstMeal
{
    private const int Near = 30_000;
    private const int Soon = Calendar.TicksPerDay / 15;

    private static bool IsEnough(World world, Entity person, Journey journey)
    {
        var city = Cities.Ownership.Of(world, person);
        return Scouts.HasFood(world, person, 2 * Scouts.Distance(Cell.Of(Cities.Ownership.Middle(world, city)), Cell.Of(Outlook.Middle(world, city, journey.Host))));
    }

    public static Act? Next(World world, Ways ways, Entity person, Journey journey)
    {
        var needs = world.Get<Needs>(person);
        if (!Clock.IsNight(world.Now) || world.Now - journey.Since > Soon || journey.Gives.Amount > 0 || IsEnough(world, person, journey)
            || !world.TryGet<Resident>(person, out var resident) || !world.TryGet<Stock>(new(resident.Home), out var stock))
        {
            return null;
        }
        var (home, load) = (new Entity(resident.Home), world.Get<Hands>(person).Load);
        if (needs.Appetite(load) is > 0 and var bites)
        {
            return new(Deed.Eat, 0, load, Math.Min(bites, world.Get<Hands>(person).Amount));
        }
        var door = Reach.Goal(world, home).Center;
        var at = world.Get<Position>(person);
        if (load != Good.None || needs.Food >= Suppers.TakesAPlace || Math.Max(Math.Abs(at.X - door.X), Math.Abs(at.Z - door.Z)) > Near)
        {
            return null;
        }
        foreach (var good in GoodKinds.Foods)
        {
            if (Math.Min(stock.Held[good], needs.Appetite(good)) is > 0 and var most)
            {
                return NeedSteps.GoIn(world, ways, person, home) ?? Act.Take(home, good, most);
            }
        }
        return null;
    }
}
