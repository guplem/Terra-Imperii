using Terra.Play.Cities;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>The one calm choice for a kind of work: less, normal or more.</summary>
public static class EffortWords
{
    /// <summary>In the order of the buttons.</summary>
    public static readonly IReadOnlyList<Effort> All = [Effort.Less, Effort.Normal, Effort.More];

    /// <summary>The choice of now. An order that waits counts too: else a click during a pause shows nothing.</summary>
    public static Effort Of(World world, IReadOnlyList<Order> waiting, BuildingType type) =>
        waiting.OfType<ChooseEffort>().LastOrDefault(order => BuildingKinds.RoleOf(order.Type) == BuildingKinds.RoleOf(type))?.Effort ?? Efforts.Of(world, Ownership.FirstCity, type);

    /// <summary>The one that a key gives: more, then less, then normal again.</summary>
    public static Effort After(Effort now) => now switch { Effort.Normal => Effort.More, Effort.More => Effort.Less, _ => Effort.Normal };

    /// <summary>What the choice does. Wood and stone also have a stock that follows it.</summary>
    public static string Help(Texts texts, BuildingType type, Effort effort)
    {
        var help = texts[$"effort.{effort}.help"];
        return Supply.GoodOf(type) is not { } good || effort == Effort.Normal ? help
            : good == Good.Wood && effort == Effort.Less ? $"{help} {texts["effort.Less.wood"]}"
            : $"{help} {texts[$"effort.{effort}.stock", texts[$"good.{good}"]]}";
    }

    /// <summary>
    /// The good that the city has enough of, so nobody makes more of it, or null. It is no problem then that nobody works
    /// there.
    /// </summary>
    public static Good? Enough(World world, BuildingType type) =>
        Made(type) is { } good && Supply.Of(world, Ownership.FirstCity, type) == SupplyLevel.Plenty ? good : null;

    /// <summary>The jobs that wait for somebody. A place whose work nobody needs has none, and less work means one job.</summary>
    public static int OpenJobs(World world, Entity workplace)
    {
        var building = world.Get<Building>(workplace);
        if (building.Role == Role.Store)
        {
            return Math.Max(0, StoreWork.Wanted(world, workplace) - HireSystem.Workers(world, workplace).Count);
        }
        var all = Sim.Money.Shops.Jobs(world, workplace);
        var jobs = Supply.EffortNow(world, Ownership.FirstCity, building.Type) == Effort.Less ? Math.Min(1, all) : all;
        return IsNeeded(world, workplace) ? Math.Max(0, jobs - HireSystem.Workers(world, workplace).Count) : 0;
    }

    /// <summary>A workplace with nobody, although the city could use its work.</summary>
    public static bool LacksPeople(World world, Entity workplace)
    {
        var building = world.Get<Building>(workplace);
        return Sim.Money.Shops.Jobs(world, workplace) > 0 && Storage.IsReady(world, workplace) && HireSystem.Workers(world, workplace).Count == 0
            && IsNeeded(world, workplace);
    }

    /// <summary>Why it is fine that nobody works in this place now, or null when it has people or lacks them.</summary>
    internal static Saying? WhyEmpty(World world, Texts texts, Entity workplace)
    {
        if (HireSystem.Workers(world, workplace).Count > 0 || IsNeeded(world, workplace))
        {
            return null;
        }
        var type = world.Get<Building>(workplace).Type;
        return !Digging.HasLeft(world, world.Get<Building>(workplace)) ? new Saying("state.dug-out")
            : Enough(world, type) is { } good ? EnoughOf(world, texts, good, "state.enough")
            : HasNoTrees(world, workplace) ? new Saying("state.no-trees")
            : WorkFire.WaitsForHomes(world, workplace) ? new Saying(BuildingWords.FireKey(world, workplace, "state"))
            : BuildingKinds.RoleOf(type) == Role.Farm && !Supply.HasFieldWork(world, workplace) ? new Saying(Clock.IsWinter(world.Now) ? "state.farm-winter" : "state.farm-grows")
            : BuildingKinds.RoleOf(type) == Role.Tools ? BuildingWords.IdleBench(world, texts, workplace)
            : BuildingKinds.RoleOf(type) == Role.Store ? null
            : Supply.MakesFood(world, Ownership.FirstCity, type) && Supply.Of(world, Ownership.FirstCity, type) == SupplyLevel.Plenty ? new Saying("state.enough-food")

            : WorkGoods.IsNearlyFull(world, workplace) ? new Saying("state.nearly-full", texts[$"good.{WorkGoods.Made(world, workplace)}"])

            // The state of a place with people says which good is missing, or what a school waits for.
            : !WorkGoods.AreThere(world, workplace) || BuildingKinds.RoleOf(type) == Role.School ? null
            : world.Has<Idled>(workplace) ? new Saying("state.idled")
            : new Saying("state.not-needed");
    }

    /// <summary>Why nobody makes more of it: the city has enough, or the stores have as much as the player wants.</summary>
    internal static Saying EnoughOf(World world, Texts texts, Good good, string key) => Supply.IsOwn(world, Ownership.FirstCity, good)
        ? new($"{key}.own", texts[$"good.{good}"])
        : new(key, texts[$"good.{good}"]);

    /// <summary>The city can use more of this work, and the place can give it.</summary>
    internal static bool IsNeeded(World world, Entity workplace) => (world.Get<Building>(workplace).Role != Role.Store || StoreWork.IsLate(world, workplace))
        && (world.Get<Building>(workplace).Role != Role.Tools || AskRules.HasWork(world, workplace)) && Supply.IsNeeded(world, workplace) && !HasNoTrees(world, workplace) && !WorkFire.WaitsForHomes(world, workplace)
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
