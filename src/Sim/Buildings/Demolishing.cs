using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Buildings;

/// <summary>From a ready building to free ground, or to the site of the next building.</summary>
public static class Demolishing
{
    /// <summary>From 0 to 1000.</summary>
    public static int Progress(World world, Entity building) =>
        world.Has<Demolition>(building) ? (int)(Done(world, building) * 1000L / Work(world, building)) : 0;

    /// <summary>From 0 to <see cref="Construction.Whole"/>, in very small steps.</summary>
    public static int Share(World world, Entity building) =>
        world.Has<Demolition>(building) ? (int)(Done(world, building) * (long)Construction.Whole / Work(world, building)) : 0;

    /// <summary>
    /// The new building in the place of the old one. The entrance stays, so that the roads still fit.
    /// </summary>
    public static Building Successor(World world, Building old, Design design, int city = Ownership.FirstCity)
    {
        var next = Culture.Plan(world, design, 0, 0, old.Turn, city);
        return next.Role == Role.Farm ? FarmChange.PlaceFor(world, Standing(world, old), InPlaceOf(world, old, next, city), city) : InPlaceOf(world, old, next, city);
    }

    private static Entity Standing(World world, Building building) => world.All<Building>().FirstOrDefault(item => item.Component == building).Entity;

    private static Building InPlaceOf(World world, Building old, Building next, int city)
    {
        if (old.Slant != null)
        {
            var place = OnTheFront(old, next);
            var lean = ((old.Degrees + 45) % 90) - 45;
            return Math.Abs(lean) > Leaning.Most || Fits(world, old, place, city) ? place : OnTheGrid(old, next, old.Degrees - lean);
        }
        return next with { Column = old.Entrance.C - next.Entrance.C, Row = old.Entrance.R - next.Entrance.R };
    }

    private static bool Fits(World world, Building old, Building place, int city) =>
        Standing(world, old) is var home && home != default && Placement.Check(world, place, city, home) == Refusal.None;

    // A small lean looks good, but it is no reason to lose the better house. The grid has room for that one.
    private static Building OnTheGrid(Building old, Building next, int degrees)
    {
        var before = old.StandAt(old.Middle, (degrees + 360) % 360);
        next = next with { Turn = before.Turn };
        return next with { Column = before.Entrance.C - next.Entrance.C, Row = before.Entrance.R - next.Entrance.R };
    }

    // The front stays on its line. A small shift along it often keeps the entrance too.
    private static Building OnTheFront(Building old, Building next)
    {
        const int step = 250;
        var ahead = old.Walls.HalfDeep - (next.Kind.Depth * Land.CellSize / 2);
        for (var i = 0; i < 9; i++)
        {
            var place = next.StandAt(old.Walls.Out((i + 1) / 2 * step * (i % 2 == 0 ? 1 : -1), ahead), old.Degrees);
            if (place.Entrance == old.Entrance)
            {
                return place;
            }
        }
        return next.StandAt(old.Walls.Out(0, ahead), old.Degrees);
    }

    /// <summary>Says if this building fits in the place of the old one.</summary>
    public static Refusal CheckReplace(World world, Entity old, Design design)
    {
        if (!world.TryGet<Building>(old, out var building))
        {
            return Refusal.Gone;
        }
        var city = Ownership.Of(world, old);
        var next = Successor(world, building, design, city);

        // A way such as a road has no door, so the player places it by hand.
        if (BuildingKinds.IsOpen(design.Type) || building.Kind.Open || (building.Type, building.Builders) == (next.Type, next.Builders))
        {
            return Refusal.WrongPlace;
        }
        if (world.Has<Homes.HomeChange>(old))
        {
            return Refusal.NotReady;
        }
        // A farm needs a field, and only another farm has one.
        return next.Role == Role.Farm ? FarmChange.Check(world, old, next, city) : Placement.Check(world, next, city, old);
    }

    /// <summary>The order of the player: the old building goes, and the new one comes. The caller checks it first.</summary>
    internal static Refusal Replace(World world, Homes.HomeChanges homes, Entity old, Design design)
    {
        var city = Ownership.Of(world, old);
        var next = Successor(world, world.Get<Building>(old), design, city);
        if (next.Kind.Home is not null && world.Get<Building>(old).Kind.Home is not null)
        {
            return homes.Begin(world, old, next);
        }
        if (next.Role != Role.Farm)
        {
            return Start(world, old, next);
        }
        FarmChange.Begin(world, old, next, city);
        return Refusal.None;
    }

