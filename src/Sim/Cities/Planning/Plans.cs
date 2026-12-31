namespace Terra.Sim.Cities.Planning;

/// <summary>
/// How a city plans: a table of wishes, and the numbers that make a good or a careless leader. All cities use the same
/// orders and see the same things. Only these numbers are different. It is a table of the rules and no part of a save, so it is no record.
/// </summary>
public sealed class Plans
{
    public required IReadOnlyList<Wish> Wishes { get; init; }

    /// <summary>So many days the city looks ahead. With 0, it sees only today.</summary>
    public int DaysAhead { get; init; }

    /// <summary>How often a wish does not come to mind, in percent of all looks. A new player forgets things too. But nobody forgets the only camp.</summary>
    public int Forgets { get; init; }

    /// <summary>The sites that people work on at the same time.</summary>
    public int Sites { get; init; } = 1;

    /// <summary>The points on top for the wish that the city already saves for, so that it does not change its mind each hour.</summary>
    public int Loyalty { get; init; } = 15;

    /// <summary>The food that the city wants to have, in hundredths of a day.</summary>
    public int FoodDays { get; init; } = 450;

    /// <summary>With less food than this, more people work for the food, in hundredths of a day. With 0, never.</summary>
    public int MoreFoodBelow { get; init; }

    /// <summary>The logs that stay for the next camp.</summary>
    public int WoodReserve { get; init; } = 6;

    /// <summary>A better home takes the place of a hut when the city has so many times its price. With 0, never.</summary>
    public int BetterHomesFrom { get; init; }

    /// <summary>
    /// The town climbs with its stages: it plans the homes of timber and brick, and later each old building of mud becomes a better one.
    /// Without it, a city makes something better only when it has nothing else to do, and it keeps goods for all that it could ever build.
    /// </summary>
    public bool Climbs { get; init; }

    /// <summary>A better home can have more beds, so a town that climbs may have so many beds more than <see cref="Mayor.MostBeds"/>.</summary>
    public int MoreBeds { get; init; }

    /// <summary>The most homes of a town that climbs. With so many, it grows by better homes, and not by more of them.</summary>
    public int MostHomes { get; init; } = int.MaxValue;

    /// <summary>The days between two looks at the money of the city. A weak leader changes its prices too late. With 0, it keeps the usual ones for ever.</summary>
    public int MoneyDays { get; init; }

    /// <summary>The wear of a path that becomes a road, from 0 to 1000. With 0, the city builds no roads.</summary>
    public int RoadFrom { get; init; }
}
