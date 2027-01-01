using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>Turns a journey into small actions, like the errands of the work.</summary>
internal static class JourneySteps
{
    private const int LongestStage = Calendar.TicksPerDay;

    /// <summary>A slow walk with a load, a detour and a drink, for each cell of the straight line.</summary>
    private const int TicksForEachCell = 25;
    private const int Rest = 50;

    /// <summary>Who goes so far sleeps once on the way.</summary>
    private const int Sleep = Calendar.TicksPerDay / 4;

    /// <summary>So near to a building of the other city, its people show the way.</summary>
    private const int Guided = 24_000;

    /// <summary>With less water than this, a traveller drinks before the way home.</summary>
    private const int Thirsty = 700;

    /// <summary>The cost of 20 cells of grass. So far, somebody who looks leaves the way for water. Nobody else has any for them.</summary>
    private const int Detour = 200;

    /// <summary>The next action, or null when the journey is over.</summary>
    public static Act? Next(World world, Ways ways, Springs springs, Entity person)
    {
        while (world.TryGet<Journey>(person, out var journey))
        {
            // Something went wrong. Who is not on the way home goes there now.
            if (world.Now - journey.Since > MostTicks(world, person, journey))
            {
                if (journey.Stage is Stage.Go or Stage.Wait or Stage.Deliver or Stage.Collect)
                {
                    TurnBack(world, person, journey);
                    continue;
                }
                if (journey.Stage == Stage.Load)
                {
                    world.Remove<Journey>(person);
                    break;
                }
            }
            if (IsForNothing(world, journey))
            {
                GiveUp(world, person, journey);
                continue;
            }
            var act = journey.Stage switch
            {
                Stage.Load => Load(world, ways, person, journey),
                Stage.Go when journey.Purpose == Purpose.Look => Drink(world, ways, springs, person, journey, Detour)
                    ?? Scouts.Next(world, ways, person) ?? Turn(world, person, journey with { Stage = Stage.Return }),
                Stage.Go => Go(world, ways, springs, person, journey),
                Stage.Wait => Wait(world, ways, person, journey),
                Stage.Deliver => Drink(world, ways, springs, person, journey) ?? Deliver(world, ways, person, journey),
                Stage.Collect => journey.Purpose == Purpose.Fetch ? Fetch(world, ways, person, journey) : Collect(world, ways, person, journey),
                _ => Return(world, ways, springs, person, journey),
            };
            if (act != null)
            {
                return act;
            }
        }
        return null;
    }

    // A way of more than half a kilometre can take longer than a day.
    private static long MostTicks(World world, Entity person, Journey journey)
    {
        var city = Ownership.Of(world, person);
        var (home, host) = (Ownership.Middle(world, city), Outlook.Middle(world, city, journey.Host));
        long across = home.X - host.X;
        long down = home.Z - host.Z;
        return Math.Max(LongestStage, (WholeMath.Root((across * across) + (down * down)) / Land.CellSize * TicksForEachCell) + Sleep);
    }

    // The land became free while the messenger stood there, or while the payment went home. Or the own city took its offer back.
    private static bool IsForNothing(World world, Journey journey) =>
        journey.Stage == Stage.Return
            // Far from the place, the messenger knows only what the own city knows.
            ? journey.Answer == Choice.Pay && Grievances.IsSolved(world, journey, true)
            : (journey is { Purpose: Purpose.Propose, Stage: Stage.Go or Stage.Wait } && !(world.TryGet<Deal>(new(journey.Subject), out var deal) && deal.State == DealState.Offered))
                || ((journey.Stage == Stage.Wait && journey.Answer is Choice.None or Choice.Pay) || (journey.Answer == Choice.Pay && journey.Stage == Stage.Collect))
                && Grievances.IsSolved(world, journey);

    // The messenger brings a payment back to our store, and goes home with good news. Accept is no answer to a complaint:
    // here it says that the matter is over.
    private static void GiveUp(World world, Entity person, Journey journey)
    {
        var back = journey.Answer == Choice.Pay ? world.Get<Hands>(person).Holds(journey.Gets.Good) : 0;
        Turn(world, person, journey with
        {
            Stage = back > 0 ? Stage.Deliver : Stage.Return,
            Gives = back > 0 ? new(journey.Gets.Good, back) : Terra.Sim.Diplomacy.Load.None,
            Gets = Terra.Sim.Diplomacy.Load.None,
            Loads = 1,
            Answer = Choice.Accept,
        });
    }

