using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Pastimes;

/// <summary>
/// What people do when nothing needs them: they go to the market, pray, meet neighbors or play. Between the work and the
/// bed, everybody goes out once, and then the family sits at its fire.
/// </summary>
internal sealed class PastimePlan(World world, Ways ways, TreeMap trees)
{
    /// <summary>The ticks between two looks for work during a visit.</summary>
    public const int LookForWork = 40;

    // A visit that begins later than this in the evening would end in the night.
    // The last people go home about half through the night, so that the player does not look at an empty town for long.
    private const int LastOuting = Clock.NightStart + (Calendar.TicksPerDay / 10);
    private const int LastArrival = Clock.NightStart + (Calendar.TicksPerDay * 3 / 20);
    private const int FirstBed = Clock.NightStart + (Calendar.TicksPerDay * 3 / 25);
    private const int BedStep = Calendar.TicksPerDay / 100;

    // The day ends a little earlier for a new walk, so that nobody turns around at the door of the market.
    private const int LastWalk = Clock.NightStart - 200;

    // Sleep has a reserve of so much: with less, a person goes to bed at once.
    private const int Awake = 360;
    private const int Warm = 500;
    private const int Healthy = 700;

    /// <summary>A place where a person was in this time can wait for another evening.</summary>
    private const int Again = Calendar.TicksPerDay * 3 / 4;
    private const int Wish = 12;

    private const int FriendWeight = 3;
    private const int Neighborhood = 70_000;
    private const int Playground = 30_000;
    private const int ChatTicks = 90;
    private const int SitTicks = 80;

    private readonly Meetings _meetings = new(world, ways, trees);
    private readonly StageFeast _feast = new(world, ways);
    private readonly Dictionary<(int City, Role Role), List<(Entity Entity, Building Building)>> _places = [];

    /// <summary>Goes on with the visit of this person. It is false when there is none, or when it is over.</summary>
    public bool GoOn(Entity person)
    {
        if (!world.TryGet<Visit>(person, out var visit))
        {
            return false;
        }
        // Somebody ate or helped on the way, and now the night is there.
        var isLate = visit.Deed == Deed.Browse && Clock.TimeOfDay(world.Now) > LastArrival + BedStep;
        var isCold = !isLate && WinterWalk.IsOver(world, ways, person, visit);
        if (isLate || isCold)
        {
            // The walk to the place ends here too. Else the person turns around only at the door.
            world.Remove<Doing>(person);
        }
        else if (world.Has<Doing>(person) || (Step(person, visit) is { } act && ActionRules.Start(world, person, act) == Refusal.None))
        {
            return true;
        }
        world.Remove<Visit>(person);
        if (visit.ByOrder && Visits.Open(world, person, new(visit.At)) is not null)
        {
            // A building that is gone gets its reason from the chain. Who looked around there once did the visit.
            Orders.Chains.Miss(world, person, visit.Rounds < Visits.OrderedRounds ? Refusal.None : isLate ? Refusal.TooLate : isCold ? Refusal.TooCold : Refusal.NoWayThere);
        }
        return false;
    }

    /// <summary>Begins or goes on with something for a free person at day. It is false for a moment of rest.</summary>
    public bool Day(Entity person, Citizen citizen) => GoOn(person) || Begin(person, () => ByDay(person, citizen));

    /// <summary>The same between the work and the bed. It is false when it is time for bed.</summary>
    public bool Evening(Entity person, Citizen citizen) => GoOn(person) || Begin(person, () => AfterWork(person, citizen));

    /// <summary>Goes to the feast of the new stage, also in the time of work. It is false when there is none for this person.</summary>
    public bool Feast(Entity person, Citizen citizen) =>
        _feast.Calls(person) && ((world.TryGet<Visit>(person, out var visit) && visit.Deed == Deed.Celebrate && GoOn(person)) || Begin(person, () => _feast.Join(person, citizen)));

    /// <summary>This person puts down the tool and the load, because there is a place at the feast. Who cannot come goes on with the work.</summary>
    public bool IsCalled(Entity person, Citizen citizen) => _feast.Calls(person) && IsWell(person) && _feast.Join(person, citizen, StageFeast.EmptyingHands) is not null;

    private bool IsWell(Entity person) =>
        world.TryGet<Needs>(person, out var needs) && needs is { Health: >= Healthy, Sleep: >= Awake, Warmth: >= Warm };