    /// <summary>People begin to take the building down.</summary>
    /// <param name="world">The world.</param>
    /// <param name="entity">The building.</param>
    /// <param name="next">The building that comes in its place, or null.</param>
    /// <param name="since">The tick of the order, when it is older than now.</param>
    internal static Refusal Start(World world, Entity entity, Building? next, long? since = null)
    {
        if (!world.Has<Building>(entity))
        {
            return Refusal.Gone;
        }
        if (world.Has<Site>(entity) || world.Has<Demolition>(entity))
        {
            return Refusal.NotReady;
        }
        if (Crossings.PartsTheCity(world, entity))
        {
            return Refusal.OnlyWayOver;
        }
        world.Remove<WorkDone>(entity);
        world.Remove<Homes.HomeChange>(entity);

        // The work in the building is over. To take it down is another work.
        Crews.Release(world, entity);
        world.Set(entity, new Demolition(since ?? world.Now, next));
        return Refusal.None;
    }

    /// <summary>The building goes away, and nothing comes in its place.</summary>
    internal static void Clear(World world, Entity entity)
    {
        if (world.Has<Site>(entity))
        {
            Construction.Cancel(world, entity);
        }
        else if (world.TryGet<Demolition>(entity, out var demolition))
        {
            world.Set(entity, demolition with { Next = null });
        }
        else
        {
            Start(world, entity, null);
        }
    }

    /// <summary>The building opens again.</summary>
    internal static void Stop(World world, Entity entity)
    {
        Crews.Release(world, entity);
        world.Remove<Demolition>(entity);
        world.Remove<WorkDone>(entity);
        world.Remove<Barred>(entity);
    }

    /// <summary>Adds work. It is true when the building is gone.</summary>
    internal static bool Work(World world, Entity entity, int work)
    {
        if (!Crossings.Closes(world, entity))
        {
            return false;
        }
        var done = Done(world, entity) + work;
        if (done < Work(world, entity))
        {
            world.Set(entity, new WorkDone(done));
            return false;
        }
        // Something can lie on the ground of the new house by now. The family keeps the home that it has.
        if (Homes.HomeChanges.ComesBack(world, entity))
        {
            return false;
        }
        Finish(world, entity);
        return true;
    }

    private static void Finish(World world, Entity entity)
    {
        var building = world.Get<Building>(entity);
        var city = Ownership.Of(world, entity);
        var (since, next) = world.Get<Demolition>(entity);
        var held = world.TryGet<Stock>(entity, out var stock) ? stock.Held : Amounts.Empty;
        var farm = FarmChange.After(world, entity);
        FarmChange.Leave(world, entity);
        if (world.TryGet<Field>(entity, out var field))
        {
            field.Clear(world);
        }
        var age = Borders.Territory.Age(world, entity);
        var people = world.All<Job>().Where(item => item.Component.Workplace == entity.Id).ToArray();
        Crews.Finish(world, entity);
        var sale = Money.Shops.Sale(world, entity);
        var paid = GoodKinds.All.ToDictionary(good => good, good => Money.LoadPasts.PaidOf(world, entity, good, held[good]));
        world.Destroy(entity);
        if (farm is { } larger && !world.Has<Site>(larger))
        {
            FarmChange.Widen(world, larger);
        }
        foreach (var good in GoodKinds.All)
        {
            var amount = held[good] + building.Kind.Rest(good);
            if (amount > 0)
            {
                var pile = Piles.Drop(world, building.Entrance.Center, good, amount, city);
                Money.LoadPasts.SetDown(world, pile, held[good], city, paid[good]);
                GoodsLog.Make(world, city, good, building.Kind.Rest(good));
            }
        }
        // The town can change during the work, so the place needs a new check.
        if (next == null)
        {
            return;
        }
        var refusal = Placement.Check(world, next, city);
        if (refusal == Refusal.None)
        {
            var site = Construction.Found(world, next, false, city);
            world.Set(site, new Borders.Heir(age));
            world.Set(site, new Ordered(since));
            Crews.Hand(world, people, site);
            Homes.Moves.Hand(world, entity, site);
            Money.Shops.Hand(world, sale, site);
        }
        else if (city == Ownership.FirstCity)
        {
            world.Set(world.Create(), new RefusedOrder(world.Now, new Replace(entity.Id, next.Type, next.Builders), refusal));
        }
    }

    /// <summary>The work until the building is gone.</summary>
    public static int Left(World world, Entity entity) => Math.Max(0, Work(world, entity) - Done(world, entity));

    private static int Work(World world, Entity entity)
    {
        var kind = world.Get<Building>(entity).Kind;
        return (int)((long)kind.Work * kind.Down / 1000);
    }

    private static int Done(World world, Entity entity) => world.TryGet<WorkDone>(entity, out var work) ? work.Amount : 0;
}
