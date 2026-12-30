using System.Runtime.CompilerServices;
using RuleNotice = Terra.Sim.Notices.Notice;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Paths;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>What helps best now against a lack of wood or food. The words of the notice and its button come from one answer.</summary>
/// <param name="Kind">What the button does, or null when only time helps.</param>
/// <param name="Help">What helps, for the tip.</param>
/// <param name="Type">The building to build, or the one that the button is about.</param>
/// <param name="Thing">What the button selects, or 0.</param>
public sealed record WayOut(StepKind? Kind, string Help, BuildingType? Type = null, int Thing = 0)
{
    // To look for ways takes some time, and a plant does not run away.
    private const int Stays = 2 * World.TicksPerSecond;

    private static readonly ConditionalWeakTable<World, Land> Lands = [];

    /// <summary>The way out of the problem, or null when the player can do nothing that helps now.</summary>
    internal static WayOut? Of(World world, Texts texts, RuleNotice notice) => notice.Kind switch
    {
        NoticeKind.LittleFuel => Wood(world, texts),
        NoticeKind.Freezing when RuleNotices.MissingLogs(world) is not null => Wood(world, texts),

        // Hungry people beside full stores live too far away, and more food does not reach them.
        NoticeKind.LittleFood when Pantry.FoodDays(world) < Enough => Food(world, texts),
        _ => null,
    };

    // In hundredths of a day. The notice goes away at this number.
    private const int Enough = 290;

    private static WayOut? Wood(World world, Texts texts)
    {
        var weak = WeakPlace.Of(world, Culture.PeopleOf(world).First(Role.Wood));
        if (weak.Lack != PlaceLack.More)
        {
            return Repair(world, texts, weak);
        }
        Entity[] camps = [.. world.Ours<Building>().Where(item => item.Component.Role == Role.Wood && Storage.IsReady(world, item.Entity)
            && !ImportanceWords.HasNoTrees(world, item.Entity)).Select(item => item.Entity)];
        if (camps.Length == 0)
        {
            // With no trees near, the old places bring nothing.
            return Repair(world, texts, weak, texts["growth.advice.trees"]);
        }
        if (camps.Any(camp => WorkGoods.IsNearlyFull(world, camp)))
        {
            // The cutters stop, because nobody carries their logs away. Another place would only have another heap.
            return StoreChoice.HasRoom(world, Good.Wood) ? new(null, texts["notice.help.logs-wait"])
                : world.Ours<Building>().Any(item => item.Component.Kind.Stores(Good.Wood) && Storage.IsStore(world, item.Entity) && Storage.Capacity(world, item.Entity, Good.Wood) > Storage.Held(world, item.Entity, Good.Wood))
                    ? new(null, texts["notice.help.logs-number"])
                : StoreChoice.IsPlanned(world, Good.Wood) || StoreChoice.For(world, Good.Wood) is not { } store ? null
                : new(StepKind.Build, texts["notice.help.logs-room"], store);
        }

        // Full places that cut enough before the winter need only time. Else a small village builds one place after the other.
        return Coming(world, camps) >= Pantry.MissingWinterLogs(world) ? new(null, texts["notice.help.cutters"]) : Repair(world, texts, weak);
    }

    // What the woodcutters of now bring until the first snow, when they cut as much as a busy camp does in a usual year.
    private static long Coming(World world, IReadOnlyList<Entity> camps)
    {
        var left = Math.Max(0, Calendar.TicksPerYear - Calendar.TicksPerDay - (world.Now % Calendar.TicksPerYear));
        return camps.Sum(camp => HireSystem.Workers(world, camp).Count) * (long)WoodNear.OfACutter * left / Calendar.TicksPerYear;
    }

