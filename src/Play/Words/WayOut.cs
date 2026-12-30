using System.Runtime.CompilerServices;
using RuleNotice = Terra.Sim.Notices.Notice;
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
/// <param name="Kind">What the button does.</param>
/// <param name="Help">What helps, for the tip.</param>
/// <param name="Type">The building to build, or the one that the button is about.</param>
/// <param name="Thing">What the button selects, or 0.</param>
public sealed record WayOut(StepKind Kind, string Help, BuildingType? Type = null, int Thing = 0)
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

        // Another place beside the same bare ground brings nothing.
        var isBare = weak.Lack == PlaceLack.More && world.Ours<Building>()
            .Where(item => item.Component.Role == Role.Wood && Storage.IsReady(world, item.Entity)).All(item => ImportanceWords.HasNoTrees(world, item.Entity));
        return Repair(world, texts, weak, isBare ? texts["growth.advice.trees"] : null);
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

    // One button for what a kind of work lacks, or null when the city cannot build the place.
    private static WayOut? Repair(World world, Texts texts, WeakPlace weak, string? words = null) => weak.Place == 0
        ? KnowledgeRules.Check(world, weak.Type, Ownership.FirstCity) == Refusal.None ? new(StepKind.Build, words ?? weak.Say(texts), weak.Type) : null
        : weak.Lack != PlaceLack.Site && Importances.Of(world, Ownership.FirstCity, weak.Type) != Importance.High && Supply.CanMatter(world, Ownership.FirstCity, weak.Type)
            ? new(StepKind.Importance, texts["notice.help.importance", texts[$"building.{weak.Type}"]], weak.Type, weak.Place)
            : new(StepKind.Look, weak.Say(texts), weak.Type, weak.Place);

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
