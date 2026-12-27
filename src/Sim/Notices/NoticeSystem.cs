using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Sim.Notices;

/// <summary>Looks for problems of the first city before they hurt somebody. Another city has nobody who reads.</summary>
public sealed class NoticeSystem(Ways ways) : ISystem
{
    private readonly Woods _woods = new(ways);
    private readonly WoodNear _near = new(ways);
    private readonly Territory _territory = new();

    private const int Interval = 100;

    // The food of the city, in hundredths of a day. A notice ends a little later than it starts, so it does not blink.
    internal const int LittleFood = 250;
    private const int VeryLittleFood = 140;
    private const int Relief = 40;

    private const int FarWater = 150;

    // In tenths of a year. The player has time to look for another wood, and a few young trees do not end the notice.
    private const int LittleWood = 10;
    private const int EnoughWood = 13;

    /// <summary>One bad morning is not worth a message.</summary>
    private const int BadDay = Calendar.TicksPerDay / 2;

    // One late meal is not a problem of the city. It is one when the health falls.
    private const int Ill = 950;

    public void Tick(World world)
    {
        if (world.Now % Interval != Interval / 2)
        {
            return;
        }
        var known = new Dictionary<NoticeKind, (Entity Entity, Notice Notice)>();
        foreach (var (entity, notice) in world.All<Notice>())
        {
            if (notice.Until > 0)
            {
                if (notice.Until <= world.Now)
                {
                    world.Destroy(entity);
                }
                continue;
            }
            known[notice.Kind] = (entity, notice);
        }
        foreach (var next in Problems(world, known))
        {
            if (known.Remove(next.Kind, out var old))
            {
                // The screen shows this one only in its first minutes, and another camp is news.
                world.Set(old.Entity, next with { Since = next.Kind == NoticeKind.FewTrees && next.Place != old.Notice.Place ? next.Since : old.Notice.Since });
            }
            else
            {
                world.Set(world.Create(), next);
            }
        }
        foreach (var (entity, _) in known.Values)
        {
            world.Destroy(entity);
        }
    }

    private List<Notice> Problems(World world, Dictionary<NoticeKind, (Entity, Notice)> known)
    {
        List<Notice> all = [];
        // Nobody can help the people who go away.
        var people = Ownership.All<Needs>(world, Ownership.FirstCity).Where(item => !world.Has<Leaving>(item.Entity)).ToArray();
        if (people.Length == 0)
        {
            return all;
        }
        void Add(NoticeKind kind, Severity severity, Position at, int count, int place = 0) =>
            all.Add(new(kind, severity, at, place, count, world.Now, 0));

        Food(world, people, known.ContainsKey(NoticeKind.LittleFood), Add);
        Water(world, people, Add);
        Cold(world, people, Add);
        Fuel(world, Add);
        Clothes(world, Add);
        Trees(world, known.TryGetValue(NoticeKind.FewTrees, out var few) ? few.Item2.Place : 0, Add);
        Ground(world, Add);
        Fields(world, Add);
        Homes(world, people, Add);
        Moods(world, Add);
        Neighbors(world, Add);
        Soldiers(world, Add);
        Fading(world, Add);
        Waiting(world, Add);
        Coins(world, Add);
        return all;
    }

    private static void Food(
        World world, (Entity Entity, Needs Needs)[] people, bool isKnown, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var days = Pantry.FoodDays(world);
        var hungry = people.Where(item => item.Needs is { Food: 0, Health: < Ill }).ToArray();
        if (days >= LittleFood + (isKnown ? Relief : 0) && hungry.Length == 0)
        {
            return;
        }
        var store = Ownership.All<Building>(world, Ownership.FirstCity).FirstOrDefault(item => Storage.IsStore(world, item.Entity));
        var at = hungry.Length > 0 ? world.Get<Position>(hungry[0].Entity)
            : store.Component?.Middle ?? Placement.TheLand(world).Start;
        var isDanger = days < VeryLittleFood || hungry.Length > 0;
        add(NoticeKind.LittleFood, isDanger ? Severity.Danger : Severity.Warning, at, hungry.Length, store.Entity.Id);
    }

    private static void Water(
        World world, (Entity Entity, Needs Needs)[] people, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var far = Ownership.All<Household>(world, Ownership.FirstCity).Where(item => item.Component.WaterMetres > FarWater).ToArray();
        var thirsty = people.Where(item => item.Needs is { Water: 0, Health: < Ill }).ToArray();
        if (thirsty.Length > 0)
        {
            add(NoticeKind.Thirsty, Severity.Danger, world.Get<Position>(thirsty[0].Entity), thirsty.Length, 0);
        }
        if (far.Length > 0)
        {
            var home = far[0].Entity;
            var isDry = far[0].Component.WaterMetres == int.MaxValue;
            add(NoticeKind.WaterFar, isDry ? Severity.Danger : Severity.Warning, world.Get<Position>(home), far.Length, home.Id);
        }
    }

