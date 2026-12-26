using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// Chooses the next order of a city. It gives points to each wish, follows the one on top, and saves its goods for it. A
/// smaller wish comes first only when it takes nothing away from the large one.
/// </summary>
internal sealed class CityPlanner
{
    /// <summary>A building that fitted nowhere can fit later, because trees fall and people take things down.</summary>
    private const int SearchAgain = Calendar.TicksPerDay;

    private const int StonesForRoad = 10;

    /// <summary>The first camp, well and food come before the soldiers, and all other things after them.</summary>
    private const int GroundPoints = 90;

    /// <summary>What the clearest character adds to the points of a wish that it likes.</summary>
    private const int TastePoints = 20;

    /// <summary>And with how many people less it already wants it.</summary>
    private const int TastePeople = 10;

    /// <summary>What a city with this trait likes to learn when no wish waits for knowledge.</summary>
    private static readonly (Trait Trait, Realm Realm)[] Tastes =
        [(Trait.Careful, Realm.Earth), (Trait.Greedy, Realm.Stone), (Trait.Proud, Realm.Hands), (Trait.Open, Realm.People)];

    private readonly World _world;
    private readonly int _city;
    private readonly Mayor _mayor;
    private readonly Plans _plans;
    private readonly Ways _ways;
    private readonly PeopleKind _people;
    private readonly Character _character;
    private readonly Prospect _prospect;
    private readonly Places _places;
    private readonly Surveyor _surveyor;

    public CityPlanner(World world, int city, Mayor mayor, Plans plans, Ways ways, Woods woods, Territory territory)
    {
        (_world, _city, _mayor, _plans, _ways) = (world, city, mayor, plans, ways);
        _people = Culture.PeopleOf(world, city);
        _character = Character.Of(world, city);
        _prospect = new(world, city, mayor, plans, woods);
        _surveyor = new(world, city);
        _places = new(world, city, mayor, _prospect, woods, territory, _surveyor);
    }

    // The first city has no entity of its own.
    private Entity Home => _city == Ownership.FirstCity ? _world.All<Land>()[0].Entity : new(_city);

    public void Decide()
    {
        var plan = _world.TryGet<CityPlan>(Home, out var known) ? known : CityPlan.None;
        plan = plan.NoPlaceUntil <= _world.Now ? plan with { NoPlace = TypeList.None } : plan;
        Share();
        ChooseStudy();
        LeaveEmptyGround();
        plan = Dig(plan, out var isDone);
        var next = isDone ? plan : Follow(plan, out isDone);
        if (next != known)
        {
            _world.Set(Home, next);
        }
        if (!isDone)
        {
            Improve();
        }
    }

    // A canal costs no goods, so it waits for no wish. But one is enough at a time, because its people also carry the food.
    private CityPlan Dig(CityPlan plan, out bool isDone)
    {
        isDone = false;
        if (!_mayor.DigsCanals || Climate.Of(_world).UsualSupply(0) >= Climate.Poor || plan.NoPlace.Contains(_people.First(Role.Canal))
            || _prospect.Buildings.Any(item => item.Building.Role == Role.Canal && !Storage.IsReady(_world, item.Entity)))
        {
            return plan;
        }
        if (_surveyor.Canal(_places.IsFree) is not { } canal)
        {
            return Without(plan, _people.First(Role.Canal));
        }
        OrderSystem.Give(_world, new PlaceCanal(canal), 0, _city);
        isDone = true;
        return plan;
    }

    // Nothing is left below an old quarry, so it makes room and its people do other work.
    private void LeaveEmptyGround()
    {
        foreach (var (entity, _) in _prospect.Buildings.Where(item => !Digging.HasLeft(_world, item.Building) && !_world.Has<Demolition>(item.Entity)))
        {
            OrderSystem.Give(_world, new Demolish(entity.Id), 0, _city);
        }
    }

    // It fits nowhere now, so the city does not look again for a day.
    private CityPlan Without(CityPlan plan, BuildingType type) =>
        plan with { NoPlace = new(plan.NoPlace.Append(type)), NoPlaceUntil = plan.NoPlace.Count == 0 ? _world.Now + SearchAgain : plan.NoPlaceUntil };

    // A player does the same with the buttons of the work: more hands for the food until there is enough for new people.
    private void Share()
    {
        if (_plans.MoreFoodBelow == 0)
        {
            return;
        }
        var effort = _prospect.FoodDays < _plans.MoreFoodBelow ? Effort.More : Effort.Normal;
        foreach (var type in _people.FoodChain.Append(Role.Water).SelectMany(_people.All).Where(type => (_people.MakesFood(type) || BuildingKinds.RoleOf(type) == Role.Water) && _people.Of(type).Jobs > 0 && Efforts.Of(_world, _city, type) != effort))
        {
            OrderSystem.Give(_world, new ChooseEffort(type, effort), 0, _city);
        }
    }

