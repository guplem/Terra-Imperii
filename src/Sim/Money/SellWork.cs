using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>
/// The work of a seller: to stand behind the table from the morning to the evening. While the seller eats or sleeps, families
/// still put their coins on the table, so nobody waits for bread.
/// </summary>
internal static class SellWork
{
    private const int Turn = 100;

    /// <summary>More turns than a day has.</summary>
    private const int WholeDay = 1_000;

    /// <summary>The seller goes home a little before the night.</summary>
    private const int Closes = Clock.NightStart - 200;

    /// <summary>This person is the one who sells at the workplace.</summary>
    public static bool IsSeller(World world, Entity person, Job job) =>
        CoinRules.Pays(world, Cities.Ownership.Of(world, person)) && Shops.Sells(world, new(job.Workplace)) && Shops.SellerOf(world, new(job.Workplace)) == person;

    public static Errand? Find(World world, Entity person, Job job, Hands hands) =>
        // In a market where people cook, the cooks also sell.
        hands is { Load: Good.None, Tool: Good.None } && IsOpenNow(world) && IsSeller(world, person, job) && world.Get<Building>(new(job.Workplace)).Kind.Recipes.Count == 0 ? new(ErrandKind.Sell, job.Workplace) : null;

    /// <summary>The next step behind the table. A market has a place for the seller, and at a store it is beside the door.</summary>
    public static Act? Next(World world, Ways ways, Entity person, Errand errand)
    {
        var place = new Entity(errand.To);
        if (!IsOpenNow(world) || !world.TryGet<Job>(person, out var job) || job.Workplace != errand.To || !IsSeller(world, person, job))
        {
            world.Remove<Visit>(person);
            return null;
        }
        if (ErrandSteps.GoTo(world, ways, person, place) is { } walk)
        {
            return walk;
        }
        if (Visits.Open(world, person, place) is not { Deed: Deed.Browse } market)
        {
            return Act.Wait(Turn);
        }
        if (!world.Has<Visit>(person) && Visits.Place(world, person, place, market, isHost: true) is { } number)
        {
            world.Set(person, new Visit(Deed.Browse, place.Id, number, WholeDay));
        }
        return Act.Visit(Deed.Browse, place, Turn);
    }

    private static bool IsOpenNow(World world) => Clock.TimeOfDay(world.Now) < Closes;
}
