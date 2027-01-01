using System.Globalization;
using Terra.Sim;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Measure;

/// <summary>For how long the food of a village lasted, in hundredths of a day.</summary>
/// <param name="Least">Only after the first year. A start with no food is allowed: people then live from the first berries and
/// harvests, and a death of hunger says if that was too little.</param>
internal sealed record FoodSeen(int Least, int Mean, int Most);

/// <summary>How a village lived with no orders.</summary>
/// <param name="OnGround">The units that lay on the ground, as the mean of each year. One look can hit the hour after a harvest.</param>
internal sealed record StartLife(ulong Land, int First, int Last, CityLog Log, FoodSeen Food, IReadOnlyList<int> OnGround);

/// <summary>
/// The start feeds itself: with no orders, the first people live on what the start gives. It is the one check of a change of
/// food, wood, needs or work. A city that grows can have problems, so this check does not look at one.
/// </summary>
internal static class StartCheck
{
    private const int Look = 50;

    /// <summary>On all lands together. More is no luck any more.</summary>
    private const int MostCold = 2;

    /// <summary>In hundredths of a day. Below it, one bad day brings hunger.</summary>
    private const int LeastFood = 100;

    /// <summary>In hundredths of a day. Above it, the start gives much more than it needs. Eight people fill the shelves of the
    /// first summer for nine days, and with the same food fourteen people had six.</summary>
    private const int MostFood = 1_000;

    /// <summary>The units on the ground that no eye calls a heap which grows for ever.</summary>
    private const int FewGoods = 40;

    /// <summary>The land and the first village, with nobody else: a gift of a neighbor would hide a poor start.</summary>
    public static World Village(ulong land) => NewGame.Create(GameChoices.Land(land), GameRules.Systems());

    public static StartLife Live(World world, ulong land, int years)
    {
        var first = People(world);
        var (looks, food, least, most) = (0, 0L, int.MaxValue, 0);
        List<int> onGround = [];
        for (var year = 1; year <= years; year++)
        {
            var (goods, looksOfYear) = (0L, 0);
            while (world.Now < (long)year * Calendar.FourDays)
            {
                world.Tick();
                if (world.Now % Look != 0)
                {
                    continue;
                }
                goods += Ownership.All<Pile>(world, Ownership.FirstCity).Sum(item => item.Component.Amount);
                looksOfYear++;
                if (People(world) > 0)
                {
                    var days = Pantry.FoodDays(world);
                    (looks, food, least, most) = (looks + 1, food + days, year > 1 ? Math.Min(least, days) : least, Math.Max(most, days));
                }
            }
            onGround.Add((int)(goods / looksOfYear));
        }
        return new(land, first, People(world), CityLog.Of(world), new(least, (int)(food / Math.Max(1, looks)), most), onGround);
    }

    /// <summary>What is wrong with the start, one line for each kind of fault, in words for a person who never saw the rules.</summary>
    public static IReadOnlyList<string> Faults(IReadOnlyList<StartLife> lives)
    {
        List<string> faults = [];
        void Say(Func<StartLife, bool> isWrong, Func<StartLife[], string> what)
        {
            if (lives.Where(isWrong).ToArray() is { Length: > 0 } bad)
            {
                faults.Add($"{what(bad)} (lands: {string.Join(", ", bad.Select(life => life.Land))})");
            }
        }

        Say(life => life.Log.DiedOfHunger > 0, bad => $"{People(bad, log => log.DiedOfHunger)} died of hunger.");
        Say(life => life.Log.DiedOfThirst > 0, bad => $"{People(bad, log => log.DiedOfThirst)} died of thirst.");
        Say(life => life.Log.DiedOfCold > 0 && lives.Sum(other => other.Log.DiedOfCold) > MostCold,
            bad => $"{People(bad, log => log.DiedOfCold)} died of cold. Only {MostCold} on all lands together are luck.");
        Say(life => life.Log.Left > 0, bad => $"{People(bad, log => log.Left)} went away, because their life was bad.");
        // Whatever took them, also a cause that no log names.
        Say(life => life.Last * 4 < life.First * 3, bad => $"Only {bad.Sum(life => life.Last)} of {bad.Sum(life => life.First)} people were left at the end.");
        Say(life => life.Food.Least < LeastFood,
            bad => $"After the first year, the food fell to {Days(bad.Min(life => life.Food.Least))} days. A village needs food for {Days(LeastFood)} days at each moment.");
        Say(life => life.Food.Most > MostFood,
            bad => $"The food grew to {Days(bad.Max(life => life.Food.Most))} days. More than {Days(MostFood)} days is more than the start needs.");
        Say(life => GrowsForEver(life.OnGround),
            bad => $"The goods on the ground grew for years, up to {bad.Max(life => life.OnGround[^1])}. Nobody uses them.");
        return faults;
    }

    private static bool GrowsForEver(IReadOnlyList<int> goods) => goods.Count > 2 && goods[^1] > FewGoods && goods[^1] == goods.Max() && goods[^1] > 2 * goods[0];

    public static string Days(int hundredths) => (hundredths / 100.0).ToString("0.0", CultureInfo.InvariantCulture);

    private static string People(StartLife[] lives, Func<CityLog, int> of) => lives.Sum(life => of(life.Log)) is var people && people == 1 ? "1 person" : $"{people} people";

    private static int People(World world) => Ownership.All<Needs>(world, Ownership.FirstCity).Count;
}
