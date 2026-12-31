using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Tutorial;

/// <summary>
/// The table of the lessons, the first ones first. Each one teaches how to do something, and none says what to build. A new
/// lesson is a new row here, with its texts <c>tutorial.&lt;name&gt;.title</c> and <c>tutorial.&lt;name&gt;</c>.
/// </summary>
public static class LessonRows
{
    /// <summary>The wild food is near one of our stores, in millimetres.</summary>
    private const long Near = 60_000;

    /// <summary>Somebody comes to a new workplace by itself within seconds. After a minute, it is a lack.</summary>
    internal const long LongEmpty = 60 * World.TicksPerSecond;

    private static readonly string[] Foods = [.. Enum.GetValues<WildType>().Where(type => Needs.FoodIn(WildKinds.Of(type).Good) > 0).Select(type => $"{type}")];

    public static IReadOnlyList<LessonRow> All { get; } =
    [
        new("Camera") { Done = now => now.HasMoved, Follows = true },
        new("Choose") { Done = now => now.Selected.Any(id => IsOurAdult(now.World, id)), Follows = true },
        new("Food")
        {
            Begins = now => RipeFood(now.World) is not null,
            Stays = now => RipeFood(now.World) is not null,
            Order = TakesFromTheWild,
            Forms = Foods,
            Form = now => $"{RipeFood(now.World)}",
            Follows = true,
            IsForNeed = true,
        },
        new("Tree")
        {
            Begins = now => RipeFood(now.World) is null && now.World.All<Tree>().Count > 0,
            Stays = now => RipeFood(now.World) is null,
            Order = TakesFromTheWild,
            Follows = true,
        },
        new("Build")
        {
            Begins = now => CanBuild(now.World),
            Order = (_, order) => order is PlaceBuilding or PlaceFarm or PlaceRoad or PlaceCanal or PlaceBridge,
            Follows = true,
        },
        new("Pause") { Begins = now => now.CanPause && now.World.Ours<Site>().Count > 0, Done = now => now.IsPaused },
        new("Work")
        {
            Place = (world, place) => HireSystem.Workers(world, place).Any(worker => !world.Get<Job>(worker).IsFixed),
            Order = (world, order) => order is AssignJob job && Storage.IsReady(world, new(job.Workplace)),
        },
        new("Release")
        {
            Begins = HasFixed,
            Stays = HasFixed,
            Order = (_, order) => order is FixJob { IsFixed: false },
            After = ("Work", 2),
        },
        new("Priority")
        {
            Place = (world, place) => world.Get<Building>(place) is var building && ImportanceWords.LacksPeople(world, place)
                && building.Role is not (Role.Store or Role.Square) && Importances.Of(world, Ownership.FirstCity, building.Type) != Importance.High,
            Steady = LongEmpty,
            Order = (_, order) => order is ChooseImportance,
        },
        new("Shelf")
        {
            Place = (world, place) => Storage.IsStore(world, place) && world.TryGet<Stock>(place, out var stock) && GoodKinds.All.Any(good => stock.Held[good] > 0),
            NeedsSelection = true,
            Order = (_, order) => order is FixShelf,
        },
        new("Soldier")
        {
            Place = (world, place) => world.Get<Building>(place).Kind.Drill is not null && HasArms(world, place),
            Order = (_, order) => order is StartDuty,
        },
        new("March")
        {
            Begins = now => now.World.Ours<Duty>().Any(item => now.World.Get<Hands>(item.Entity).Weapon != Good.None) || (HasSoldier(now) && !now.Places.Any(place => HasArms(now.World, place))),
            Stays = HasSoldier,
            Order = (_, order) => order is StartDuty { Kind: DutyKind.Advance or DutyKind.Patrol or DutyKind.Attack },
        },
        new("Civilian")
        {
            Begins = HasSoldier,
            Stays = HasSoldier,
            Order = (_, order) => order is EndDuty,
            After = ("March", 1),
        },
        new("Fight")
        {
            Begins = now => now.SeesEnemy && HasSoldier(now),
            Stays = now => now.SeesEnemy && HasSoldier(now),
            Order = (_, order) => order is StartDuty { Kind: DutyKind.Attack },
            IsForNeed = true,
            IsForFight = true,
        },
        new("School")
        {
            Place = (world, place) => world.Get<Building>(place).Role == Role.School && KnowledgeRules.Of(world) is { } known && Practice.Open(world, known).Any(),
            Order = (_, order) => order is Study { Statistic: not null },
        },
        new("Chest") { Begins = now => CoinRules.Pays(now.World), Done = now => now.IsChestOpen },
        new("Deal")
        {
            Begins = now => SquareRows.CanDeal(now.Whole),
            Stays = now => SquareRows.CanDeal(now.Whole),
            Place = (world, place) => world.Get<Building>(place).Role == Role.Square,
            Done = now => now.IsDealOpen,
        },
        new("Lead") { Done = now => now.IsLeading && now.HasWalked, IsInside = true, Follows = true, IsForNeed = true, IsForFight = true },
    ];

