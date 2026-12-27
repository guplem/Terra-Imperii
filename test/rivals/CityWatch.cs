using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Moods;

namespace Terra.Rivals;

/// <summary>Looks at one city while it plays, and changes nothing.</summary>
internal sealed class CityWatch(World world, int city, int place)
{
    private const int HalfDay = Calendar.TicksPerDay / 2;
    private static readonly Good[] Goods = [.. Enum.GetValues<Good>().Where(good => good != Good.None)];

    private readonly List<DayNote> _days = [];
    private readonly List<int[]> _goods = [];
    private readonly List<string> _events = [];
    private readonly Dictionary<int, Purpose> _travellers = [];
    private readonly Dictionary<int, (BuildingType Type, long Since)> _sites = [];
    private readonly HashSet<int> _slowSites = [];
    private readonly Dictionary<int, Agreement> _deals = [];
    private CityLog _log = CityLog.Of(world, city);
    private bool _isQuiet = true;
    private long _lookedAt;
    private int _made;
    private int _broken;
    private int _complaints;
    private int _closed;
    private int _messages;
    private int _quiet;
    private int _givenUp;
    private int _chances;
    private readonly int[] _missing = new int[Enum.GetValues<GrowthPart>().Length];

    /// <summary>Call it some times in a second, after a tick.</summary>
    public void Look()
    {
        LookAtTravellers();
        LookAtSites();
        LookAtDeals();
        _lookedAt = world.Now;
        // The start of the game ends no day.
        if (world.Now == 0)
        {
            return;
        }
        if (world.Now % MigrationSystem.ArrivalInterval == 0 && !Clock.IsWinter(world.Now) && Ownership.All<Needs>(world, city).Count < Story.WishedPeople)
        {
            LookForNewcomers();
        }
        if (world.Now % HalfDay == 0)
        {
            _quiet += _isQuiet ? 1 : 0;
            _isQuiet = true;
        }
        if (world.Now % Calendar.TicksPerDay == 0)
        {
            EndDay();
        }
    }

    public Story Tell(string mayor, ulong land)
    {
        var year = _goods.TakeLast(Calendar.DaysPerYear + 1).ToArray();
        return new()
        {
            Mayor = mayor,
            Land = land,
            Place = place,
            Log = _log,
            Days = _days,
            Unused = Goods.Select((_, i) => year.Min(day => day[i])).Sum(),
            DealsMade = _made,
            DealsKept = _made - _broken,
            Complaints = _complaints,
            ClosedDays = _closed,
            Messages = _messages,
            QuietHalfDays = _quiet,
            GivenUp = _givenUp,
            Built = [.. Ownership.All<Building>(world, city).Where(item => Storage.IsReady(world, item.Entity)).Select(item => item.Component.Type).Distinct()],
            Missing = [.. _missing.Select(count => _chances == 0 ? 0 : 100 * count / _chances)],
        };
    }

    // At each of these moments, a family can come. When it does not, the first thing that is missing says why.
    private void LookForNewcomers()
    {
        _chances++;
        foreach (var need in Growth.Families(world, city).Where(need => !need.IsMet))
        {
            _missing[(int)need.Part]++;
        }
    }

    private void LookAtTravellers()
    {
        var now = Ownership.All<Journey>(world, city);
        foreach (var (person, journey) in now)
        {
            _isQuiet = false;
            if (_travellers.TryGetValue(person.Id, out var known) && known == journey.Purpose)
            {
                continue;
            }
            _travellers[person.Id] = journey.Purpose;
            if (journey.Choices.Count > 0)
            {
                _messages++;
                _complaints += Journey.IsAboutLand(journey.Purpose) ? 1 : 0;
                _events.Add($"messenger: {journey.Purpose}");
            }
        }
        foreach (var gone in _travellers.Keys.Except(now.Select(item => item.Entity.Id)).ToArray())
        {
            _travellers.Remove(gone);
        }
    }

