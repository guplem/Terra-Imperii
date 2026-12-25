using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Pastimes;
using Terra.Sim.Work;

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
            "freezing" => person => world.TryGet<Needs>(person, out var needs) && needs.Warmth < VeryCold && !Clock.IsNight(world.Now) && !world.Has<Sim.Families.Leaving>(person),
            "idle" => person => IsAdult(person) && !world.Has<Job>(person) && !world.Has<Errand>(person) && world.Has<Doing>(person),
            "waiting-builder" => person => IsAdult(person) && PersonWhy.Of(world, play.Texts, person.Id).StartsWith(play.Texts["why.wait.site", ""], StringComparison.Ordinal),
            "guest" => person => world.TryGet<Visit>(person, out var visit) && visit.At != 0,
            "any-child" => person => !IsAdult(person) && FamilyWords.Of(world, person.Id).Count > 0,
            _ => null,
        };
    }

    private IEnumerable<Entity> Those(Func<Entity, bool> isWanted) => play.World.Ours<Citizen>().Select(item => item.Entity).Where(isWanted);
}