    /// <summary>A visitor touches only the goods of the agreement or of the answer.</summary>
    public static bool MayTouch(World world, Entity person, Act act, int owner) =>
        world.TryGet<Journey>(person, out var journey) && journey.Host == owner && journey.Stage switch
        {
            Stage.Deliver => act.Deed == Deed.Put && act.Good == journey.Gives.Good,
            Stage.Return => NoWays.MayEat(world, person, act),
            Stage.Collect => act.Deed == Deed.Take && act.Good == journey.Gets.Good && act.Amount <= journey.Gets.Amount
                && (!world.TryGet<Gathered>(new(act.Target), out _) || (journey.Purpose == Purpose.Fetch && act.Amount <= HeldFor(world, journey))),
            _ => false,
        };

    /// <summary>What a visitor puts on the ground is for the host. All other people drop the goods of their own city.</summary>
    public static int OwnerOfDrop(World world, Entity person) =>
        world.TryGet<Journey>(person, out var journey) && journey.Stage == Stage.Deliver ? journey.Host : Ownership.Of(world, person);

    /// <summary>The first store of the city that fits, or null.</summary>
    public static Entity? Store(World world, int city, Func<Entity, bool> fits)
    {
        foreach (var (entity, _) in Ownership.All<Stock>(world, city))
        {
            if (Storage.IsStore(world, entity) && fits(entity))
            {
                return entity;
            }
        }
        return null;
    }

    /// <summary>What lies in all the stores of the city.</summary>
    public static int InStores(World world, int city, Good good) =>
        Ownership.All<Stock>(world, city).Where(item => Storage.IsStore(world, item.Entity)).Sum(item => item.Component.Held[good]);

    /// <summary>What lies in the squares of the host for this fetcher.</summary>
    private static int HeldFor(World world, Journey journey) => Squares.Bundles(world, journey.Host).Where(bundle => bundle.Promise == journey.Subject).Sum(bundle => bundle.Held);

    // The goods of a promise lie in a square. A city with no square still has them in a store.
    private static Act? Load(World world, Ways ways, Entity person, Journey journey)
    {
        var city = Ownership.Of(world, person);
        var isPromised = world.Has<Promise>(new(journey.Subject));
        if (journey is { Purpose: Purpose.BringGift, Subject: not 0 } && !isPromised)
        {
            world.Remove<Journey>(person); // The present ended before anybody left.
            return null;
        }
        if ((isPromised ? TakePromised(world, ways, person, city, journey.Subject, journey.Gives) : Take(world, ways, person, city, journey.Gives)) is { } act)
        {
            return act;
        }
        var held = world.Get<Hands>(person).Holds(journey.Gives.Good);
        if (held > 0 || journey.Gives.Amount == 0)
        {
            return Turn(world, person, journey with { Stage = Stage.Go, Gives = journey.Gives with { Amount = held } });
        }
        world.Remove<Journey>(person);
        return null;
    }

    // One store can hold a part of the goods and the next one the rest.
    private static Act? Take(World world, Ways ways, Entity person, int city, Load load)
    {
        // A weak person goes with what the hands can hold, and does not wait at the store for the rest.
        var missing = load.Amount - world.Get<Hands>(person).Holds(load.Good);
        missing = missing > 0 ? Math.Min(missing, Carriers.Room(world, person, load.Good)) : 0;
        return missing > 0 && Store(world, city, store => world.Get<Stock>(store).Held[load.Good] > 0) is { } store
            ? ErrandSteps.GoTo(world, ways, person, store)
                ?? Act.Take(store, load.Good, Math.Min(missing, world.Get<Stock>(store).Held[load.Good]))
            : null;
    }

    private static Act? TakePromised(World world, Ways ways, Entity person, int city, int promise, Load load)
    {
        var missing = Math.Min(load.Amount - world.Get<Hands>(person).Holds(load.Good), Carriers.Room(world, person, load.Good));
        if (missing <= 0)
        {
            return null;
        }
        if (!Squares.Has(world, city))
        {
            return Take(world, ways, person, city, load);
        }
        var held = Squares.Bundles(world, city).Where(bundle => bundle.Promise == promise).Sum(bundle => bundle.Held);
        foreach (var square in Squares.Of(world, city))
        {
            var units = Math.Min(Math.Min(missing, held), world.Get<Stock>(square).Held[load.Good]);
            if (units > 0)
            {
                return ErrandSteps.GoTo(world, ways, person, square) ?? Act.Take(square, load.Good, units);
            }
        }
        // Nobody brought it to the square yet. The city still owes it, so a guest gets it at the store.
        return Take(world, ways, person, city, load);
    }