    private static WayOut? Food(World world, Texts texts)
    {
        var (people, city, isWinter) = (Culture.PeopleOf(world), Ownership.FirstCity, Clock.IsWinter(world.Now));
        var land = Lands.GetOrCreateValue(world);
        if (land.Plants(world) is { } plants)
        {
            return new(StepKind.Look, texts["notice.help.plants"], Thing: plants.Id);
        }

        // A hunt feeds at once, in each season.
        var hunt = people.All(Role.Hunt).Count == 0 ? null : WeakPlace.Of(world, people.First(Role.Hunt));
        var hasGame = hunt is not null && land.HasGame(world, hunt.Place != 0 && Storage.IsReady(world, new(hunt.Place)) ? new Entity(hunt.Place) : null);
        if (hasGame && hunt!.Place != 0)
        {
            return Repair(world, texts, hunt);
        }

        // Then what already waits for a mill or an oven, and then a place that is missing.
        foreach (var type in WeakPlace.Slow(world))
        {
            if (Repair(world, texts, WeakPlace.Of(world, type)) is { } slow)
            {
                return slow;
            }
        }
        if (hasGame && Repair(world, texts, hunt!) is { } camp)
        {
            return camp;
        }

        // The farmers bring in ripe grain in each season. But what somebody sows in autumn feeds nobody before the next summer.
        var isLate = Clock.SeasonOf(world.Now) >= Season.Autumn;
        foreach (var type in WeakPlace.Idle(world).Append(people.First(Role.Farm)))
        {
            var weak = WeakPlace.Of(world, type);
            if ((!isLate || weak.Lack is PlaceLack.Empty or PlaceLack.Few) && Repair(world, texts, weak) is { } farm)
            {
                return farm;
            }
        }

        // In winter, no messenger leaves. A neighbor with closed doors gives nothing.
        var closed = Relations.ClosedTo(world, city);
        return !isWinter && Squares.Has(world, city) && SquareRows.Neighbors(world, texts).Any(neighbor => neighbor.Obstacle is null && !closed.Contains(neighbor.City))
            ? new(StepKind.Square, texts["notice.help.deal"]) : null;
    }

    // One button for what a kind of work lacks, or null when the city cannot build the place. A place that stands still for another
    // reason than its people gets no second one. Only a field grows with nobody.
    private static WayOut? Repair(World world, Texts texts, WeakPlace weak, string? words = null) => weak.Place == 0
        ? (words is not null || weak.Lack == PlaceLack.None || BuildingKinds.RoleOf(weak.Type) == Role.Farm || AreFull(world, BuildingKinds.RoleOf(weak.Type)))
            && KnowledgeRules.Check(world, weak.Type, Ownership.FirstCity) == Refusal.None ? new(StepKind.Build, words ?? weak.Say(texts), weak.Type) : null
        : weak.Lack != PlaceLack.Site && Importances.Of(world, Ownership.FirstCity, weak.Type) != Importance.High && Supply.CanMatter(world, Ownership.FirstCity, weak.Type)
            ? new(StepKind.Importance, texts["notice.help.importance", texts[$"building.{weak.Type}"]], weak.Type, weak.Place)
            : new(StepKind.Look, weak.Say(texts), weak.Type, weak.Place);

    private static bool AreFull(World world, Role role) => world.Ours<Building>()
        .All(item => item.Component.Role != role || !Storage.IsReady(world, item.Entity) || HireSystem.Workers(world, item.Entity).Count >= item.Component.Kind.Jobs);

    // What grows and lives around the stores of one world.
    private sealed class Land
    {
        private readonly FoodAround _food = new(new Ways());
        private (long At, Entity? Source) _plants = (-1, null);
        private (long At, Entity? Camp, bool Has) _game = (-1, null, false);

        public Entity? Plants(World world)
        {
            if (_plants.At != world.Now / Stays || (_plants.Source is { } last && (!world.TryGet<Wild>(last, out var wild) || WildRules.Left(wild, world.Now) == 0)))
            {
                _plants = (world.Now / Stays, _food.Plants(world, Ownership.FirstCity));
            }
            return _plants.Source;
        }

        public bool HasGame(World world, Entity? camp)
        {
            if (_game.At != world.Now / Stays || _game.Camp != camp)
            {
                _game = (world.Now / Stays, camp, _food.HasGame(world, Ownership.FirstCity, camp));
            }
            return _game.Has;
        }
    }
}
