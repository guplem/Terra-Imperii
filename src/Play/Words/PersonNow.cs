using Terra.Play.Cities;
using Terra.Play.Stories;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>
/// What a person does at this moment, in short facts. An empty text has nothing true to say, and the screen shows no line
/// for it.
/// </summary>
/// <param name="Doing">The action, such as "Goes to fetch wood".</param>
/// <param name="Why">The reason, with its number when there is one.</param>
/// <param name="Then">The next step, with a small first letter.</param>
/// <param name="Goal">The thing where the person goes or works, or 0.</param>
/// <param name="Place">The name of the goal.</param>
/// <param name="Metres">The straight way that is left, or 0 for a person who is there.</param>
/// <param name="At">The end of the walk, also when no thing is there. Null for a person who does not walk.</param>
public sealed record PersonNow(string Doing, string Why, string Then, int Goal, string Place, int Metres, Position? At)
{
    /// <summary>The action beside a tile that leads to the goal. The tile already says where, so "Brings 2 stones" is enough.</summary>
    public string Brief { get; init; } = Doing;

    /// <summary>The name on the tile that leads to the goal. The words beside it already say that it is a site.</summary>
    public string Link { get; init; } = "";

    public static PersonNow Of(World world, Texts texts, int person)
    {
        var entity = new Entity(person);
        var doing = PersonWords.Doing(world, texts, person);
        if (world.IsForeign(person))
        {
            // Our people see what a stranger does, but not where the way ends or what it is for.
            return new(doing, "", "", 0, "", 0, null);
        }
        var end = End(world, entity);
        var goal = Target(world, entity);
        return new(doing, PersonWhy.Of(world, texts, person), Next(world, texts, entity), goal, goal == 0 ? "" : Name(world, texts, person, goal), end is { } at ? Apart(world.Get<Position>(entity)!, at) : 0, end)
        {
            Brief = goal == 0 ? doing : Short(world, texts, entity, goal, doing) ?? doing,
            Link = goal == 0 ? "" : world.Has<Site>(new(goal)) && world.TryGet<Building>(new(goal), out var site) ? BuildingWords.Name(world, texts, site) : Name(world, texts, person, goal),
        };
    }

    // Danger, deep water or a tool in the way have other words, and those stay whole.
    private static string? Short(World world, Texts texts, Entity person, int goal, string doing)
    {
        if (!world.TryGet<Errand>(person, out var errand) || errand.To != goal || !world.TryGet<Doing>(person, out var act))
        {
            return null;
        }
        if (errand.Kind == ErrandKind.Build)
        {
            var isWalk = IsWalk(act.Act);
            return doing == PersonWords.Work(world, texts, errand, isWalk) ? texts[isWalk ? "brief.goes-build" : "brief.builds"] : null;
        }
        if (errand.Kind == ErrandKind.Fetch)
        {
            // The tiles of the basket say what is in it.
            return doing == KeeperWords.Doing(world, texts, person, errand) ? texts["brief.basket"] : null;
        }
        var load = errand.Kind == ErrandKind.Haul ? texts[$"units.{errand.Good}", Carriers.Holds(world, person, errand.Good)] : "";
        return load.Length > 0 && doing.StartsWith(texts["doing.bring", load, ""], StringComparison.Ordinal) ? texts["brief.brings", load] : null;
    }

    /// <summary>The end of the walk of this moment, or null for a person who does not walk.</summary>
    public static Position? End(World world, Entity person) =>
        world.IsForeign(person.Id) ? null
        : !world.TryGet<Doing>(person, out var doing) || !IsWalk(doing.Act) ? null
        : doing.Act.Target == 0 ? doing.Act.Place
        : world.TryGet<Building>(new(doing.Act.Target), out var building) ? building.Entrance.Center
        : world.TryGet<Position>(new(doing.Act.Target), out var at) ? at
        : null;

    internal static bool IsWalk(Act act) => act.Deed is Deed.Walk or Deed.Enter;

    private static int Target(World world, Entity person)
    {
        if (!world.TryGet<Doing>(person, out var doing) || doing.Act.Target is not (> 0 and var target) || !world.Has<Position>(new(target)))
        {
            return 0;
        }
        // The panel has the own workplace and the own home already, so there they say nothing new.
        var isKnown = (world.TryGet<Job>(person, out var job) && job.Workplace == target) || FamilyWords.HomeOf(world, person.Id) == target;
        return IsWalk(doing.Act) || (!isKnown && world.Has<Building>(new(target))) ? target : 0;
    }

