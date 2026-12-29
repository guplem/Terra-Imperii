using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Diplomacy;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>
/// Gives each person the coins for the work: for the time, also for the walk to it, or for each thing that <see cref="Wages"/>
/// counted. The coins come when a task ends, and in a long task now and then. It runs after the actions, so a task that ended in this
/// tick is paid where the person stands.
/// </summary>
public sealed class WageSystem : ISystem
{
    /// <summary>It looks as often as <see cref="SiteWorkSystem"/>, so that both count the same work.</summary>
    internal const int Beat = 10;

    /// <summary>In a long task, the pay comes at least once in this time.</summary>
    internal const int Longest = 600;

    public void Tick(World world)
    {
        if (world.Now % Beat != 0 || world.All<Chest>().Count == 0)
        {
            return;
        }
        LoadPasts.Tidy(world);
        foreach (var (person, stint) in world.All<Stint>())
        {
            var now = Of(world, person);
            var goesOn = now is var (kind, to) ? kind == stint.Kind && to == stint.To
                : world.Has<Controlled>(person) && world.TryGet<Doing>(person, out var doing) && doing.Act.Target == stint.To;
            if (goesOn && world.Now - stint.Since < Longest)
            {
                continue;
            }
            Pay(world, person, stint);
            if (goesOn && world.Has<Errand>(person))
            {
                // A new number counts at once, and a new way only from the next task on: else a load gets the time and the thing.
                var next = PayRules.Of(world, new(stint.Place), Ownership.Of(world, person));
                world.Set(person, stint with { Since = world.Now, Owed = 0, Usual = 0, Rate = next.Way == stint.Rate.Way && stint.Kind != ErrandKind.Sell ? next : stint.Rate });
                continue;
            }
            world.Remove<Stint>(person);
        }
        foreach (var (person, _) in world.All<Citizen>())
        {
            if (!world.Has<Stint>(person) && Of(world, person) is var (kind, to) && Ownership.Of(world, person) is var city && CoinRules.Pays(world, city))
            {
                var place = world.Has<Errand>(person) ? Wages.PlaceOf(world, person, kind, to) : world.Has<Journey>(person) ? Deals.SquareWork.PlaceOf(world, person) ?? default : default;

                // To sell takes time, also in a store that pays its people for each load.
                var rate = kind == ErrandKind.Sell && PayRules.Of(world, place, city) is { Way: PayWay.Thing } ? new(PayWay.Day, CoinRules.DayPay, 0) : PayRules.Of(world, place, city);
                world.Set(person, new Stint(kind, to, place.Id, world.Now, rate) { Part = PartOf(kind, Crews.IsSite(world, place)) });
            }
        }
    }

    /// <summary>The work for the city that this person does now, or null. To shop, to cook and all work for the own home is not paid.</summary>
    public static (ErrandKind Kind, int To)? Of(World world, Entity person)
    {
        if (!world.TryGet<Errand>(person, out var errand))
        {
            // A soldier and a messenger work for the city too.
            return world.Has<Duty>(person) || world.Has<Journey>(person) ? (ErrandKind.Train, 0) : null;
        }
        return errand.ForHome != 0 || !IsWork(errand.Kind)
            // A hungry person who picks berries eats them.
            || (errand.Kind == ErrandKind.Gather && world.TryGet<Living.Needs>(person, out var needs) && needs.Food < Living.Needs.Low)
            || (errand.Kind == ErrandKind.Haul && world.TryGet<Resident>(person, out var resident) && resident.Home == errand.To)
                ? null
                : (errand.Kind, errand.To);
    }

    /// <summary>To learn, to say goodbye, to shop for the family and all needs of the body are no work.</summary>
    private static bool IsWork(ErrandKind kind) => kind < ErrandKind.Eat && kind is not (ErrandKind.Fetch or ErrandKind.Mourn or ErrandKind.Learn);

    /// <summary>The same for a single action of a body that the player leads. It is null for a step, a fight and a cart.</summary>
    internal static bool? IsWork(Deed deed) => deed switch
    {
        < Deed.Take or Deed.TakePoles or Deed.LetGo or Deed.Strike or Deed.Guard or Deed.Dodge or Deed.Mourn => null,
        _ => deed < Deed.Eat && deed != Deed.Learn,
    };

    internal static WorkPart PartOf(ErrandKind kind, bool isForSite) =>
        isForSite ? WorkPart.Build : kind is ErrandKind.Haul or ErrandKind.Park ? WorkPart.Carry : WorkPart.Gather;

    internal static void Pay(World world, Entity person, Stint stint)
    {
        var city = Ownership.Of(world, person);
        if (CoinRules.Of(world, city) is not { } chest || !world.Has<Citizen>(person))
        {
            return;
        }
        var time = world.Now - stint.Since;
        var (full, usual) = stint.Rate.Way == PayWay.Day ? (CoinRules.PayFor(time, stint.Rate.Coins), CoinRules.PayFor(time)) : (stint.Owed / Wages.Grains, stint.Usual / Wages.Grains);
        if (full <= 0 && usual <= 0)
        {
            return;
        }
        CoinRules.Change(world, city, now => now with { Today = now.Today with { Due = now.Today.Due + full } });
        var coins = Math.Min(full * chest.Percent / 100, chest.Coins);
        Purses.Earn(world, person, coins, full, usual);
        if (coins <= 0)
        {
            return;
        }
        Income.Add(world, person, coins);
        CoinRules.Change(world, city, now => now with
        {
            Coins = now.Coins - coins,
            Today = stint.Part switch
            {
                WorkPart.Build => now.Today with { Built = now.Today.Built + coins },
                WorkPart.Carry => now.Today with { Carried = now.Today.Carried + coins },
                _ => now.Today with { Made = now.Today.Made + coins },
            },
        });
        world.Set(person, new Pay(world.Now, coins));
        var place = new Entity(stint.Place);
        if (!world.Has<Building>(place))
        {
            return;
        }
        if (Crews.IsSite(world, place) || stint.Part == WorkPart.Build)
        {
            // A ready cell of a road forgets its cost, as it forgets its work.
            if (world.Has<SiteWork>(place))
            {
                world.Set(place, new SitePay((world.TryGet<SitePay>(place, out var paid) ? paid.Paid : 0) + coins));
            }
        }
        else
        {
            Till.Count(world, place, cost: coins);
        }
    }
}