    private bool Begin(Entity person, Func<Visit?> choose)
    {
        // A person with something in the hands has no hand free for a friend.
        if (!IsWell(person) || world.Get<Hands>(person) is not { Load: Good.None, Tool: Good.None } || choose() is not { } visit)
        {
            return false;
        }
        world.Set(person, visit);
        return GoOn(person);
    }

    private Visit? ByDay(Entity person, Citizen citizen)
    {
        var age = Body.Age(citizen, world.Now);
        // Now and then people only stand and look. A crowd that always hurries is not calm.
        if (age < NeedSystem.InfantAge || Clock.TimeOfDay(world.Now) >= LastWalk || world.Random.Next(4) == 0)
        {
            return null;
        }
        var from = HomeOf(person)?.Entrance ?? Cell.Of(world.Get<Position>(person));
        if (age < Body.AdultAge)
        {
            return _meetings.Join(person, Deed.Play, from.Center, Playground, from, 2 + world.Random.Next(3));
        }
        List<(Pastime? Pastime, Entity Place, int Weight)> choices = [(null, default, FriendWeight)];
        foreach (var pastime in PastimeKinds.Of(Culture.OfThing(world, person)))
        {
            if (Best(person, pastime, from, place => WinterWalk.HasTime(world, ways, person, world.Get<Building>(place).Entrance)) is { } place)
            {
                choices.Add((pastime, place, pastime.Weight + (Misses(person, pastime) ? Wish : 0)));
            }
        }
        var pick = world.Random.Next(choices.Sum(choice => choice.Weight));
        var chosen = choices.First(choice => (pick -= choice.Weight) < 0);
        return chosen.Pastime is { } inside && Visits.GuestsOf(world, chosen.Place) is not null
            ? Enter(person, inside, chosen.Place, 2 + world.Random.Next(3))
            : Meet(person, chosen.Pastime == null ? Friend(person) ?? from : world.Get<Building>(chosen.Place).Entrance);
    }

    private Visit? AfterWork(Entity person, Citizen citizen)
    {
        // The whole city comes, also the children. It happens once in a game or twice, so the market can wait.
        if (_feast.Join(person, citizen) is { } joined)
        {
            return joined;
        }
        var (hour, isWinter) = (Clock.TimeOfDay(world.Now), Clock.IsWinter(world.Now));
        var home = HomeOf(person);
        if (hour < LastOuting && !isWinter && Body.IsAdult(citizen, world.Now) && !Suppers.Tends(world, person))
        {
            Visit? best = null;
            var oldest = long.MaxValue;
            foreach (var pastime in PastimeKinds.Of(Culture.OfThing(world, person)))
            {
                if (pastime.Cause is not { } cause)
                {
                    continue;
                }
                var last = IsFeast(person, pastime) ? -2 : Joys.Of(world, person, cause)?.At ?? -1;
                if (last < oldest && (last == -2 || Misses(person, pastime))
                    && Best(person, pastime, home?.Entrance ?? Cell.Of(world.Get<Position>(person)), place => hour + Walk(person, citizen, place) < LastArrival) is { } place
                    && Enter(person, pastime, place, 1) is { } visit)
                {
                    (best, oldest) = (visit, last);
                }
            }
            if (best != null)
            {
                return best;
            }
        }
        var rounds = (FirstBed + (person.Id % 5 * BedStep) - hour) / SitTicks;
        if (rounds <= 0 && world.TryGet<Needs>(person, out var needs) && Suppers.Waits(world, person, needs))
        {
            // The pot is late today, so this person sits there a little longer.
            rounds = 1;
        }
        return home != null && hour >= Clock.NightStart && rounds > 0 && (!isWinter || Hearth.HasFuel(world, new(world.Get<Resident>(person).Home)))
            ? new(Deed.Rest, world.Get<Resident>(person).Home, 0, rounds)
            : null;
    }

    private Act? Step(Entity person, Visit visit)
    {
        if (visit.Deed == Deed.Celebrate)
        {
            return _feast.Step(person, visit);
        }
        var at = world.Get<Position>(person);
        if (visit.Spot is { } middle)
        {
            var place = Meetings.Place(visit);
            return !_meetings.IsOpen(visit) ? null
                : !(visit.Deed == Deed.Play ? Game.IsOnField(at, middle) : Reach.Near(at, place, 100))
                    ? ways.CanReach(world, Cell.Of(at), Cell.Of(place)) ? Act.WalkTo(place) : null
                : visit.Deed == Deed.Play ? Act.Meet(Deed.Play, middle, Game.Ticks)
                : Act.Meet(Deed.Talk, middle, ChatTicks);
        }
        var building = new Entity(visit.At);
        if (visit.Deed == Deed.Rest)
        {
            return !Storage.IsReady(world, building) ? null
                : NeedSteps.GoIn(world, ways, person, building) ?? NeedSteps.Kindle(world, building) ?? Act.Visit(Deed.Rest, building, SitTicks);
        }
        return Visits.Open(world, person, building)?.Deed != visit.Deed ? null
            // Only an order finds somebody with a load or a tool. Nobody prays with a log in the arms.
            : ErrandSteps.EmptyHands(world, ways, person)
            ?? ErrandSteps.GoTo(world, ways, person, building)
            ?? Act.Visit(visit.Deed, building, 100 + world.Random.Next(80));
    }