    private void LookAtSites()
    {
        foreach (var (site, _) in Ownership.All<Site>(world, city))
        {
            var type = world.Get<Building>(site).Type;
            if (_sites.TryAdd(site.Id, (type, world.Now)))
            {
                _isQuiet = false;
                _events.Add($"begins {type}");
            }
        }
        foreach (var (id, (type, since)) in _sites.ToArray())
        {
            var isGone = !world.Has<Building>(new(id));
            // A site that never gets ready is a plan that nobody follows.
            if ((isGone || (world.Has<Site>(new(id)) && world.Now - since > Calendar.TicksPerYear)) && _slowSites.Add(id))
            {
                _givenUp++;
                _events.Add($"gives up {type}");
            }
            if (!world.Has<Site>(new(id)))
            {
                _sites.Remove(id);
            }
        }
    }

    private void LookAtDeals()
    {
        foreach (var (entity, deal) in world.All<Agreement>())
        {
            if (deal is { IsAgreed: true, Owed: 0 } && (deal.Carrier == city || deal.Partner == city))
            {
                if (!_deals.ContainsKey(entity.Id))
                {
                    _made++;
                    _events.Add($"deal: {deal.Brings.Good} for {deal.Takes.Good}");
                }
                _deals[entity.Id] = deal;
            }
        }
        foreach (var (id, deal) in _deals.ToArray())
        {
            if (world.Has<Agreement>(new(id)))
            {
                continue;
            }
            _deals.Remove(id);
            // Most deals end because one side has nothing more to give, also after a missed visit, and that is nobody's
            // fault. The carriers' city breaks one when it closes its doors, and the partner when the carriers came for
            // nothing too often. Then the carriers' city makes no offer for some days.
            var relation = Relations.Of(world, deal.Carrier, deal.Partner);
            var pause = relation.NextOffer - Outcomes.OfferPause;
            int? breaker = relation.Stance == Stance.Closed ? deal.Carrier
                : deal.Missed > 0 && pause >= _lookedAt && pause <= world.Now ? deal.Partner
                : null;
            _broken += breaker == city ? 1 : 0;
            _events.Add(breaker == null ? "a deal ends" : breaker == city ? "breaks a deal" : "the other city breaks a deal");
        }
    }

    private void EndDay()
    {
        var log = CityLog.Of(world, city);
        Tell("born", log.Born - _log.Born);
        Tell("came", log.Arrived - _log.Arrived);
        Tell("left", log.Left - _log.Left);
        Tell("died of age", log.DiedOfAge - _log.DiedOfAge);
        Tell("died of hunger", log.DiedOfHunger - _log.DiedOfHunger);
        Tell("died of thirst", log.DiedOfThirst - _log.DiedOfThirst);
        Tell("died of cold", log.DiedOfCold - _log.DiedOfCold);
        Tell("died in combat", log.DiedInCombat - _log.DiedInCombat);
        _log = log;
        _closed += Ownership.Cities(world).Any(other => Relations.Of(world, city, other).Stance == Stance.Closed) ? 1 : 0;
        int[] goods = [.. Goods.Select(good => JourneySteps.InStores(world, city, good))];
        _goods.Add(goods);
        _days.Add(new(
            (int)(world.Now / Calendar.TicksPerDay), Ownership.All<Needs>(world, city).Count, Mood.Average(world, city), Pantry.FoodDays(world, 0, city),
            Pantry.FuelDays(world, city), KnowledgeRules.Of(world, city)?.Pieces.Items.Count(piece => piece.IsKnown) ?? 0,
            Pantry.Wood(world, city), Pantry.Count(world, city, Good.Stone),
            // A road is one site for each cell, and forty equal words hide the rest of the day.
            [.. _events.GroupBy(text => text).Select(group => group.Count() == 1 ? group.Key : $"{group.Key} x{group.Count()}")]));
        _events.Clear();

        void Tell(string what, int count)
        {
            if (count > 0)
            {
                _events.Add($"{count} {what}");
            }
        }
    }
}
