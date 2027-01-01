using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Sim.Deals;

/// <summary>The people who walk for a promise: a teacher, or a family with a new home.</summary>
internal static class Movers
{
    /// <summary>A city with fewer people gives nobody away.</summary>
    private const int LeastPeople = 8;

    /// <summary>
    /// The family that would go, or null. It is the one that likes its city least, and the other city has a home for it.
    /// </summary>
    public static IReadOnlyList<Entity>? Family(World world, int giver, int taker) => Unit(world, giver, new HomeList(world, taker).LargestRoom);

    /// <summary>A family would go, but the other city has no home for it now.</summary>
    public static bool HasNoRoom(World world, int giver, int taker) => Family(world, giver, taker) == null && Unit(world, giver, int.MaxValue) != null;

    private static IReadOnlyList<Entity>? Unit(World world, int giver, int beds)
    {
        var units = FamilyUnits.All(world, giver);
        if (units.Sum(unit => unit.Count) < LeastPeople)
        {
            return null;
        }
        return units.Where(unit => unit.Count >= 2 && unit.Count <= beds && unit.All(person => IsFree(world, person)) && unit.Any(person => IsAdult(world, person)))
            .OrderBy(unit => unit.Sum(person => Mood.Of(world, person).Value) / unit.Count).ThenBy(unit => unit[0].Id).FirstOrDefault();
    }

    /// <summary>Sends somebody when nobody is on the way.</summary>
    public static void Send(World world, Entity promise, Promise known)
    {
        if (DayTrip.When(world, known.Giver, known.Taker, known.Part.Kind == DealKind.Knowledge ? Purpose.Teach : Purpose.Settle) != Departure.Now || world.All<Journey>().Any(item => item.Component.Subject == promise.Id))
        {
            return;
        }
        if (known.Part.Kind == DealKind.Knowledge)
        {
            // Another way was faster, for example the school. The word is kept all the same.
            if (KnowledgeRules.Knows(world, known.Part.Piece, known.Taker))
            {
                DealRules.Keep(world, promise);
            }
            else
            {
                Envoys.Send(world, known.Giver, new(known.Taker, Purpose.Teach, promise.Id, Stage.Go, world.Now, Load.None, Load.None));
            }
            return;
        }
        // Somebody of them lives there now, and the others lost the way. Nobody sends a second family.
        if (known.Left == 0)
        {
            DealRules.Keep(world, promise);
            return;
        }
        foreach (var person in Family(world, known.Giver, known.Taker) ?? [])
        {
            world.Remove<Errand>(person);
            world.Remove<Doing>(person);
            world.Remove<Stay>(person);
            world.Set(person, new Journey(known.Taker, Purpose.Settle, promise.Id, Stage.Go, world.Now, Load.None, Load.None));
        }
    }

    /// <summary>The teacher or one of the family is at the store of the other city.</summary>
    public static void Arrive(World world, Entity person, Journey journey)
    {
        var entity = new Entity(journey.Subject);
        if (!world.TryGet<Promise>(entity, out var promise))
        {
            return; // The deal is over, so they go home again.
        }
        if (journey.Purpose == Purpose.Teach)
        {
            // Another way can be faster than the walk, and then the piece keeps its own story.
            if (!KnowledgeRules.Knows(world, promise.Part.Piece, promise.Taker))
            {
                // The whole piece at once. The other side still knows it too. A person of another people has a name that this city cannot say later.
                var teacher = Culture.Of(world, promise.Giver) == Culture.Of(world, promise.Taker) ? person : default;
                Discovery.Learn(world, promise.Taker, promise.Part.Piece, Way.Lesson, teacher);
            }
            DealRules.Keep(world, entity);
            return;
        }
        world.Remove<Journey>(person);
        world.Remove<Job>(person);
        world.Remove<Resident>(person);
        world.Remove<Owner>(person);
        Ownership.Give(world, person, promise.Taker);
        CityLog.Change(world, promise.Giver, log => log with { Left = log.Left + 1 });
        CityLog.Change(world, promise.Taker, log => log with { Arrived = log.Arrived + 1 });
        Statistics.Add(world, promise.Taker, Statistic.PeopleArrived);
        News.Report(world, NoticeKind.FamilyCame, Severity.Info, world.Get<Position>(person), person.Id, city: promise.Taker);
        if (world.All<Journey>().All(item => item.Component.Subject != entity.Id))
        {
            DealRules.Keep(world, entity);
        }
        else
        {
            world.Set(entity, promise with { Left = 0 });
        }
    }

    // Nobody takes a person from the hands of the player, out of a fight or away from the work with goods in the hands.
    private static bool IsFree(World world, Entity person) => world.Get<Hands>(person) == Hands.Empty && !world.Has<Homes.Basket>(person) && !world.Has<Journey>(person)
        && !world.Has<Controlled>(person) && !world.Has<Duty>(person) && !world.Has<Flight>(person) && world.Get<Needs>(person).Health >= 500;

    private static bool IsAdult(World world, Entity person) => Body.IsAdult(world.Get<Citizen>(person), world.Now);
}
