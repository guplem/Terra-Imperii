using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;

namespace Terra.Sim.Homes;

/// <summary>What the people of a home ate. It is a component of the building.</summary>
/// <param name="Last">For each food, the tick after its last meal, or zero.</param>
public sealed record Table(Amounts Last)
{
    /// <summary>A food counts for this long.</summary>
    public const int Lasts = 2 * Calendar.TicksPerDay;

    /// <summary>The mood for each food after the first one.</summary>
    public const int MoodOfAFood = 4;

    /// <summary>More kinds than this make nobody happier.</summary>
    public const int MostFoods = 3;

    /// <summary>The kinds of food of the last two days.</summary>
    public static int Foods(World world, Entity home)
    {
        if (!world.TryGet<Table>(home, out var table))
        {
            return 0;
        }
        var foods = 0;
        foreach (var good in GoodKinds.Foods)
        {
            foods += table.Has(good, world.Now, Lasts) ? 1 : 0;
        }
        return foods;
    }

    /// <summary>What the food of a home adds to the mood of its people.</summary>
    public static int Mood(World world, Entity home) => Math.Clamp(Foods(world, home) - 1, 0, MostFoods - 1) * MoodOfAFood;

    /// <summary>Somebody of the home ate this good within so many ticks.</summary>
    internal bool Has(Good good, long now, int within) => Last[good] > 0 && now - Last[good] < within;

    internal static void Eat(World world, Entity person, Good good)
    {
        if (world.TryGet<Resident>(person, out var resident) && world.Has<Household>(new(resident.Home)))
        {
            var home = new Entity(resident.Home);
            var last = world.TryGet<Table>(home, out var table) ? table.Last : Amounts.Empty;
            world.Set(home, new Table(last.With(good, (int)world.Now + 1 - last[good])));
        }
    }
}