    public static string Title(Texts texts, LessonRow row) => texts[$"tutorial.{row.Name}.title"];

    /// <summary>The words for the list of the menu, with all their forms.</summary>
    public static string Again(Texts texts, LessonRow row) =>
        string.Join('\n', row.Forms.Count == 0 ? [texts[Key(row, null)]] : row.Forms.Select(form => texts[Key(row, form)]));

    internal static string Key(LessonRow row, string? form) => $"tutorial.{row.Name}{(form is null ? "" : $".{form}")}";

    private static bool IsOurAdult(World world, int id) => Kind.Of(world, id) is { Thing: Thing.Adult, IsForeign: false };

    private static bool TakesFromTheWild(World world, Order order) => order is Send { Errand.Kind: ErrandKind.Gather or ErrandKind.Chop };

    private static bool HasFixed(LessonMoment now) => now.Selected.Any(id => now.World.TryGet<Job>(new(id), out var job) && job.IsFixed && !now.World.IsForeign(id));

    private static bool HasSoldier(LessonMoment now) => now.World.Ours<Duty>().Count > 0;

    private static bool HasArms(World world, Entity place) => world.TryGet<Stock>(place, out var stock) && GoodKinds.Weapons.Any(arm => stock.Held[arm] > 0);

    // A building with a price, because a way of earth is always possible.
    private static bool CanBuild(World world) => BuildMenu.All(world).Any(design => StageRules.IsOpen(world, design)
        && !BuildMenu.KindOf(world, design).Cost.Equals(Amounts.Empty) && BuildMenu.Missing(world, design).Equals(Amounts.Empty));

    // The nearest wild food to our stores that a click would bring home.
    private static WildType? RipeFood(World world)
    {
        Position[] stores = [.. world.Ours<Stock>().Where(item => Storage.IsStore(world, item.Entity)).Select(item => world.Get<Position>(item.Entity))];
        long Far(Position at) => stores.Length == 0 ? long.MaxValue : stores.Min(store => Square(store.X - at.X) + Square(store.Z - at.Z));
        var ripe = world.All<Wild>().Where(item => Needs.FoodIn(item.Component.Kind.Good) > 0 && WildRules.Left(item.Component, world.Now) > 0
                && !Sights.IsHidden(world, Ownership.FirstCity, item.Entity.Id))
            .Select(item => (item.Component, At: world.Get<Position>(item.Entity))).Select(item => (item.Component, item.At, Far: Far(item.At)))
            .Where(item => item.Far < Near * Near).OrderBy(item => item.Far);
        return ripe.Where(item => WildWords.PlaceFor(world, item.Component.Kind.Good, item.At) is not null).Select(item => (WildType?)item.Component.Type).FirstOrDefault();
    }

    private static long Square(long number) => number * number;
}
