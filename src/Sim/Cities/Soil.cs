using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Sim.Cities;

/// <summary>What the soil of a field can give to a city.</summary>
internal static class Soil
{
    /// <summary>On thin soil, a city has so many times the usual farms at most. More fields would only take the hands from the other work.</summary>
    public const int MostFarms = 2;

    /// <summary>The farms of a city, in the size of its best one. So three small fields with two people each count as two farms with three people.</summary>
    public static int Farms(PeopleKind people, IEnumerable<Building> buildings) =>
        (buildings.Where(item => item.Role == Role.Farm).Sum(item => item.Kind.Jobs) + MostJobs(people) - 1) / MostJobs(people);

    private static int MostJobs(PeopleKind people) => Math.Max(1, people.All(Role.Farm).Max(type => people.Of(type).Jobs));

    /// <summary>The people who can live from this field in a usual year, in the numbers of this mayor.</summary>
    public static int Feeds(World world, Mayor mayor, Entity farm, Building building)
    {
        if (!world.TryGet<Field>(farm, out var field))
        {
            return 0;
        }
        var climate = Climate.Of(world);
        var soil = Enumerable.Range(0, field.Cells.Count).Select(i => world.Get<Plot>(field.Plot(i)))
            .Sum(plot => plot.Fertility * climate.UsualSupply(plot.Water) / Climate.Enough);
        var (jobs, most) = (building.Kind.Jobs, MostJobs(Culture.PeopleOf(world, Ownership.Of(world, farm))));
        return Math.Min(mayor.PeoplePerFarm * jobs / most, soil / mayor.SoilPerPerson);
    }
}
