using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Sim.Cities;

/// <summary>
/// Sometimes a neighbor has a bad harvest, or a storm takes its wood before the winter. Then it needs help, as anybody
/// does. It comes only to a city that can live through it, and never to the city of the player.
/// </summary>
public sealed class HardTimesSystem : ISystem
{
    /// <summary>In percent, each year, for each of the two.</summary>
    private const int Chance = 20;
    private const int EnoughFood = 400;
    private const int EnoughFuel = 220 * Calendar.DaysPerSeason;

    public void Tick(World world)
    {
        if (Clock.TimeOfSeason(world.Now) != 0 || world.Now < Calendar.TicksPerYear)
        {
            return;
        }
        var season = Clock.SeasonOf(world.Now);
        foreach (var (city, _) in world.All<City>())
        {
            if (season == Season.Summer && world.Random.Next(100) < Chance && Pantry.FoodDays(world, 0, city.Id) >= EnoughFood)
            {
                BadHarvest(world, city.Id);
            }
            else if (season == Season.Autumn && world.Random.Next(100) < Chance && Pantry.FuelDays(world, city.Id) >= EnoughFuel)
            {
                LoseHalf(world, city.Id, Good.Wood);
            }
        }
    }

    // The plants die, and half of the food in the stores is bad.
    private static void BadHarvest(World world, int city)
    {
        foreach (var (plot, plant) in Ownership.All<Plot>(world, city))
        {
            world.Set(plot, plant.Clear());
        }
        foreach (var food in GoodKinds.Foods)
        {
            LoseHalf(world, city, food);
        }
    }

    private static void LoseHalf(World world, int city, Good good)
    {
        foreach (var (building, stock) in Ownership.All<Stock>(world, city))
        {
            if (Storage.IsStore(world, building))
            {
                world.Set(building, stock with { Held = stock.Held.With(good, -(stock.Held[good] / 2)) });
            }
        }
    }
}
