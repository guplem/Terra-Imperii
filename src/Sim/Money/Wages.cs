using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>
/// Counts what a person did for a pay by the thing. The rules call it at the moment of the work: units on a shelf, a part of a batch,
/// a part of a wall. <see cref="WageSystem"/> gives the coins when the task ends.
/// </summary>
internal static class Wages
{
    /// <summary>A tick of work is a very small part of a coin. So many grains are one hundredth of it.</summary>
    internal const int Grains = 1_000;

    private const long Coin = CoinRules.Hundred * Grains;

    /// <summary>A person puts goods down in a building. Call it while the person still holds them.</summary>
    public static void Put(World world, Entity person, Entity to, Good good, int units)
    {
        var city = Ownership.Of(world, person);
        var (counted, isNew) = LoadPasts.Put(world, person, to, good, units);
        if (counted == 0 || Ownership.Of(world, to) != city || (world.Has<Errand>(person) && WageSystem.Of(world, person) is null))
        {
            return;
        }
        var kind = world.Get<Building>(to).Kind;
        if (kind.Gathers == good && Storage.IsReady(world, to))
        {
            Product(world, person, to, good, counted);
            return;
        }
        if (kind.Makes(good) && Storage.IsReady(world, to))
        {
            return;
        }
        // A gatherer brings all to a store, and a woodcutter does it when the own stack is full. It is still the work of the camp.
        if (isNew && WorksFor(world, person, good) is { } camp && camp != to)
        {
            Product(world, person, camp, good, counted);
            return;
        }
        // The people of a store bring goods to homes and to other places too, and that is their work. Nobody else gets coins at a home.
        var isSite = Crews.IsSite(world, to);
        var place = !isSite && world.TryGet<Job>(person, out var job) && Storage.IsStore(world, new(job.Workplace)) ? new(job.Workplace) : to;
        if (kind.Home is null || isSite || place != to)
        {
            Bring(world, person, place, isSite, good, counted);
        }
    }

    /// <summary>A person sowed a plot. A part of the pay for its crop comes now.</summary>
    public static void Sow(World world, Entity person, Entity farm)
    {
        if (CoinRules.Pays(world, Ownership.Of(world, person)) && world.Has<Building>(farm))
        {
            var kind = PayRules.KindOf(world, farm);
            Product(world, person, farm, world.Get<Building>(farm).Kind.Gathers, 1, kind.ForSeed);
        }
    }

    /// <summary>A person did a part of a batch in a workshop.</summary>
    /// <param name="world">The world.</param>
    /// <param name="person">The person.</param>
    /// <param name="place">The workshop.</param>
    /// <param name="units">The units of the whole batch.</param>
    /// <param name="work">The work of the person.</param>
    /// <param name="whole">The work of the whole batch.</param>
    public static void Make(World world, Entity person, Entity place, int units, long work, long whole)
    {
        if (CoinRules.Pays(world, Ownership.Of(world, person)) && PayRules.KindOf(world, place).Units is > 0 and var each && RateFor(world, person, place) is { } rate)
        {
            Owe(world, person, place, WorkPart.Gather, rate, rate.Coins * Coin * units * work / (whole * each), PayRules.KindOf(world, place).Coins * Coin * units * work / (whole * each));
        }
    }

    /// <summary>A person made a tool by hand, as at a bench.</summary>
    public static void MakeTool(World world, Entity person)
    {
        var city = Ownership.Of(world, person);
        var place = new Entity(world.TryGet<Errand>(person, out var errand) ? errand.To : 0);
        var bench = BuildingKinds.Simplest(Role.Tools);
        var kind = PayRules.KindOf(PaidWork.Place, bench);
        if (CoinRules.Pays(world, city) && PayRules.Base(world, city, PaidWork.Place, bench) is { Way: PayWay.Thing } rate && !IsForTheDay(world, person))
        {
            Owe(world, person, place, WorkPart.Gather, rate, rate.Coins * Coin / kind.Units, kind.Coins * Coin / kind.Units);
        }
    }

    /// <summary>A person built, took down or cut a tree for a site.</summary>
    /// <param name="world">The world.</param>
    /// <param name="person">The person.</param>
    /// <param name="site">The site.</param>
    /// <param name="work">The work that counted, and not the time.</param>
    public static void Build(World world, Entity person, Entity site, long work)
    {
        if (work > 0 && CoinRules.Pays(world, Ownership.Of(world, person)) && RateFor(world, person, site) is { } rate)
        {
            var kind = PayRules.KindOf(PaidWork.Site, default);
            long whole = (long)kind.Units * PayRules.WorkInHour;
            Owe(world, person, site, WorkPart.Build, rate, rate.Coins * Coin * work / whole, kind.Coins * Coin * work / whole);
        }
    }

    /// <summary>Somebody of a square is home from another city. Each walk has the same pay: a word, a load for us or a load for them.</summary>
    public static void Trip(World world, Entity person)
    {
        if (Deals.SquareWork.PlaceOf(world, person) is { } square && CoinRules.Pays(world, Ownership.Of(world, person)) && RateFor(world, person, square) is { } rate)
        {
            Owe(world, person, square, WorkPart.Gather, rate, rate.Coins * Coin, PayRules.KindOf(world, square).Coins * Coin);
        }
    }

