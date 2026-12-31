using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Buildings;

/// <summary>From an empty site to a ready building.</summary>
public static class Construction
{
    public const int MostBuilders = 4;

    /// <summary>Puts a building in the world. The caller checks the place first.</summary>
    internal static Entity Found(World world, Building building, bool ready, int city = Ownership.FirstCity)
    {
        var entity = world.Create();
        world.Set(entity, building);
        world.Set(entity, building.Middle);
        Ownership.Give(world, entity, city);
        Crossings.TakeRoads(world, building);
        Fells.Clear(world, building);
        if (ready)
        {
            Open(world, entity);
        }
        else
        {
            world.Set(entity, new Site(world.Now));
            world.Set(entity, Stock.Empty);
            MarkTrees(world, entity, cell => Transport.Yard.Clears(building, cell));
        }
        return entity;
    }

    /// <summary>The trees on these cells must fall before the work starts.</summary>
    internal static void MarkTrees(World world, Entity site, Func<Cell, bool> covers)
    {
        foreach (var (tree, _) in world.All<Tree>())
        {
            if (covers(Cell.Of(world.Get<Position>(tree))))
            {
                world.Set(tree, new Felling(site.Id));
            }
        }
    }

    /// <summary>No tree stands on the site or on its field. Until then, people can walk over the site.</summary>
    public static bool IsClear(World world, Entity site)
    {
        foreach (var (_, felling) in world.All<Felling>())
        {
            if (felling.Site == site.Id)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>From 0 to 1000. The screen picks the stage of the model with it.</summary>
    public static int Progress(World world, Entity site) =>
        world.Has<Site>(site) ? (int)(Done(world, site) * 1000L / LandGifts.WorkToBuild(world, world.Get<Building>(site))) : 1000;

    /// <summary>The parts of a whole work in <see cref="Share"/>.</summary>
    public const int Whole = 1_000_000;

    /// <summary>From 0 to <see cref="Whole"/>, in very small steps. The people on a bridge walk with it.</summary>
    public static int Share(World world, Entity site) =>
        world.Has<Site>(site) ? (int)(Done(world, site) * (long)Whole / LandGifts.WorkToBuild(world, world.Get<Building>(site))) : Whole;

    /// <summary>The goods that still lie on the site. The work has already put the others into the building.</summary>
    public static int Left(World world, Entity site, Good good)
    {
        var building = world.Get<Building>(site);
        var (kind, work) = (building.Kind, LandGifts.WorkToBuild(world, building));

        // People first take a thing, and then work with it. So nothing lies there at the end.
        var used = (int)((((long)kind.Cost[good] * Done(world, site)) + work - 1) / work);
        return Math.Max(0, world.Get<Stock>(site).Held[good] - used);
    }

    /// <summary>The work that the goods on the site allow. The walls cannot grow before their logs are here.</summary>
    public static int Allowed(World world, Entity site)
    {
        var building = world.Get<Building>(site);
        var (kind, work) = (building.Kind, LandGifts.WorkToBuild(world, building));
        return kind.Cost.Total == 0 ? work : (int)((long)work * world.Get<Stock>(site).Held.Total / kind.Cost.Total);
    }

    public static bool CanBuild(World world, Entity site) =>
        world.Has<Site>(site) && Done(world, site) < Allowed(world, site) && IsClear(world, site);

    /// <summary>The work that people can do now, with the goods that lie on the site.</summary>
    internal static int WorkNow(World world, Entity site) => Math.Max(0, Allowed(world, site) - Done(world, site));

    /// <summary>This builder adds work. The last work makes the building ready, and its goods are now part of it.</summary>
    internal static void Build(World world, Entity site, int work, Entity builder = default)
    {
        var done = Math.Min(Done(world, site) + work, Allowed(world, site));
        world.Set(site, new WorkDone(done));
        if (done < LandGifts.WorkToBuild(world, world.Get<Building>(site)))
        {
            return;
        }
        var held = world.Get<Stock>(site).Held;
        world.Remove<Site>(site);
        world.Remove<WorkDone>(site);
        world.Remove<Stock>(site);
        world.Remove<FirstSite>(site);
        world.Remove<Ordered>(site);
        world.Remove<Money.OwnPay>(site);
        world.Remove<Money.PaidGoods>(site);
        if (world.Get<Building>(site).Kind is { Open: true, Deck: null })
        {
            // A city has hundreds of cells of roads. Nobody asks what one of them cost.
            world.Remove<Costs.SiteWork>(site);
        }
        Open(world, site);
        GiveBack(world, site, held);
        // The builders make the arms too, from what is left of the wood and the stone.
        if (world.Get<Building>(site).Kind.Drill is { } drill)
        {
            world.Set(site, Storage.NewRack(world, Ownership.Of(world, site), drill));
        }
        CityHistory.Built(world, Ownership.Of(world, site), world.Get<Building>(site));
        Count(world, site, held, builder);

        // Else the builders of a mill would all be millers.
        Crews.Finish(world, site);
        Farming.FarmChange.Open(world, site);
        Homes.MovesTo.Open(world, site);
    }

    // A road, a canal and a bridge grow cell by cell, so nobody counts them.
    private static void Count(World world, Entity ready, Amounts held, Entity builder)
    {
        var (building, city) = (world.Get<Building>(ready), Ownership.Of(world, ready));
        if (building.Kind.Open)
        {
            return;
        }
        // The site of an old save can have more than the building costs now, or other goods.
        var laid = GoodKinds.All.Aggregate(Amounts.Empty, (all, good) => all.With(good, Math.Min(held[good], building.Kind.Cost[good])));
        Statistics.Write(world, city, Statistic.StonesLaid, StatisticKinds.StonesIn(laid));
        Statistics.Write(world, city, Statistic.BuildingsFinished);
        Discovery.Count(world, city, Way.Practice, builder, Statistic.StonesLaid, Statistic.BuildingsFinished);
    }

    // The goods lie where the builders put them. The site of an old save can have more than the building costs now.
    private static void GiveBack(World world, Entity ready, Amounts held)
    {
        var building = world.Get<Building>(ready);
        foreach (var good in GoodKinds.All)
        {
            var amount = building.Kind.GivesBack[good] + Math.Max(0, held[good] - building.Kind.Cost[good]);
            if (amount == 0)
            {
                continue;
            }
            Piles.Drop(world, Crossings.StackOf(world, building).Center, good, amount, Ownership.Of(world, ready));
            GoodsLog.Make(world, Ownership.Of(world, ready), good, amount);
        }
    }

    /// <summary>Takes a site away. The goods that came stay on the ground. A demolition stops.</summary>
    internal static Refusal Cancel(World world, Entity site)
    {
        if (world.Has<Demolition>(site))
        {
            if (Farming.FarmChange.IsReplaced(world, site))
            {
                return Refusal.NotReady;
            }
            Demolishing.Stop(world, site);
            return Refusal.None;
        }
        if (world.Has<Homes.HomeChange>(site))
        {
            world.Remove<Homes.HomeChange>(site);
            return Refusal.None;
        }
        if (!world.Has<Site>(site))
        {
            return Refusal.Gone;
        }
        var entrance = world.Get<Building>(site).Entrance.Center;
        var held = world.Get<Stock>(site).Held;
        foreach (var good in GoodKinds.All)
        {
            if (held[good] > 0)
            {
                var pile = Piles.Drop(world, entrance, good, held[good], Ownership.Of(world, site));
                Money.LoadPasts.SetDown(world, pile, held[good], Ownership.Of(world, site));
                GoodsLog.Make(world, Ownership.Of(world, site), good, held[good]);
            }
        }
        if (world.TryGet<Farming.Field>(site, out var field))
        {
            field.Clear(world);
        }
        foreach (var (tree, felling) in world.All<Felling>())
        {
            if (felling.Site == site.Id)
            {
                world.Remove<Felling>(tree);
            }
        }
        world.Destroy(site);
        return Refusal.None;
    }

    private static int Done(World world, Entity site) => world.TryGet<WorkDone>(site, out var work) ? work.Amount : 0;

    private static void Open(World world, Entity building)
    {
        if (!world.Get<Building>(building).Kind.Open)
        {
            world.Set(building, Stock.Empty);
        }
    }
}