    // The people of the other square can still be busy with the goods. Who came so far waits a while for them.
    private static Act? Fetch(World world, Ways ways, Entity person, Journey journey)
    {
        var isOpen = world.Has<Promise>(new(journey.Subject));
        if (isOpen && TakePromised(world, ways, person, journey.Host, journey.Subject, journey.Gets) is { } act)
        {
            return act;
        }
        var units = world.Get<Hands>(person).Holds(journey.Gets.Good);
        if (isOpen && units == 0 && world.Now < journey.Until)
        {
            return (Center(world, journey.Host) is { } place ? ErrandSteps.GoTo(world, ways, person, place) : null) ?? Act.Wait(Rest);
        }
        return Turn(world, person, journey with { Stage = Stage.Return, Answer = units > 0 ? Choice.Accept : Choice.Refuse });
    }

    private static Act? Go(World world, Ways ways, Springs springs, Entity person, Journey journey)
    {
        if (Drink(world, ways, springs, person, journey, 2 * Detour, true) is { } drink)
        {
            return drink; // At the own well, before the way.
        }
        if (DayTrip.IsTooLong(world, ways, person, journey))
        {
            return TurnBack(world, person, journey);
        }
        if (ToTheKnownDoor(world, ways, person, journey.Host) is { } way)
        {
            return way;
        }
        if (Center(world, journey.Host) is not { } place)
        {
            return Turn(world, person, journey with { Stage = Stage.Return });
        }
        var hasWords = Journey.ChoicesOf(journey.Purpose).Count > 0;
        var walk = ErrandSteps.GoTo(world, ways, person, place);
        if (walk is { Target: 0 }) // The way is closed.
        {
            return TurnBack(world, person, journey);
        }
        if (walk is null)
        {
            Outcomes.Met(world, Ownership.Of(world, person), journey);
        }

        // The messenger drinks before the talk, because nobody leaves in the middle of it.
        return (hasWords ? Drink(world, ways, springs, person, journey) : null)
            ?? walk
            ?? Turn(world, person, AtTheDoor(world, ways, person, (hasWords ? Messages.AtTheDoor(world, Ownership.Of(world, person), journey) : journey) with { Stage = hasWords ? Stage.Wait : journey.Purpose == Purpose.Fetch ? Stage.Collect : Stage.Deliver }));
    }

    // The guest looks at the sun one time, and knows then when to go.
    private static Journey AtTheDoor(World world, Ways ways, Entity person, Journey journey) => journey with { Until = DayTrip.Leaves(world, ways, person, journey) };

    // Nobody reached the other city. The own people say it at once, because they see the way from home.
    private static Act? TurnBack(World world, Entity person, Journey journey)
    {
        if (journey.Stage == Stage.Go)
        {
            NoWays.Tell(world, NoticeKind.NoWayThere, person, journey);
        }
        return Turn(world, person, journey with { Stage = Stage.Return });
    }

    // The city can have a new store that the messenger never saw. Then the way goes to the last place that the own people
    // know, and somebody there shows the rest.
    private static Act? ToTheKnownDoor(World world, Ways ways, Entity person, int host)
    {
        var city = Ownership.Of(world, person);
        if (Center(world, host) is { } place && (Sights.Of(world, city, place) != View.Unknown || Sights.Of(world, person.Id, place) != View.Unknown))
        {
            return null;
        }
        return Outlook.Door(world, city, host) is { } door && !Reach.Near(world.Get<Position>(person), door.Building.Entrance.Center, Guided)
            ? Scouts.Toward(world, ways, person, door.Building.Entrance.Center)
            : null;
    }

    // The messenger stays at the door all the time. The water of the last drink is enough for it, and the player who
    // comes to answer finds the messenger there.
    private static Act? Wait(World world, Ways ways, Entity person, Journey journey)
    {
        if (journey.Until == 0)
        {
            world.Set(person, journey = AtTheDoor(world, ways, person, journey)); // The guest of an old save.
        }
        if (journey.Answer != Choice.None || world.Now >= journey.Until)
        {
            return Turn(world, person, journey with { Stage = Journey.TakesGoods(journey.Answer) ? Stage.Collect : Stage.Return });
        }
        return (Center(world, journey.Host) is { } place ? ErrandSteps.GoTo(world, ways, person, place) : null) ?? Act.Wait(Rest);
    }

