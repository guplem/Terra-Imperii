using System.Numerics;
using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Sight;
using Terra.Sim.Work;

namespace Terra.Play.Fights;

/// <summary>Who fights whom, for the marks, the words and the body that the player leads.</summary>
public static class Foes
{
    /// <summary>Somebody can be in a fight now. In peace, all questions of this folder cost nothing.</summary>
    public static bool AreThere(World world) => world.All<War>().Count > 0 || world.All<Aggressor>().Count > 0;

    /// <summary>The adult of another city is an open enemy of our people, and somebody of ours sees this person now.</summary>
    public static bool IsFoe(World world, int person) =>
        IsFoe(world, Ownership.FirstCity, new(person)) && Sights.Of(world, Ownership.FirstCity, new Entity(person)) == View.Seen;

    /// <summary>The nearest enemy who can hurt this person, or null. A person who runs hurts nobody.</summary>
    /// <param name="world">The world.</param>
    /// <param name="person">The person.</param>
    /// <param name="at">The place of the person, in metres.</param>
    /// <param name="most">No farther than this, in metres.</param>
    public static Entity? Nearest(World world, Entity person, Vector2 at, float most)
    {
        if (!AreThere(world))
        {
            return null;
        }
        var city = Ownership.Of(world, person);
        Entity? best = null;
        foreach (var (other, _) in world.All<Hands>())
        {
            var place = world.Get<Position>(other);
            var apart = Vector2.Distance(at, new(place.X / 1000f, place.Z / 1000f));
            if (apart < most && !world.Has<Flight>(other) && Fights(world, other) && IsFoe(world, city, other))
            {
                (best, most) = (other, apart);
            }
        }
        return best;
    }

    /// <summary>The person whom a fighter strikes now or has the order to attack, or 0.</summary>
    public static int TargetOf(World world, int person) =>
        world.TryGet<Doing>(new(person), out var doing) && doing.Act is { Deed: Deed.Strike, Target: > 0 } ? doing.Act.Target
        : world.TryGet<Duty>(new(person), out var duty) && duty.Kind == DutyKind.Attack ? duty.Target
        : 0;

    private static bool IsFoe(World world, int city, Entity person) =>
        world.TryGet<Citizen>(person, out var citizen) && Body.IsAdult(citizen, world.Now) && Targets.IsEnemy(world, city, person);

    private static bool Fights(World world, Entity person) => world.Has<Duty>(person) || world.Has<Fighter>(person)
        || world.Has<Controlled>(person) || world.Get<Hands>(person).Weapon != Good.None;
}