    private static string Name(World world, Texts texts, int person, int thing) =>
        FamilyWords.HomeOf(world, person) == thing ? texts["home"]
        : world.TryGet<Building>(new(thing), out var building) && world.Has<Site>(new(thing)) ? texts["now.site", BuildingWords.Name(world, texts, building)]
        : building is not null ? BuildingWords.Name(world, texts, building)
        : world.TryGet<Pile>(new(thing), out var pile) ? texts["now.pile", texts[$"good.{pile.Good}"]]
        : world.Has<Carrier>(new(thing)) ? CartWords.Name(world, texts, thing)
        : world.Has<Grave>(new(thing)) ? StoryWords.NameOn(world, texts, thing)
        : world.Has<Tree>(new(thing)) ? texts["tree"]
        : world.TryGet<Wild>(new(thing), out var wild) ? texts[$"wild.{wild.Type}"]
        : world.TryGet<WildHerd>(new(thing), out var herd) ? texts[$"herd.{herd.Type}"]
        : world.TryGet<Plot>(new(thing), out var plot) && world.TryGet<Building>(new(plot.Farm), out var farm) ? BuildingWords.Name(world, texts, farm)
        : "";

    // Only a step that is sure. After a tree, for example, the camp decides again who carries the logs.
    private static string Next(World world, Texts texts, Entity person)
    {
        if (!world.TryGet<Errand>(person, out var errand) || !world.TryGet<Doing>(person, out var doing))
        {
            return "";
        }
        if (errand.Kind == ErrandKind.Haul)
        {
            var into = new Entity(errand.To);
            var isHeld = Carriers.Holds(world, person, errand.Good) > 0;
            return PersonWords.ReturnsTool(world, person) ? ""
                : !isHeld ? errand.To == 0 || !world.Has<Building>(into) ? "" : texts["then.bring", PersonWords.Where(world, texts, person.Id, errand.To)]
                : errand.Good == Good.Wood && world.Has<Household>(into) && Clock.IsWinter(world.Now) && !Hearth.IsLit(world, into) ? texts["then.fire"]
                : "";
        }
        if (errand.Kind == ErrandKind.Fetch)
        {
            return errand.From != 0 ? texts["then.bring", PersonWords.Where(world, texts, person.Id, errand.To)] : "";
        }
        if (errand.ForHome != 0)
        {
            return texts[errand.Good == Good.Wood ? "then.own-wood" : "then.own-food"];
        }
        if (errand.Kind == ErrandKind.Gather)
        {
            return world.TryGet<Wild>(new(errand.To), out var source) && WildWords.PlaceFor(world, source.Kind.Good, world.Get<Position>(new(errand.To))!, Crews.SiteOf(world, person)) is { } place
                ? texts["then.bring", PersonWords.Where(world, texts, person.Id, place.Id)]
                : "";
        }
        if (errand.Kind == ErrandKind.Eat)
        {
            return HasRest(world, person, errand) ? texts["then.rest"] : "";
        }
        return PersonWords.FetchesTool(world, person, errand, doing.Act) ? Small(PersonWords.Work(world, texts, errand, false)) : "";
    }

    // Who fetches food takes some for the family too.
    private static bool HasRest(World world, Entity person, Errand errand) =>
        FamilyWords.HomeOf(world, person.Id) is > 0 and var home && errand.From != home && world.TryGet<Needs>(person, out var needs)
        && errand.Amount > needs.Appetite(errand.Good) && Storage.Room(world, new(home), errand.Good) > 0
        && !(world.TryGet<Job>(person, out var job) && world.TryGet<Building>(new(job.Workplace), out var workplace) && workplace.Kind.Gathers == errand.Good);

    private static string Small(string text) => text.Length == 0 ? "" : $"{char.ToLowerInvariant(text[0])}{text[1..]}";

    private static int Apart(Position from, Position to)
    {
        long dx = from.X - to.X;
        long dz = from.Z - to.Z;
        return (int)Math.Round(Math.Sqrt((dx * dx) + (dz * dz)) / 1000);
    }
}
