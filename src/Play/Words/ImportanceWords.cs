using Terra.Play.Cities;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>The one calm choice for a kind of work: how important it is for the city.</summary>
public static class ImportanceWords
{
    /// <summary>In the order of the buttons.</summary>
    public static readonly IReadOnlyList<Importance> All = [Importance.Low, Importance.Normal, Importance.High];

    /// <summary>The choice of now. An order that waits counts too: else a click during a pause shows nothing.</summary>
    public static Importance Of(World world, IReadOnlyList<Order> waiting, BuildingType type) =>
        waiting.OfType<ChooseImportance>().LastOrDefault(order => BuildingKinds.RoleOf(order.Type) == BuildingKinds.RoleOf(type))?.Importance ?? Importances.Of(world, Ownership.FirstCity, type);

    /// <summary>The one that a key gives: high, then low, then normal again.</summary>
    public static Importance After(Importance now) => now switch { Importance.Normal => Importance.High, Importance.High => Importance.Low, _ => Importance.Normal };

    /// <summary>What the choice does. It also says when a work can not matter most, because the city has enough.</summary>
    public static string Help(World world, Texts texts, BuildingType type, Importance importance)
    {
        var help = texts[$"importance.{importance}.help"];
        return importance != Importance.High ? help
            : Made(type) is { } good ? $"{help} {texts["importance.High.enough", texts[$"good.{good}"]]}{(Supply.GoodOf(type) is null ? "" : $" {texts["importance.High.stock"]}")}"
            : Supply.IsForFood(world, Ownership.FirstCity, type) ? $"{help} {texts["importance.High.food"]}" : help;
    }

    /// <summary>
    /// The good that the city has enough of, so nobody makes more of it, or null. It is no problem then that nobody works
    /// there.
    /// </summary>
    public static Good? Enough(World world, BuildingType type) =>
        Made(type) is { } good && Supply.Of(world, Ownership.FirstCity, type) == SupplyLevel.Plenty ? good : null;

    /// <summary>The jobs that wait for somebody. A place whose work nobody needs has none.</summary>
    public static int OpenJobs(World world, Entity workplace)
    {
        var building = world.Get<Building>(workplace);
        if (building.Role == Role.Store)
        {
            return Math.Max(0, StoreWork.Wanted(world, workplace) - HireSystem.Workers(world, workplace).Count);
        }
        var all = Sim.Money.Shops.Jobs(world, workplace);
        return IsNeeded(world, workplace) ? Math.Max(0, all - HireSystem.Workers(world, workplace).Count) : 0;
    }

    /// <summary>A workplace with nobody, although the city could use its work. When the player calls the work unimportant and nothing is short, it is no lack.</summary>
    public static bool LacksPeople(World world, Entity workplace)
    {
        var building = world.Get<Building>(workplace);
        return Sim.Money.Shops.Jobs(world, workplace) > 0 && Storage.IsReady(world, workplace) && HireSystem.Workers(world, workplace).Count == 0
            && IsNeeded(world, workplace) && !IsUnimportant(world, workplace);
    }

    private static bool IsUnimportant(World world, Entity workplace) => Supply.ImportanceNow(world, Ownership.FirstCity, world.Get<Building>(workplace).Type) == Importance.Low
        && Supply.Of(world, Ownership.FirstCity, world.Get<Building>(workplace).Type) != SupplyLevel.Low;