    // The wood of the city can be enough, and still be far from a home. With wood at home, the person is only outside.
    private static void Cold(
        World world, (Entity Entity, Needs Needs)[] people, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var frozen = people.Where(item => IsFreezing(item.Needs)
            && world.TryGet<Resident>(item.Entity, out var resident) && !Hearth.HasFuel(world, new(resident.Home))).ToArray();
        if (frozen.Length > 0)
        {
            add(NoticeKind.Freezing, Severity.Danger, world.Get<Position>(frozen[0].Entity), frozen.Length, 0);
        }
    }

    internal static bool IsFreezing(Needs needs) => needs is { Warmth: 0, Health: < Ill };

    // From summer on, so the player has 20 minutes to cut wood.
    private static void Fuel(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var season = Clock.SeasonOf(world.Now);
        var homes = Ownership.All<Household>(world, Ownership.FirstCity);
        if (season == Season.Spring || homes.Count == 0)
        {
            return;
        }
        var missing = Pantry.MissingFuel(world);
        if (missing <= 0)
        {
            return;
        }
        var home = homes.OrderBy(item => world.Get<Stock>(item.Entity).Held[Good.Wood]).ThenBy(item => item.Entity.Id).First().Entity;
        var severity = season switch
        {
            Season.Summer => Severity.Info,
            Season.Autumn => Severity.Warning,
            _ => Severity.Danger,
        };
        add(NoticeKind.LittleFuel, severity, world.Get<Position>(home), missing, home.Id);
    }

    // Advice, and in autumn a warning for a city that already began with sheep. Nobody must keep them. The first year has other cares, and in winter it is too late.
    private static void Clothes(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var makers = Ownership.All<Building>(world, Ownership.FirstCity).Where(item => item.Component.Role is Role.Herd or Role.Weaver).ToArray();
        var season = Clock.SeasonOf(world.Now);
        if (world.Now < Calendar.TicksPerYear || season is Season.Spring or Season.Winter)
        {
            return;
        }
        // Wool with nobody to weave it keeps nobody warm.
        var hasWeaver = makers.Any(item => item.Component.Role == Role.Weaver && Storage.IsReady(world, item.Entity));
        var ready = GoodKinds.Worn.Sum(good => Pantry.Count(world, Ownership.FirstCity, good)) + (hasWeaver ? Pantry.Count(world, Ownership.FirstCity, Good.Wool) : 0);
        var missing = Garment.Missing(world, Ownership.FirstCity) - ready;
        if (missing > 0)
        {
            var isWarning = season == Season.Autumn && makers.Length > 0;
            var place = makers.Length > 0 ? makers[0].Component.Middle : Placement.TheLand(world).Start;
            add(NoticeKind.FewClothes, isWarning ? Severity.Warning : Severity.Info, place, missing, makers.Length > 0 ? makers[0].Entity.Id : 0);
        }
    }

    // The people of such a camp wait for ever, and the player sees only that the wood does not grow.
    private void Trees(World world, int known, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var camps = Ownership.All<Building>(world, Ownership.FirstCity)
            .Where(item => item.Component.Role == Role.Wood && Storage.IsReady(world, item.Entity)).ToArray();
        var empty = camps.Where(item => !_woods.HasTree(world, item.Entity)).ToArray();
        foreach (var (camp, _) in camps)
        {
            var isBare = empty.Any(item => item.Entity == camp);
            if (isBare && !world.Has<BareCamp>(camp))
            {
                world.Set(camp, new BareCamp());
            }
            else if (!isBare)
            {
                world.Remove<BareCamp>(camp);
            }
        }
        if (empty.Length > 0)
        {
            var severity = empty.Length == camps.Length ? Severity.Warning : Severity.Info;
            add(NoticeKind.NoTrees, severity, empty[0].Component.Middle, empty.Length, empty[0].Entity.Id);
        }
        // A camp with nothing left has its own notice. To count the trees takes long, so each time it is the turn of one camp, and
        // of the one that already told it.
        var turn = camps.Length == 0 ? 0 : (int)(world.Now / Interval % camps.Length);
        var few = camps.Where((item, i) => i == turn || item.Entity.Id == known).Except(empty)
            .Select(item => (item.Entity, item.Component, Wood: _near.Of(world, item.Component, Ownership.FirstCity, item.Entity)))
            .Where(item => item.Wood.Tenths < (item.Entity.Id == known ? EnoughWood : LittleWood)).OrderBy(item => item.Wood.Tenths).ThenBy(item => item.Entity.Id).ToArray();
        if (few.Length > 0)
        {
            add(NoticeKind.FewTrees, Severity.Info, few[0].Component.Middle, few[0].Wood.Logs, few[0].Entity.Id);
        }
    }