    // A guest can drink at the well of the city, if the walk costs no more than `most`. Without this, carriers who went
    // each day died of thirst.
    internal static Act? Drink(World world, Ways ways, Springs springs, Entity person, Journey journey, int most = int.MaxValue, bool isOwn = false)
    {
        var (at, city) = (Cell.Of(world.Get<Position>(person)), Ownership.Of(world, person));
        if (!world.TryGet<Needs>(person, out var needs) || needs.Water >= Thirsty || (isOwn ? springs.Nearest(world, at, city) : springs.Nearest(world, at, journey.Host, city)) is not { } water
            || water.Cost > most)
        {
            return null;
        }
        return water.Well != default ? ErrandSteps.GoTo(world, ways, person, water.Well) ?? new Act(Deed.Drink, water.Well.Id)
            : at != water.At ? Act.WalkTo(water.At.Center)
            : new Act(Deed.Drink);
    }

    private static Act? Deliver(World world, Ways ways, Entity person, Journey journey)
    {
        var isOwed = journey.Gives.Amount == 0;
        var isGone = journey.Purpose == Purpose.Trade && isOwed && !world.Has<Agreement>(new(journey.Subject));
        if (isGone || (isOwed && InStores(world, journey.Host, journey.Gets.Good) < journey.Gets.Amount))
        {
            return Turn(world, person, journey with { Stage = Stage.Return, Answer = Choice.Refuse });
        }
        if (isOwed || world.Get<Hands>(person).Holds(journey.Gives.Good) == 0)
        {
            Outcomes.Delivered(world, Ownership.Of(world, person), journey, person);
            // Whoever came to live here has no way back.
            return !world.Has<Journey>(person) ? null : Turn(world, person, journey with { Stage = journey.Gets.Amount > 0 ? Stage.Collect : Stage.Return, Answer = Choice.Accept });
        }
        // A gift has no price, so a full store cannot refuse it. It lies beside the store, and the people there bring it in.
        if (journey.Gets.Amount == 0 && Store(world, journey.Host, store => Storage.Space(world, store, journey.Gives.Good) >= journey.Gives.Amount) == null
            && Center(world, journey.Host) is { } place)
        {
            return ErrandSteps.GoTo(world, ways, person, place) ?? Act.Put(default, journey.Gives.Good, journey.Gives.Amount);
        }
        // Nobody gives goods away when the other side has nothing for the exchange.
        var isFair = journey.Gets.Amount == 0 || InStores(world, journey.Host, journey.Gets.Good) >= journey.Gets.Amount;
        return isFair && Store(world, journey.Host, store => Storage.Space(world, store, journey.Gives.Good) >= journey.Gives.Amount) is { } store
            ? ErrandSteps.GoTo(world, ways, person, store) ?? Act.Put(store, journey.Gives.Good, journey.Gives.Amount)
            : Turn(world, person, journey with { Stage = Stage.Return, Answer = Choice.Refuse });
    }

    private static Act? Collect(World world, Ways ways, Entity person, Journey journey) =>
        Take(world, ways, person, journey.Host, journey.Gets) ?? Turn(world, person, journey with { Stage = Stage.Return });

    // The city hears the answer only now. The usual work puts the goods away.
    private static Act? Return(World world, Ways ways, Springs springs, Entity person, Journey journey)
    {
        var city = Ownership.Of(world, person);
        if (Center(world, city) is { } home && ErrandSteps.GoTo(world, ways, person, home) is { } walk)
        {
            if (walk.Target == 0)
            {
                return NoWays.Stay(world, ways, springs, person, journey);
            }
            // Nobody turns back in the middle of the way: the own water is nearer then, or the last drink is enough.
            var toHome = ways.Distance(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, home)) / 2;
            return Drink(world, ways, springs, person, journey, NoWays.HasWater(world, ways, person, home) ? Math.Min(toHome, 2 * Detour) : toHome) ?? walk;
        }
        Money.Wages.Trip(world, person);
        world.Remove<Journey>(person);
        world.Remove<Lookout>(person);
        NoWays.Forget(world, city, journey);
        Outcomes.Home(world, city, person, journey);
        return null;
    }

    private static Act? Turn(World world, Entity person, Journey next)
    {
        world.Set(person, next with { Since = world.Now });
        if (Center(world, next.Host) is { } store && Reach.At(world, world.Get<Position>(person), store))
        {
            StoreNews.Note(world, person, next.Host);
        }
        return null;
    }

    /// <summary>Where a visitor goes: to the first square, then to the first store, or to any building.</summary>
    internal static Entity? Center(World world, int city)
    {
        foreach (var square in Squares.Of(world, city))
        {
            return square;
        }
        if (Store(world, city, _ => true) is { } store)
        {
            return store;
        }
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (!building.Kind.Open)
            {
                return entity;
            }
        }
        return null;
    }
}