    /// <summary>Why it is fine that nobody works in this place now, or null when it has people or lacks them.</summary>
    internal static Saying? WhyEmpty(World world, Texts texts, Entity workplace)
    {
        if (HireSystem.Workers(world, workplace).Count > 0 || IsNeeded(world, workplace))
        {
            return HireSystem.Workers(world, workplace).Count == 0 && IsUnimportant(world, workplace) ? new Saying("state.unimportant") : null;
        }
        var type = world.Get<Building>(workplace).Type;
        return !Digging.HasLeft(world, world.Get<Building>(workplace)) ? new Saying("state.dug-out")
            : Enough(world, type) is { } good ? EnoughOf(world, texts, good, "state.enough")
            : HasNoTrees(world, workplace) ? new Saying("state.no-trees")
            : WorkFire.WaitsForHomes(world, workplace) ? new Saying(BuildingWords.FireKey(world, workplace, "state"))
            : BuildingKinds.RoleOf(type) == Role.Farm && !Supply.HasFieldWork(world, workplace) ? new Saying(Clock.IsWinter(world.Now) ? "state.farm-winter" : "state.farm-grows")
            : BuildingKinds.RoleOf(type) == Role.Tools ? BuildingWords.IdleBench(world, texts, workplace)
            : BuildingKinds.RoleOf(type) is Role.Store or Role.Square ? null
            : Supply.MakesFood(world, Ownership.FirstCity, type) && Supply.Of(world, Ownership.FirstCity, type) == SupplyLevel.Plenty ? new Saying("state.enough-food")

            : WorkGoods.IsNearlyFull(world, workplace) ? new Saying("state.nearly-full", texts[$"good.{WorkGoods.Made(world, workplace)}"])

            // The state of a place with people says which good is missing, or what a school waits for.
            : !WorkGoods.AreThere(world, workplace) || BuildingKinds.RoleOf(type) == Role.School ? null
            : world.Has<Idled>(workplace) ? new Saying("state.idled")
            : new Saying("state.not-needed");
    }

    /// <summary>Why nobody makes more of it: the city has enough, or the stores have as much as the player wants.</summary>
    internal static Saying EnoughOf(World world, Texts texts, Good good, string key) =>
        good == Good.Block && Supply.Goal(world, Ownership.FirstCity, good) == 0 ? new($"{key}.no-plan", texts[$"good.{good}"])
        : Supply.IsOwn(world, Ownership.FirstCity, good) ? new($"{key}.own", texts[$"good.{good}"])
        : new(key, texts[$"good.{good}"]);

    /// <summary>The city can use more of this work, and the place can give it.</summary>
    internal static bool IsNeeded(World world, Entity workplace) => (world.Get<Building>(workplace).Role != Role.Store || StoreWork.IsLate(world, workplace))
        && (world.Get<Building>(workplace).Role != Role.Tools || AskRules.HasWork(world, workplace)) && (world.Get<Building>(workplace).Role != Role.Square || Squares.IsNeeded(world, workplace)) && Supply.IsNeeded(world, workplace) && !HasNoTrees(world, workplace) && !WorkFire.WaitsForHomes(world, workplace)
        && WorkGoods.AreThere(world, workplace) && !world.Has<Idled>(workplace) && (world.Get<Building>(workplace).Role != Role.School || Schools.HasLessons(world, workplace));

    /// <summary>The people of this camp have nothing to cut.</summary>
    internal static bool HasNoTrees(World world, Entity camp) => world.Has<BareCamp>(camp);

    /// <summary>A wood camp with trees waits for people, so another camp would not bring more wood.</summary>
    internal static bool HasFreeCamp(World world) => world.Ours<Building>().Any(item =>
        item.Component.Role == Role.Wood && Storage.IsReady(world, item.Entity) && OpenJobs(world, item.Entity) > 0);

    /// <summary>Another camp is good advice only when the city needs its wood.</summary>
    internal static bool NeedsCamp(World world)
    {
        var level = Supply.Of(world, Ownership.FirstCity, Culture.PeopleOf(world).First(Role.Wood));
        var isLast = RuleNotices.Find(world, NoticeKind.NoTrees) is { Severity: Severity.Warning };
        return level == SupplyLevel.Low || (isLast && level == SupplyLevel.Fine);
    }

    /// <summary>The one good whose amount says if this workplace has something to do, or null.</summary>
    internal static Good? Made(BuildingType type) => Supply.GoodOf(type) ?? (BuildingKinds.RoleOf(type) == Role.Potter ? Good.Pot : null);
}
