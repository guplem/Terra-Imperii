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
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// Chooses the next order of a city. It gives points to each wish, follows the one on top, and saves its goods for it. A
/// smaller wish comes first only when it takes nothing away from the large one.
/// </summary>
internal sealed partial class CityPlanner
{
    /// <summary>A building that fitted nowhere can fit later, because trees fall and people take things down.</summary>
    private const int SearchAgain = Calendar.TicksPerDay;

    /// <summary>A home that could not change until now waits no longer. After a day people go farther for straw, so it gets some time more.</summary>
    internal const int LongWait = Calendar.TicksPerDay + 1000;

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
        _places = new(world, city, mayor, plans, _prospect, woods, territory, _surveyor);
    }

    // The first city has no entity of its own.
    private Entity Home => _city == Ownership.FirstCity ? _world.All<Land>()[0].Entity : new(_city);

    public void Decide()
    {
        var plan = _world.TryGet<CityPlan>(Home, out var known) ? known : CityPlan.None;
        plan = plan.NoPlaceUntil <= _world.Now ? plan with { NoPlace = TypeList.None } : plan;
        Share();
        new Treasurer(_world, _city, _mayor, _plans.MoneyDays, _character, _prospect.Buildings).Look();
        ChooseStudy();
        LeaveEmptyGround();
        LeaveWaitingHomes();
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
        var canal = _surveyor.Canal(_places.IsFree);
        if (canal != null && !_places.KeepsStraw(canal))
        {
            // The straight way takes the last high grass, so the water goes around it.
            canal = _surveyor.Canal(cell => _places.IsFree(cell) && _places.IsBare(cell));
        }
        if (canal == null)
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

    // A change that waits stops all other homes. Its straw or its beds did not come, and perhaps another home has a better chance.
    private void LeaveWaitingHomes()
    {
        foreach (var (entity, _) in _prospect.Buildings.Where(item => _plans.Climbs && _world.TryGet<HomeChange>(item.Entity, out var change)
            && change.Wait != ChangeWait.None && _world.Now - change.Since >= LongWait))
        {
            OrderSystem.Give(_world, new CancelSite(entity.Id), 0, _city);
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
        var importance = _prospect.FoodDays < _plans.MoreFoodBelow ? Importance.High : Importance.Normal;
        foreach (var type in _people.FoodChain.Append(Role.Water).Select(_people.First).Where(type => _people.Of(type).Jobs > 0 && Importances.Of(_world, _city, type) != importance))
        {
            OrderSystem.Give(_world, new ChooseImportance(type, importance), 0, _city);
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
            // A home that changes in its own place needs no free one, and the step knows it.
            if ((want != Want.BetterHome && plan.NoPlace.Contains(type)) || !(isFirstCamp || CanSaveFor(type)))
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
        && GoodKinds.All.Any(good => Storage.Room(_world, building, good) > 0 && Supply.Spare(_world, _city, good) < Locked(good));

    // What a workshop or a family keeps for itself. No builder can take it.
    private int Locked(Good good) => Ownership.All<Stock>(_world, _city)
        .Where(item => item.Component.Held[good] > 0 && _world.Has<Building>(item.Entity) && !_world.Has<Site>(item.Entity) && !Storage.Offers(_world, item.Entity, good))
        .Sum(item => item.Component.Held[good] - Deals.Squares.Kept(_world, item.Entity, good));

    // Looks for a place and gives the order. Sometimes a person must see the place first, and the goods wait for that.
    private bool Begin(Want want, BuildingType type, out bool isLooking, Action<Building>? chosen = null)
    {
        isLooking = false;
        if (want == Want.BetterHome)
        {
            return Begin(_homeStep!.Value, out isLooking);
        }
        for (var i = 0; i < Surveyor.MostTries && !isLooking && _places.Find(want, type) is var (place, order); i++)
        {
            if (_surveyor.CanBegin(place, order))
            {
                OrderSystem.Give(_world, order, 0, _city);
                chosen?.Invoke(place);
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
                var has = wish.Want == Want.Field ? Soil.Farms(_people, _prospect.Buildings.Select(item => item.Building)) : _prospect.Buildings.Count(item => _people.Alike(simplest).Contains(item.Building.Type) && !IsLow(item.Building)) - (wish.Want == Want.Wood ? Empty.Count : 0);
                if (!IsMissing(wish, has) || (wish.Want == Want.BetterHome ? (_homeStep = BetterHome(plan))?.Better : Best(simplest, plan)) is not { } type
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
        // A hamlet can only defend itself. When it is a town, it wants the better place too.
        if (Raids.WantsGround(_world, _city) && _people.All(Role.Training).Where(type => Knows(type) && !plan.NoPlace.Contains(type)).ToArray() is [.., var ground]
            && _prospect.Buildings.All(item => item.Building.Role != Role.Training || item.Building.Kind.Stage < _people.Of(ground).Stage))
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

    private bool Knows(BuildingType type) => _people.Builds(type) && KnowledgeRules.Check(_world, new(type), _city) == Refusal.None && HasUse(type);

    // Without a mine and with no ore, nobody builds the charcoal mound, the smelter and the smithy.
    private bool HasUse(BuildingType type) => _people.Of(type) is var kind && (kind.LandNeeds == Good.None || kind.Makes(kind.LandNeeds) || Spare(kind.LandNeeds) > 0 || HasMaker(kind.LandNeeds));

    // The school of a player teaches what the player chose. This city wants to learn what its largest closed wish needs, and
    // then what its character likes. The planner wants a piece, and the pupils practice the number that it lacks.
    private void ChooseStudy()
    {
        if (KnowledgeRules.Of(_world, _city) is not { } known || Luck(1).Next(100) < _plans.Forgets)
        {
            return;
        }
        var study = _plans.Wishes.OrderByDescending(wish => wish.Points + TasteOf(wish))
            .SelectMany(wish => WishTypes.Of(_people, wish)).SelectMany(_people.Alike).SelectMany(type => WishTypes.ForCost(_people, type).Prepend(type)).Where(_people.Builds)
            .Select(type => KnowledgeRules.Lacks(_world, new(type), _city) is { } lack ? Practice.For(_world, known, lack.Piece) : null).FirstOrDefault(statistic => statistic is not null)
            ?? KnowledgeRules.Near(_world, known).Where(row => row.Kind.Realm == Interest && Books.Helps(Culture.Of(_world, _city), row.Piece))
                .Where(row => Practice.For(_world, known, row.Piece) is not null)
                .OrderBy(row => Practice.Lessons(row.Statistic, Headway.Of(_world, known, row).Left)).ThenBy(row => row.Piece).FirstOrDefault()?.Statistic;
        if (study is { } next && next != known.Study)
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
            // Newcomers can take the beds of a family that waits for its new house. Nobody of it may meet the winter outside.
            return (_plans.Climbs && _prospect.Beds < _prospect.People)
                || (_prospect.Beds < Math.Min(_mayor.MostBeds, _prospect.People + _mayor.SpareBeds) && !(_plans.Climbs && HasAllHomes));
        }
        var people = _prospect.Ahead;
        if (wish.Want == Want.BetterHome)
        {
            return people >= wish.From;
        }
        if (wish.After != Role.None && !_prospect.Buildings.Any(item => item.Building.Role == wish.After))
        {
            return false;
        }
        if (people < wish.From - (TastePeople * _character.Strength(wish.Taste) / 100))
        {
            return false;
        }
        var usual = 1 + (wish.PeopleForOne == 0 ? 0 : people / wish.PeopleForOne) + (wish.MoreFrom > 0 && _prospect.Of(wish.Fear) >= wish.MoreFrom ? 1 : 0);
        return has < usual || (wish.Want == Want.Field && _mayor.SoilPerPerson > 0 && has < Soil.MostFarms * usual
            && _prospect.Buildings.Sum(item => Soil.Feeds(_world, _mayor, item.Entity, item.Building)) <= people);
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
        && (cost == 0 || Spare(good) >= cost || IsWild(good)
            || HasMaker(good)));

    private bool HasMaker(Good good) => good == Good.Wood ? _prospect.Camps.Any() : _people.Makers(good) is { Count: > 0 } makers
        && makers.All(type => _prospect.Buildings.Any(item => _people.Alike(type).Contains(item.Building.Type) && Digging.HasLeft(_world, item.Building)));

    // Nobody makes straw. When a site waits for it, the free hands gather it from the land. So the city does not wait before.
    // What it promised to another city must stay.
    private bool IsWild(Good good) => WildKinds.Goods.Contains(good) && _people.Makers(good).Count == 0 && _places.HasWild(good)
        && DealRules.Owed(_world, _city, good, DealParts.None) == 0;

    // The zone below has few years left, so the city needs the next place soon. It is false for all that does not dig.
    private bool IsLow(Building building) => Digging.Under(_world, building) is (_, { IsLow: true });

    // The goods that a deal gives to another city are not for the own houses. Then the winter wood of the homes stays too, and
    // the one of a home that comes next.
    private int Spare(Good good) => Supply.Spare(_world, _city, good) - InWorkshops(good) - (DealRules.Owed(_world, _city, good, DealParts.None) is > 0 and var promised
        ? promised + (good == Good.Wood ? (_prospect.Homes + 1) * Pantry.LogsPerWinter : 0) : 0);

    // Nobody takes them out again: a well that counted on the stones of the bench waited for years.
    private int InWorkshops(Good good) => _prospect.Buildings.Where(item => item.Building.Kind.Recipes.Any(recipe => recipe.In[good] > 0) && Storage.IsReady(_world, item.Entity))
        .Sum(item => _world.Get<Stock>(item.Entity).Held[good]);

    // A site that waits for goods which the city does not have stops everything else.
    private bool CanPay(BuildingType type, Amounts kept)
    {
        var cost = _people.Of(type).Cost;
        return GoodKinds.All.All(good => cost[good] == 0 || IsWild(good) || Spare(good) >= cost[good] + kept[good]
            + (good == Good.Wood && BuildingKinds.RoleOf(type) != Role.Wood ? _plans.WoodReserve : 0));
    }
}
