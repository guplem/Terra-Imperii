using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Orders;

namespace Terra.Sim.Buildings;

/// <summary>From a ready building to free ground, or to the site of the next building.</summary>
public static class Demolishing
{
    /// <summary>From 0 to 1000.</summary>
    public static int Progress(World world, Entity building) =>
        world.Has<Demolition>(building) ? (int)(Done(world, building) * 1000L / Work(world, building)) : 0;

    /// <summary>
    /// The new building in the place of the old one. The entrance stays, so that the roads still fit.
    /// </summary>
    public static Building Successor(World world, Building old, Design design, int city = Ownership.FirstCity)
    {
        var next = Culture.Plan(world, design, 0, 0, old.Turn, city);
        return next with { Column = old.Entrance.C - next.Entrance.C, Row = old.Entrance.R - next.Entrance.R };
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

        // A farm needs a field, and a way such as a road has no door: the player places them by hand.
        if (next.Role == Role.Farm || BuildingKinds.IsOpen(design.Type) || building.Kind.Open || (building.Type, building.Builders) == (next.Type, next.Builders))
        {
            return Refusal.WrongPlace;
        }
        return Placement.Check(world, next, city, old);
    }

    internal static Refusal Start(World world, Entity entity, Building? next)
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
        world.Set(entity, new Demolition(world.Now, next));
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
        Finish(world, entity);
        return true;
    }

    private static void Finish(World world, Entity entity)
    {
        var building = world.Get<Building>(entity);
        var city = Ownership.Of(world, entity);
        var next = world.Get<Demolition>(entity).Next;
        var held = world.TryGet<Stock>(entity, out var stock) ? stock.Held : Amounts.Empty;
        if (world.TryGet<Field>(entity, out var field))
        {
            field.Clear(world);
        }
        var age = Borders.Territory.Age(world, entity);
        world.Destroy(entity);
        foreach (var good in GoodKinds.All)
        {
            var amount = held[good] + (building.Kind.Cost[good] / 2);
            if (amount > 0)
            {
                Piles.Drop(world, building.Entrance.Center, good, amount, city);
                GoodsLog.Make(world, city, good, building.Kind.Cost[good] / 2);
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
            world.Set(Construction.Found(world, next, false, city), new Borders.Heir(age));
        }
        else if (city == Ownership.FirstCity)
        {
            world.Set(world.Create(), new RefusedOrder(world.Now, new Replace(entity.Id, next.Type, next.Builders), refusal));
        }
    }

    private static int Work(World world, Entity entity)
    {
        var kind = world.Get<Building>(entity).Kind;
        return (int)((long)kind.Work * kind.Down / 1000);
    }

    private static int Done(World world, Entity entity) => world.TryGet<WorkDone>(entity, out var work) ? work.Amount : 0;
}