    private CityPlan Follow(CityPlan plan, out bool isDone)
    {
        isDone = true;
        var sites = _prospect.Buildings.Count(item => !item.Building.Kind.Open && !Storage.IsReady(_world, item.Entity) && !IsStuck(item.Entity));
        var wishes = Wishes(plan);
        if (sites >= _plans.Sites)
        {
            // A city with no wood dies, so only its first camp never waits for another site.
            wishes.RemoveAll(item => item.Want != Want.Wood || _prospect.Camps.Any());
            if (wishes.Count == 0)
            {
                return plan;
            }
        }
        var kept = Amounts.Empty;
        CityPlan? saving = null;
        foreach (var (want, type, _) in wishes)
        {
            // A city with no wood dies. So the first camp waits for no goods, and it looks each time at some other trees.
            var isFirstCamp = want == Want.Wood && !_prospect.Camps.Any();
            // A wish that waits for goods that nobody makes here must not lock the goods of the others. A trade can still bring them.
            if (plan.NoPlace.Contains(type) || !(isFirstCamp || CanSaveFor(type)))
            {
                continue;
            }
            var isLooking = false;
            var canPay = isFirstCamp || CanPay(type, kept);
            if (canPay && Begin(want, type, out isLooking))
            {
                return saving ?? plan with { Goal = default, Since = -1 };
            }
            if (!canPay || isLooking)
            {
                // The city saves only for the wish on top. For two at once, it would wait for ever.
                if (saving == null)
                {
                    saving = plan with { Goal = type, Since = plan.IsSaving && plan.Goal == type ? plan.Since : _world.Now };
                    kept = _people.Of(type).Cost;
                }
                continue;
            }
            if (isFirstCamp)
            {
                continue;
            }
            plan = Without(plan, type);
            saving = saving == null ? null : saving with { NoPlace = plan.NoPlace, NoPlaceUntil = plan.NoPlaceUntil };
        }
        isDone = saving != null;
        return saving ?? plan with { Goal = default, Since = -1 };
    }

    // A trade or another site can take the goods away. Then the site waits, perhaps for years, and the city goes on without it.
    private bool IsStuck(Entity building) => _world.TryGet<Site>(building, out var site) && _world.Now - site.Since >= SearchAgain
        && GoodKinds.All.Any(good => Storage.Room(_world, building, good) > 0 && Supply.Spare(_world, _city, good) < 0);

    // Looks for a place and gives the order. Sometimes a person must see the place first, and the goods wait for that.
    private bool Begin(Want want, BuildingType type, out bool isLooking)
    {
        isLooking = false;
        for (var i = 0; i < Surveyor.MostTries && !isLooking && _places.Find(want, type) is var (place, order); i++)
        {
            if (_surveyor.CanBegin(place, order))
            {
                OrderSystem.Give(_world, order, 0, _city);
                return true;
            }
            isLooking = !_surveyor.IsRefused(place);
        }
        return false;
    }

    /// <summary>All that is missing, the most important first.</summary>
    private List<(Want Want, BuildingType Type, int Points)> Wishes(CityPlan plan)
    {
        List<(Want Want, BuildingType Type, int Points)> all = [];
        var luck = Luck(0);
        foreach (var wish in _plans.Wishes)
        {
            foreach (var simplest in WishTypes.Of(_people, wish))
            {
                var has = _prospect.Buildings.Count(item => _people.Alike(simplest).Contains(item.Building.Type) && !IsLow(item.Building)) - (wish.Want == Want.Wood ? Empty.Count : 0);
                if (!IsMissing(wish, has) || Best(simplest, plan) is not { } type
                    || (luck.Next(100) < _plans.Forgets && !(wish.Want == Want.Wood && has == 0)))
                {
                    continue;
                }
                all.Add((wish.Want, type, wish.Points + (has == 0 ? wish.First : 0) + (wish.FearPoints * _prospect.Of(wish.Fear) / 100)
                    + TasteOf(wish)
                    + (plan.IsSaving && plan.Goal == type ? _plans.Loyalty : 0)));
            }
        }
        // No skill and no character wants a war. The relation says when a city needs soldiers, the same for all.
        if (Raids.WantsGround(_world, _city) && _people.First(Role.Training) is var ground && Knows(ground) && !plan.NoPlace.Contains(ground)
            && _prospect.Buildings.All(item => item.Building.Role != Role.Training))
        {
            all.Add((Want.Building, ground, GroundPoints));
        }
        AddMakers(all, plan);
        // Two wishes with the same points keep the order of the table, and a chain the order of its steps.
        return [.. all.OrderByDescending(item => item.Points)];
    }