    // Nobody fetches the goods, so the work there stands still.
    private static void Waiting(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var full = PickUps.Watch(world, Ownership.FirstCity).Where(item => world.Now - item.Since >= BadDay).ToArray();
        if (full.Length > 0)
        {
            add(NoticeKind.GoodsWait, Severity.Info, world.Get<Building>(full[0].Place).Middle, full.Length, full[0].Place.Id);
        }
    }

    // Both are only words about the chest, and nobody suffers.
    private static void Coins(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        if (CoinRules.Of(world) is not { SaleSince: >= 0 } chest)
        {
            return;
        }
        if (chest is { Percent: 100, ShortIn: > 0 })
        {
            add(NoticeKind.ChestFalls, Severity.Warning, Ownership.Middle(world, Ownership.FirstCity), chest.ShortIn, 0);
        }
        // In its first year, each chest is full.
        else if (world.Now >= chest.SaleSince + Calendar.TicksPerYear && CityFeast.Check(world) == Refusal.None)
        {
            add(NoticeKind.ChestFull, Severity.Info, Ownership.Middle(world, Ownership.FirstCity), 1, 0);
        }
    }

    // Long before the end, so that the player has years to find another place.
    private static void Ground(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        if (Digging.IsEndless(world))
        {
            return;
        }
        var places = Ownership.All<Building>(world, Ownership.FirstCity).Where(item => Storage.IsReady(world, item.Entity))
            .Select(item => (item.Entity, item.Component.Middle, Digging.Under(world, item.Component)?.Deposit)).Where(item => item.Deposit != null).ToArray();
        var low = places.Where(item => item.Deposit is { IsLow: true, Left: > 0 }).OrderBy(item => item.Deposit!.Left).ThenBy(item => item.Entity.Id).ToArray();
        var empty = places.Where(item => item.Deposit!.Left == 0).ToArray();
        if (low.Length > 0)
        {
            add(NoticeKind.LittleLeftToDig, Severity.Info, low[0].Middle, low[0].Deposit!.Left, low[0].Entity.Id);
        }
        if (empty.Length > 0)
        {
            var isLast = places.All(item => item.Deposit!.Left == 0);
            add(NoticeKind.NothingLeftToDig, isLast ? Severity.Warning : Severity.Info, empty[0].Middle, empty.Length, empty[0].Entity.Id);
        }
    }

    // From the first day of spring, so the player has time to dig a canal before the grain is late.
    private static void Fields(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var (climate, year) = (Climate.Of(world), world.Now / Calendar.TicksPerYear);
        var isDry = climate.IsDry(year) && !Clock.IsWinter(world.Now);
        if (!isDry && climate.UsualSupply(0) >= Climate.Poor)
        {
            return;
        }
        var fields = Ownership.All<Field>(world, Ownership.FirstCity).Where(item => !world.Has<Site>(item.Entity))
            .Select(item => (item.Entity, Water: item.Component.Water(world))).ToArray();
        void Tell(NoticeKind kind, Func<int, bool> isShort)
        {
            var dry = fields.Where(item => isShort(item.Water)).ToArray();
            if (dry.Length > 0)
            {
                add(kind, Severity.Warning, world.Get<Position>(dry[0].Entity), dry.Length, dry[0].Entity.Id);
            }
        }
        Tell(NoticeKind.DryFields, water => climate.UsualSupply(water) < Climate.Poor);
        if (isDry)
        {
            Tell(NoticeKind.DryYear, water => climate.UsualSupply(water) >= Climate.Poor && climate.Supply(water, year) < Climate.Good);
        }
    }