    /// <summary>The place that pays for this errand by the time, or that the person works for.</summary>
    public static Entity PlaceOf(World world, Entity person, ErrandKind kind, int to)
    {
        var site = kind == ErrandKind.Chop && world.TryGet<Felling>(new(to), out var felling) ? new Entity(felling.Site) : new Entity(to);
        var own = world.TryGet<Job>(person, out var job) && world.Has<Building>(new(job.Workplace)) ? new Entity(job.Workplace) : default;
        return Crews.IsSite(world, site) ? site
            // The people of a store work for it on each way. Who gathers works for the own camp, also on the way to a store.
            : kind == ErrandKind.Haul && world.TryGet<Building>(site, out var building) ? (Storage.IsStore(world, own) || building.Kind.Home is not null || BringsOwn(world, person) ? own : site)
            : own != default ? own
            : world.TryGet<Farming.Plot>(site, out var plot) ? new(plot.Farm)
            : world.Has<Building>(site) ? site : default;
    }

    /// <summary>
    /// A person takes the tool for the own work. A city can pay for that too, and only one time in a day: else a tool that goes back
    /// and forth gives coins.
    /// </summary>
    public static void FetchTool(World world, Entity person, Entity from, Good tool)
    {
        var place = new Entity(world.TryGet<Job>(person, out var job) ? job.Workplace : 0);
        var today = Days.Of(world.Now);
        if (!GoodKinds.IsTool(tool) || from == place || !CoinRules.Pays(world, Ownership.Of(world, person)) || !world.Has<Building>(place) || (world.Has<Errand>(person) && WageSystem.Of(world, person) is null)
            || PayRules.KindOf(world, place) is not { Units: > 0 } || Crews.IsSite(world, place) || (world.TryGet<ToolPay>(person, out var last) && last.Number == today)
            || RateFor(world, person, place) is not { Bring: > 0 } rate)
        {
            return;
        }
        world.Set(person, new ToolPay(today));
        Owe(world, person, place, WorkPart.Carry, rate, rate.Bring * Coin, PayRules.KindOf(world, place).Bring * Coin);
    }

    // The load of this errand comes from the ground, and it never lay in a building.
    private static bool BringsOwn(World world, Entity person) =>
        world.TryGet<Errand>(person, out var errand) && WorksFor(world, person, errand.Good) is not null
            && (errand.From == 0 ? !world.Has<LoadPast>(LoadPasts.HolderOf(world, person)) : !world.Has<Building>(new(errand.From)) && !world.Has<LoadPast>(new(errand.From)));

    private static void Bring(World world, Entity person, Entity place, bool isSite, Good good, int units)
    {
        if (RateFor(world, person, place) is { } rate)
        {
            var load = GoodKinds.Of(good).MostInLoad;
            Owe(world, person, place, isSite ? WorkPart.Build : WorkPart.Carry, rate, units * rate.Bring * Coin / load, units * PayRules.KindOf(world, place).Bring * Coin / load);
        }
    }

    private static void Product(World world, Entity person, Entity place, Good good, int units, int percent = 0)
    {
        if (PayRules.KindOf(world, place) is { Units: > 0 } kind && RateFor(world, person, place) is { } rate)
        {
            var part = percent > 0 ? percent : 100 - kind.ForSeed;
            var each = kind.IsForLoads ? GoodKinds.Of(good).MostInLoad : kind.Units;
            Owe(world, person, place, WorkPart.Gather, rate, units * rate.Coins * Coin * part / (each * 100), units * kind.Coins * Coin * part / (each * 100));
        }
    }

    private static Entity? WorksFor(World world, Entity person, Good good) =>
        world.TryGet<Job>(person, out var job) && world.TryGet<Building>(new(job.Workplace), out var building) && Storage.IsReady(world, new(job.Workplace))
            && (building.Kind.Gathers == good || (building.Role == Role.Gather && WildKinds.Goods.Contains(good)))
            ? new Entity(job.Workplace) : null;

    // The way stays the same until the end of a task, so nobody gets the day and the thing for the same work.
    private static PayRate? RateFor(World world, Entity person, Entity place)
    {
        if (world.TryGet<Stint>(person, out var stint))
        {
            if (stint.Rate.Way == PayWay.Day)
            {
                return null;
            }
            if (stint.Place == place.Id)
            {
                return stint.Rate;
            }
        }
        return PayRules.Of(world, place, Ownership.Of(world, person)) is { Way: PayWay.Thing } rate ? rate : null;
    }

    private static bool IsForTheDay(World world, Entity person) => world.TryGet<Stint>(person, out var stint) && stint.Rate.Way == PayWay.Day;

    private static void Owe(World world, Entity person, Entity place, WorkPart part, PayRate rate, long grains, long usual)
    {
        if (!world.TryGet<Stint>(person, out var stint))
        {
            // The first ticks of a task, or a body that the player leads.
            var (kind, to) = WageSystem.Of(world, person) ?? (ErrandKind.Haul, place.Id);
            stint = new(kind, to, place.Id, world.Now, rate);
        }
        if (stint.Place != place.Id && stint.Owed > 0)
        {
            WageSystem.Pay(world, person, stint);
            stint = stint with { Owed = 0, Usual = 0 };
        }
        world.Set(person, stint with
        {
            Place = place.Id,
            Part = part,
            Owed = stint.Owed + grains,
            Usual = stint.Usual + usual,
            Rate = rate,
        });
    }
}
