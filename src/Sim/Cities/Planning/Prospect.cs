using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Cities.Planning;

/// <summary>What a city sees when it plans: its state now, and what is likely in the next days.</summary>
internal sealed class Prospect(World world, int city, Mayor mayor, Plans plans, Woods woods)
{
    /// <summary>The most people who come in one day to a good city, more or less.</summary>
    private const int NewcomersInADay = Calendar.TicksPerDay / 750;

    /// <summary>In winter nothing grows, so each day of it needs its food before. In hundredths of a day.</summary>
    private const int WinterFood = 100;

    /// <summary>The logs and the stones that wait for the next buildings.</summary>
    private const int ForBuilding = 40;

    /// <summary>The trees that a camp cuts in a day, more or less.</summary>
    private const int TreesInADay = Calendar.TicksPerDay / 1_000;

    /// <summary>A home is near the water with a shorter walk than this, in metres. Then its people are happier.</summary>
    private const int NearWater = 60;

    private readonly int[] _fears = [.. Enumerable.Repeat(-1, Enum.GetValues<Fear>().Length)];

    public IReadOnlyList<(Entity Entity, Building Building)> Buildings { get; } = Ownership.All<Building>(world, city);

    public int People { get; } = Ownership.All<Needs>(world, city).Count;

    /// <summary>The beds of the homes and of the sites of homes.</summary>
    public int Beds => Buildings.Sum(item => item.Building.Kind.Home?.Beds ?? 0);

    /// <summary>The people who will soon live here, in the beds that are ready or on a site.</summary>
    public int Ahead => People + Math.Clamp(Beds - People, 0, plans.DaysAhead * NewcomersInADay);

    /// <summary>For how long the food lasts, also for the people who will come. In hundredths of a day.</summary>
    public int FoodDays => _foodDays ??= Pantry.FoodDays(world, Ahead - People, city);

    private int? _foodDays;

    /// <summary>The homes, also the ones that are still a site.</summary>
    public int Homes => Buildings.Count(item => item.Building.Kind.Home != null);

    /// <summary>From 0 to 100. The city asks some of them many times, so it looks only once.</summary>
    public int Of(Fear fear) => _fears[(int)fear] >= 0 ? _fears[(int)fear] : _fears[(int)fear] = fear switch
    {
        Fear.Hunger => Lack(FoodDays, plans.FoodDays + (WintersAhead * WinterFood)),
        Fear.Cold => Lack(Supply.Spare(world, city, Good.Wood), ForBuilding + WinterLogs),
        Fear.BareForest => Camps.Any() ? Camps.Max(TreesAreFew) : 100,
        Fear.NoStone => Lack(Supply.Spare(world, city, Good.Stone), ForBuilding),
        Fear.FullHomes => Lack(Beds - People, mayor.SpareBeds),
        Fear.FarWater => Ownership.All<Household>(world, city) is { Count: > 0 } homes
            ? 100 * homes.Count(home => home.Component.WaterMetres > NearWater) / homes.Count
            : 0,
        _ => 0,
    };

    /// <summary>The logs that the fires of the next winter burn, when the city sees that winter.</summary>
    public int WinterLogs => WintersAhead > 0 ? Homes * Pantry.LogsPerWinter : 0;

    /// <summary>The camps with a tree that their people may cut.</summary>
    public IEnumerable<(Entity Entity, Building Building)> Camps =>
        Buildings.Where(item => item.Building.Role == Role.Wood && woods.HasTree(world, item.Entity));

    // The days of winter that the city sees. What people need for the winter takes more time in a longer year, so the city looks as many
    // seasons ahead as it plans days.
    private int WintersAhead => Enumerable.Range(0, (plans.DaysAhead * Calendar.DaysPerSeason) + 1).Count(day => Clock.IsWinter(world.Now + ((long)day * Calendar.TicksPerDay)));

    private static int Lack(int has, int wants) => wants <= 0 ? 0 : Math.Clamp((wants - has) * 100 / wants, 0, 100);

    // The straight line is enough here: nobody needs to know the number of the trees exactly.
    private int TreesAreFew((Entity, Building Building) camp)
    {
        var door = camp.Building.Entrance;
        var trees = plans.DaysAhead == 0 ? int.MaxValue : world.All<Tree>().Count(tree => Woods.MayReach(Cell.Of(world.Get<Position>(tree.Entity)), door));
        return Lack(trees, plans.DaysAhead * TreesInADay);
    }
}