    // A building can cost a good that nobody here makes yet. Then its workplace comes first, or the city would save for ever.
    // The wishes for everybody, such as the quarry, have their own points.
    private void AddMakers(List<(Want Want, BuildingType Type, int Points)> all, CityPlan plan)
    {
        var usual = _plans.Wishes.Where(wish => wish.From == 0).SelectMany(wish => WishTypes.Of(_people, wish)).SelectMany(_people.Alike).ToArray();
        foreach (var (_, wanted, points) in all.ToArray())
        {
            foreach (var type in WishTypes.ForCost(_people, wanted, good => Spare(good) < _people.Of(wanted).Cost[good]))
            {
                if (!usual.Contains(type) && Knows(type) && !plan.NoPlace.Contains(type) && !all.Any(item => _people.Alike(type).Contains(item.Type)) && !HasAny(type))
                {
                    all.Add((Want.Building, type, points + 1));
                }
            }
        }
    }

    private int TasteOf(Wish wish) => TastePoints * _character.Strength(wish.Taste) / 100;

    private bool Knows(BuildingType type) => _people.Builds(type) && KnowledgeRules.Check(_world, new(type), _city) == Refusal.None;

    // The school of a player teaches what the player chose. This city wants to learn what its largest closed wish needs, and
    // then what its character likes. So two cities know different things, and their trade teaches both.
    private void ChooseStudy()
    {
        if (KnowledgeRules.Of(_world, _city) is not { Study: Piece.None } known || Luck(1).Next(100) < _plans.Forgets)
        {
            return;
        }
        var piece = _plans.Wishes.OrderByDescending(wish => wish.Points + TasteOf(wish))
            .SelectMany(wish => WishTypes.Of(_people, wish)).SelectMany(_people.Alike).SelectMany(type => WishTypes.ForCost(_people, type).Prepend(type)).Where(_people.Builds)
            .Select(type => KnowledgeRules.Lacks(_world, new(type), _city)?.Piece).FirstOrDefault(piece => piece is not null)
            ?? KnowledgeRules.Near(_world, known).Where(row => row.Kind.Realm == Interest && Books.Helps(Culture.Of(_world, _city), row.Piece))
                .OrderBy(row => row.Lessons).ThenBy(row => row.Piece).FirstOrDefault()?.Piece;
        if (piece is { } next)
        {
            OrderSystem.Give(_world, new Study(next), 0, _city);
        }
    }

    private Realm Interest => Tastes.MaxBy(taste => _character.Strength(taste.Trait)).Realm;

    // Its own luck: the numbers of the world stay for the people, so a forgetful city changes nobody else.
    private SimRandom Luck(ulong use) => new(((ulong)_world.Now << 20) + (use << 16) + (ulong)_city);

    private bool IsMissing(Wish wish, int has)
    {
        if (wish.Want == Want.Beds)
        {
            return _prospect.Beds < Math.Min(_mayor.MostBeds, _prospect.People + _mayor.SpareBeds);
        }
        var people = _prospect.Ahead;
        if (people < wish.From - (TastePeople * _character.Strength(wish.Taste) / 100))
        {
            return false;
        }
        var usual = 1 + (wish.PeopleForOne == 0 ? 0 : people / wish.PeopleForOne) + (wish.MoreFrom > 0 && _prospect.Of(wish.Fear) >= wish.MoreFrom ? 1 : 0);
        return has < usual || (wish.Want == Want.Field && _mayor.SoilPerPerson > 0 && has < Soil.MostFarms * usual
            && _prospect.Buildings.Sum(item => Soil.Feeds(_world, _mayor, item.Entity)) <= people);
    }

    /// <summary>
    /// The best building for the same work that the city knows, that has a place and that the city can pay one day. A better
    /// home also leaves goods for the wells. When there is only the simplest one, the city takes that.
    /// </summary>
    private BuildingType? Best(BuildingType simplest, CityPlan plan)
    {
        BuildingType[] open = [.. _people.Alike(simplest).Where(type => Knows(type) && !plan.NoPlace.Contains(type))];
        return open.Length == 0 ? null : open.Where((type, i) => i == 0 || (_people.Of(type).Home != null ? CanSpare(type) : CanSaveFor(type))).Last();
    }

    /// <summary>The city has a building for the same work, or its site.</summary>
    private bool HasAny(BuildingType type) => _prospect.Buildings.Any(item => _people.Alike(type).Contains(item.Building.Type));