    private Visit? Enter(Entity person, Pastime pastime, Entity place, int rounds) =>
        Visits.Place(world, person, place) is { } number ? new(pastime.Deed, place.Id, number, rounds) : null;

    private Visit? Meet(Entity person, Cell door) =>
        _meetings.Join(person, Deed.Talk, door.Center, Neighborhood, door, 2 + world.Random.Next(3));

    // The ticks from here to the door. The work can be much farther from the market than the home.
    private long Walk(Entity person, Citizen citizen, Entity place) =>
        (long)ways.Distance(world, Cell.Of(world.Get<Position>(person)), world.Get<Building>(place).Entrance) * Land.CellSize / CostMap.Flat
            / Body.Pace(citizen, world.Get<Hands>(person), world.Now);

    // The market of a feast calls also who was there yesterday.
    private bool IsFeast(Entity person, Pastime pastime) => pastime.Cause == Moods.MoodCause.Market && Money.CityFeast.Calls(world, person);

    private bool Misses(Entity person, Pastime pastime) =>
        pastime.Cause is { } cause && !(Joys.Of(world, person, cause) is { } joy && world.Now - joy.At < Again);

    // The open one that gives the most joy after its real walk, and of two equal ones the nearer one. So a new temple fills up
    // also when the old shrine is nearer, but nobody walks around a river for less. Each kind of place has only few buildings.
    // The straight line only leaves out what is much too far.
    private Entity? Best(Entity person, Pastime pastime, Cell from, Func<Entity, bool> isInTime)
    {
        Entity? best = null;
        var (most, nearest) = (-1, (long.MaxValue, long.MaxValue));
        foreach (var (entity, building) in Places(Ownership.Of(world, person), pastime.At))
        {
            long dx = building.Middle.X - from.Center.X;
            long dz = building.Middle.Z - from.Center.Z;
            var apart = WholeMath.Root((dx * dx) + (dz * dz));
            if (apart >= (long)Joys.Farthest * 1_000 || !ways.CanReach(world, from, building.Entrance))
            {
                continue;
            }
            // Without a home, the walk is 0, and only the straight line says which one is nearer.
            var walk = PastimeRules.Metres(world, ways, person, entity);
            var joy = building.Kind.Guests is { } guests ? guests.Joy * Joys.Share(walk) : 0;
            var near = ((long)walk, apart);
            if (walk <= Joys.Farthest && (joy > most || (joy == most && near.CompareTo(nearest) < 0))
                && (building.Kind.Guests is null || Visits.Free(world, entity) > 0) && isInTime(entity))
            {
                (best, most, nearest) = (entity, joy, near);
            }
        }
        return best;
    }

    private List<(Entity Entity, Building Building)> Places(int city, Role role)
    {
        if (!_places.TryGetValue((city, role), out var places))
        {
            _places[(city, role)] = places = [];
            foreach (var (entity, building) in Ownership.All<Building>(world, city))
            {
                if (building.Role == role && Storage.IsReady(world, entity))
                {
                    places.Add((entity, building));
                }
            }
        }
        return places;
    }

    // Somebody of the own city who lives near. They meet at the door of the friend.
    private Cell? Friend(Entity person)
    {
        var people = Ownership.All<Resident>(world, Ownership.Of(world, person));
        if (people.Count == 0)
        {
            return null;
        }
        var (_, resident) = people[world.Random.Next(people.Count)];
        return world.TryGet<Building>(new(resident.Home), out var home) && Reach.Near(home.Middle, world.Get<Position>(person), Neighborhood)
            ? home.Entrance
            : null;
    }

    private Building? HomeOf(Entity person) =>
        world.TryGet<Resident>(person, out var resident) && world.TryGet<Building>(new(resident.Home), out var home) ? home : null;
}
