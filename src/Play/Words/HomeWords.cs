using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;

namespace Terra.Play.Words;

/// <summary>Says in words who lives in a home, and what they have there.</summary>
public static class HomeWords
{
    public static bool IsHome(World world, int building) =>
        world.TryGet<Building>(new(building), out var its) && its.Kind.Home is not null && Storage.IsReady(world, new(building));

    public static IReadOnlyList<int> People(World world, int home) =>
        [.. world.All<Resident>().Where(item => item.Component.Home == home).Select(item => item.Entity.Id)];

    public static int Beds(World world, int home) => world.Get<Building>(new(home)).Kind.Home?.Beds ?? 0;

    /// <summary>For how long the food of this home lasts for its people, in hundredths of a day.</summary>
    public static int FoodDays(World world, int home)
    {
        var need = People(world, home).Sum(person =>
            Body.IsAdult(world.Get<Citizen>(new(person)), world.Now) ? Needs.FoodPerDay : Needs.FoodPerDay * 3 / 5);
        return need == 0 ? 0 : (int)(Needs.FoodIn(Held(world, home)) * 100 / need);
    }

    public static string Food(World world, Texts texts, int home) =>
        FoodDays(world, home) is var days and > 0 ? texts["home.food", CityWords.Days(texts, days)] : texts["home.no-food"];

    /// <summary>The wood of the home and what it means in this season.</summary>
    public static (string Text, Level Level) Firewood(World world, Texts texts, int home)
    {
        var logs = Held(world, home)[Good.Wood];
        if (People(world, home).Count == 0)
        {
            return (texts["fire.empty"], Level.Good);
        }
        return Clock.SeasonOf(world.Now) switch
        {
            Season.Winter when Hearth.IsLit(world, new(home)) => (texts["fire.lit"], Level.Good),
            Season.Winter when logs > 0 => (texts["fire.waits"], Level.Good),
            Season.Winter => (texts["fire.none"], Level.Bad),
            Season.Autumn when logs < Pantry.WinterLogs => (texts["fire.fills"], Level.Low),
            Season.Autumn => (texts["fire.ready"], Level.Good),
            _ => (texts["fire.later"], Level.Good),
        };
    }

    private static Amounts Held(World world, int home) => world.TryGet<Stock>(new(home), out var stock) ? stock.Held : Amounts.Empty;
}