    // No family travels in winter.
    private static void Homes(
        World world, (Entity Entity, Needs Needs)[] people, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var homeless = people.Where(item => !world.Has<Resident>(item.Entity)).ToArray();
        if (Relations.IsShunned(world, Ownership.FirstCity))
        {
            add(NoticeKind.NoFamilies, Severity.Warning, Placement.TheLand(world).Start, people.Length, Relations.ClosedTo(world, Ownership.FirstCity)[0]);
        }
        if (homeless.Length > 0)
        {
            var isDanger = homeless.Any(item => IsFreezing(item.Needs));
            add(NoticeKind.NoHome, isDanger ? Severity.Danger : Severity.Warning, world.Get<Position>(homeless[0].Entity), homeless.Length, 0);
        }
        else if (!Clock.IsWinter(world.Now) && HasFirstSteps(world)
            && new HomeList(world, Ownership.FirstCity).LargestRoom < 2 && MigrationSystem.IsGoodPlace(world, Ownership.FirstCity)
            && !Relations.IsShunned(world, Ownership.FirstCity))
        {
            add(NoticeKind.HomesFull, Severity.Info, Placement.TheLand(world).Start, people.Length, 0);
        }
    }

    // Water and bread: before these, a new city has more important things to do than to grow. It starts with a farm.
    private static bool HasFirstSteps(World world) => Culture.PeopleOf(world).FoodChain
        .Where(role => role != Role.Farm).Prepend(Role.Water).All(role => IsReady(world, role));

    private void Neighbors(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var waiting = world.All<Journey>().Where(item =>
            item.Component is { Host: Ownership.FirstCity, Stage: Stage.Wait, Answer: Choice.None }).ToArray();
        if (waiting.Length > 0)
        {
            var (person, journey) = waiting[0];
            var severity = journey.Purpose switch
            {
                // After these, silence closes the doors.
                Purpose.Warn or Purpose.WarnOfTrees or Purpose.Threaten or Purpose.ThreatenForHarm => Severity.Danger,
                Purpose.Complain or Purpose.ComplainOfTrees or Purpose.ComplainOfViolence or Purpose.ComplainOfDeal => Severity.Warning,
                _ => Severity.Info,
            };
            add(NoticeKind.MessengerWaits, severity, world.Get<Position>(person), waiting.Length, person.Id);
        }
        var guests = Ownership.All<Building>(world, Ownership.FirstCity).Where(item => _territory.Host(world, item.Entity) is { } host && Ownership.HasPeople(world, host)).ToArray();
        if (guests.Length > 0)
        {
            add(NoticeKind.OnForeignLand, Severity.Warning, guests[0].Component.Middle, guests.Length, guests[0].Entity.Id);
        }
    }

    private static void Soldiers(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        foreach (var (_, raid) in world.All<Raid>())
        {
            var soldiers = raid.Victim == Ownership.FirstCity ? Ownership.All<Combat.Duty>(world, raid.City) : [];
            if (soldiers.Count == 0)
            {
                continue;
            }
            // A click moves the camera to the place. In the fog it is the neighbor who gathers, or our own middle, where they want to go.
            var seen = soldiers.FirstOrDefault(item => Sights.Of(world, Ownership.FirstCity, item.Entity) == View.Seen).Entity;
            var comes = raid.Stage == RaidStage.March;
            var at = seen != default ? world.Get<Position>(seen)
                : comes ? Ownership.Middle(world, Ownership.FirstCity)
                : Outlook.Middle(world, Ownership.FirstCity, raid.City);
            add(comes ? NoticeKind.SoldiersCome : NoticeKind.SoldiersGather, Severity.Danger, at, soldiers.Count, comes ? seen.Id : raid.City);
            return;
        }
    }

    private static void Fading(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        if (Memory.AtRisk(world) is [var first, ..] all)
        {
            var at = first.Last == 0 ? Placement.TheLand(world).Start : world.Get<Position>(new(first.Last));
            add(NoticeKind.KnowledgeFades, Severity.Warning, at, all.Count, first.Last);
        }
    }

    private static bool IsReady(World world, Role role) =>
        Ownership.All<Building>(world, Ownership.FirstCity).Any(item => item.Component.Role == role && Storage.IsReady(world, item.Entity));

    private static void Moods(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        var unhappy = Ownership.All<Mood>(world, Ownership.FirstCity).Where(item =>
            item.Component.ThinksOfLeaving && !world.Has<Leaving>(item.Entity) && world.Now - item.Component.LowSince >= BadDay).ToArray();
        if (unhappy.Length == 0)
        {
            return;
        }
        var first = unhappy.OrderBy(item => item.Component.LowSince).ThenBy(item => item.Entity.Id).First();
        var isUrgent = world.Now - first.Component.LowSince >= MigrationSystem.Patience * 3 / 4;
        add(NoticeKind.Unhappy, isUrgent ? Severity.Danger : Severity.Warning, world.Get<Position>(first.Entity), unhappy.Length, 0);
    }
}
