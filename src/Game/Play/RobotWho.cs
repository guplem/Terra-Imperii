using System.Globalization;
using Godot;
using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Play;

/// <summary>People whom a script finds by what they do, for the panel of a person, such as `catch site-carrier 60`.</summary>
internal sealed partial class Robot
{
    // Below this, a person looks for a fire.
    private const int VeryCold = 300;

    /// <summary>The rule for this word, or null when it is no such word.</summary>
    private Func<Entity, bool>? Who(string what)
    {
        var world = play.World;
        bool Does(Entity person, Func<Errand, bool> isWanted) => world.TryGet<Errand>(person, out var errand) && isWanted(errand);
        bool IsAdult(Entity person) => Body.IsAdult(world.Get<Citizen>(person), world.Now);
        return what switch
        {
            "worker" => person => world.Has<Job>(person) && Does(person, errand => errand.Kind is ErrandKind.Craft or ErrandKind.Chop),
            "log-cutter" => person => world.Get<Hands>(person) is { HasToolInBelt: true, Load: Good.Wood },
            "store-carrier" => person => world.TryGet<Job>(person, out var job) && Storage.IsStore(world, new(job.Workplace)) && Does(person, errand => errand is { Kind: ErrandKind.Haul, From: 0 }),
            "site-carrier" => person => Does(person, errand => errand is { Kind: ErrandKind.Haul, From: 0 } && world.Has<Site>(new(errand.To))),
            "home-carrier" => person => Does(person, errand => errand is { Kind: ErrandKind.Haul, From: 0 } && world.Has<Sim.Homes.Household>(new(errand.To))),
            "keeper-out" => person => Does(person, errand => errand is { Kind: ErrandKind.Fetch, From: not 0 }),
            "keeper" => person => GoodKinds.All.Count(good => Sim.Homes.Basket.Of(world, person)[good] > 0) > 1,
            "keeper-wood" => person => Sim.Homes.Basket.Of(world, person) is var goods && goods[Good.Wood] > 0 && goods.Total > goods[Good.Wood],
            "jar-home" => person => Sim.Homes.Keepers.HomeOf(world, person) is { } own && Does(person, errand => errand.To == own.Id) && world.Get<Hands>(person).Load == Good.Water,
            "own-cutter" => person => Does(person, errand => errand is { Kind: ErrandKind.Chop, ForHome: not 0 }) && world.TryGet<Doing>(person, out var blow) && blow.Act.Deed == Deed.Chop,
            "own-logs" => person => Does(person, errand => errand is { Kind: ErrandKind.Haul, From: 0, ForHome: not 0, Good: Good.Wood }),
            "own-gatherer" => person => Does(person, errand => errand is { Kind: ErrandKind.Gather, ForHome: not 0 }) && world.TryGet<Doing>(person, out var picks) && picks.Act.Deed == Deed.Gather,
            "freezing" => person => world.TryGet<Needs>(person, out var needs) && needs.Warmth < VeryCold && !Clock.IsNight(world.Now) && !world.Has<Sim.Families.Leaving>(person),
            "idle" => person => IsAdult(person) && !world.Has<Job>(person) && !world.Has<Errand>(person) && world.Has<Doing>(person),
            "waiting-builder" => person => IsAdult(person) && PersonWhy.Of(world, play.Texts, person.Id).StartsWith(play.Texts["why.wait.site", ""], StringComparison.Ordinal),
            "guest" => person => world.TryGet<Visit>(person, out var visit) && visit.At != 0,
            "dreamer" => person => world.Has<Sim.Money.Dream>(person),
            "any-child" => person => !IsAdult(person) && FamilyWords.Of(world, person.Id).Count > 0,
            _ => null,
        };
    }

    private IEnumerable<Entity> Those(Func<Entity, bool> isWanted) => play.World.Ours<Citizen>().Select(item => item.Entity).Where(isWanted);

    // `tree:2` is the third tree from the start. `wild:BerryBush` is the nearest one, and `wild:BerryBush:2` the third one.
    private Vector2 OnLand(string[] parts, Vector2 middle)
    {
        var world = play.World;
        Vector2 Of(Entity entity) => world.Get<Position>(entity) is var at ? new(at.X / 1000f, at.Z / 1000f) : default;
        if (parts[0] == "newest-site")
        {
            return Of(world.Ours<Site>()[^1].Entity);
        }
        var things = parts[0] == "tree"
            ? world.All<Tree>().Select(item => item.Entity)
            : world.All<Wild>().Where(item => item.Component.Type == Enum.Parse<WildType>(parts[1])).Select(item => item.Entity);
        var number = parts[0] == "tree" ? 1 : 2;
        return things.Select(Of).OrderBy(at => at.DistanceTo(middle)).ElementAt(parts.Length > number ? int.Parse(parts[number], CultureInfo.InvariantCulture) : 0);
    }
}