    private List<Entity> Empty => _empty ??= [.. _prospect.Buildings
        .Where(item => item.Building.Role == Role.Wood && Storage.IsReady(_world, item.Entity) && !_prospect.Camps.Contains(item))
        .Select(item => item.Entity)];

    private List<Entity>? _empty;

    // The goods are here, or somebody here makes them.
    private bool CanSaveFor(BuildingType type) => GoodKinds.All.All(good => _people.Of(type).Cost[good] is var cost
        && (cost == 0 || Spare(good) >= cost
            || (good == Good.Wood ? _prospect.Camps.Any() : _people.Makers(good) is { Count: > 0 } makers
                && makers.All(type => _prospect.Buildings.Any(item => _people.Alike(type).Contains(item.Building.Type) && Digging.HasLeft(_world, item.Building))))));

    // The zone below has few years left, so the city needs the next place soon. It is false for all that does not dig.
    private bool IsLow(Building building) => Digging.Under(_world, building) is (_, { IsLow: true });

    // The goods that a deal gives to another city are not for the own houses. Then the winter wood of the homes stays too, and
    // the one of a home that comes next.
    private int Spare(Good good) => Supply.Spare(_world, _city, good) - (DealRules.Owed(_world, _city, good, DealParts.None, true) is > 0 and var promised
        ? promised + (good == Good.Wood ? (_prospect.Homes + 1) * Pantry.LogsPerWinterDay : 0) : 0);

    // A site that waits for goods which the city does not have stops everything else.
    private bool CanPay(BuildingType type, Amounts kept)
    {
        var cost = _people.Of(type).Cost;
        return GoodKinds.All.All(good => cost[good] == 0 || Spare(good) >= cost[good] + kept[good]
            + (good == Good.Wood && BuildingKinds.RoleOf(type) != Role.Wood ? _plans.WoodReserve : 0));
    }

    /// <summary>Nothing is missing, so the city makes better what it has: old camps go, paths become roads, and huts become houses.</summary>
    private void Improve()
    {
        Order? order = Empty.Count > 0 ? new Demolish(Empty[0].Id) : Road();
        order ??= BetterHome();
        if (order != null)
        {
            OrderSystem.Give(_world, order, 0, _city);
        }
    }

    // The goods for one of each building that the city will still want. Without a quarry, its stones never come back.
    private Amounts Later => _later ??= _plans.Wishes.Where(wish => wish.Want != Want.Beds).SelectMany(wish => WishTypes.Of(_people, wish)).Distinct()
        .Where(type => Knows(type) && !HasAny(type))
        .Aggregate(Amounts.Empty, (all, type) => GoodKinds.All.Aggregate(all, (sum, good) => sum.With(good, sum[good] + _people.Of(type).Cost[good])));

    private Amounts? _later;

    // One road at a time, and only of stones that no house needs.
    private PlaceRoad? Road() => _plans.RoadFrom == 0 || Spare(Good.Stone) < Later[Good.Stone] + StonesForRoad
        || _prospect.Buildings.Any(item => item.Building.Role == Role.Road && !Storage.IsReady(_world, item.Entity))
            ? null
            : Paving.Find(_world, _city, _prospect.Buildings, _ways, _plans.RoadFrom);

    // The people of the old home need another bed until the new one is ready. So the city changes one home at a time.
    private Replace? BetterHome()
    {
        if (_prospect.Buildings.Any(item => item.Building.Kind.Home != null && (_world.Has<Demolition>(item.Entity) || !Storage.IsReady(_world, item.Entity))))
        {
            return null;
        }
        foreach (var better in _people.All(Role.Home).Skip(1).Reverse().Where(type => Knows(type) && CanSpare(type)))
        {
            var old = _prospect.Buildings.FirstOrDefault(item => item.Building.Kind.Home is { } home && home.Comfort < _people.Of(better).Home!.Comfort
                && _prospect.Beds - _prospect.People >= home.Beds && Storage.IsReady(_world, item.Entity)
                && Demolishing.CheckReplace(_world, item.Entity, new(better)) == Refusal.None).Entity;
            if (old != default)
            {
                return new Replace(old.Id, better);
            }
        }
        return null;
    }

    /// <summary>In a better home, people are happier. But a city without a quarry keeps its stones for the wells.</summary>
    private bool CanSpare(BuildingType home) => _plans.BetterHomesFrom > 0 && _people.Of(home).Cost is var cost
        && GoodKinds.All.All(good => cost[good] == 0 || Spare(good) >= Later[good] + (cost[good] * _plans.BetterHomesFrom));
}
