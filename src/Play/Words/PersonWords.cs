using Terra.Play.Cities;
using Terra.Play.Civilizations;
using Terra.Play.Diplomacy;
using Terra.Play.Fights;
using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Hunting;
using Terra.Sim.Living;
using Terra.Sim.Pastimes;
using Terra.Sim.Swimming;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Says in words who a person is and what they do now.</summary>
public static class PersonWords
{
    /// <summary>The name is only for the screen. The rules know a person by the number.</summary>
    public static string Name(World world, Texts texts, int person) => CivilizationKinds.Of(Culture.OfThing(world, new(person))).Names.Of(
        texts, person, world.Get<Citizen>(new(person)).Sex == Sex.Female, Family.Of(world, new(person)).Father);

    /// <summary>A first name for a player who did not choose one yet.</summary>
    public static string AnyName(int number) => CivilizationKinds.Of(Civilization.Rome).Names.Any(number);

    public static string Job(World world, Texts texts, int person)
    {
        var entity = new Entity(person);
        var citizen = world.Get<Citizen>(entity);
        if (world.Has<Traveller>(entity))
        {
            return texts["job.traveller"];
        }
        if (world.IsOfNeighbor(person))
        {
            return texts["job.foreign", NeighborNews.CityOf(world, texts, person)];
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return ForNow(world, texts, entity) is { Length: > 0 } work ? work : texts[$"job.{ChildKey(world, entity)}.{citizen.Sex}"];
        }
        if (world.Has<Duty>(entity))
        {
            return texts["job.soldier"];
        }
        var isKeeper = Sim.Homes.Keepers.HomeOf(world, entity) != null;
        var (now, own) = (ForNow(world, texts, entity), Own(world, texts, entity));
        var words = now.Length > 0 && own.Length > 0 ? texts["job.and-own", now, $"{char.ToLowerInvariant(own[0])}{own[1..]}"] : now + own;
        return words.Length == 0 ? texts[isKeeper ? "job.keeper" : "job.free"] : isKeeper ? texts["job.and-keeper", words] : words;
    }

    // To learn is a use of the school. The rest of the time, older children bring small things home.
    private static string ChildKey(World world, Entity child) =>
        PlaceParts.At(world, child) is (PlacePart.Use, var school, _) && world.Get<Building>(new(school)).Role == Role.School ? "pupil"
        : world.TryGet<Errand>(child, out var errand) && errand.Kind == ErrandKind.Haul ? "child-helper" : "child";

    /// <summary>The own job with the care for the home, such as "Works in the mill. Keeps the home too". Nothing for a person with no fixed job.</summary>
    public static string OwnAndHome(World world, Texts texts, Entity person) =>
        Own(world, texts, person) is { Length: > 0 } own && Sim.Homes.Keepers.HomeOf(world, person) != null ? texts["job.and-keeper", own] : Own(world, texts, person);

    /// <summary>The own job alone, such as "Works in the mill" or "Builder at the farm", or nothing for a person with no job.</summary>
    public static string Own(World world, Texts texts, Entity person) =>
        Crews.SiteOf(world, person) is { } site ? AtSite(world, texts, person, site) : world.TryGet<Job>(person, out var job) && world.TryGet<Building>(new(job.Workplace), out var workplace) ? JobAt(texts, workplace) : "";

    /// <summary>The work that this person would have there, such as "Works in the mill" or "Builder at the farm".</summary>
    internal static string JobOf(World world, Texts texts, Entity person, Entity place) =>
        Crews.IsSite(world, place) ? AtSite(world, texts, person, place) : world.TryGet<Building>(place, out var building) ? JobAt(texts, building) : texts["refusal.Gone"];

    private static string AtSite(World world, Texts texts, Entity person, Entity site) =>
        world.Get<Building>(site) is var place && world.Has<Site>(site)
            ? texts[$"job.builder.{world.Get<Citizen>(person).Sex}", texts.In(place.Builders)[$"at.{place.Type}"]]
            : texts["does.Demolish"];

    /// <summary>The work of some hours, such as "Makes tools", or nothing. The own job waits for that time.</summary>
    public static string ForNow(World world, Texts texts, Entity person) =>
        PlaceParts.ForNow(world, person) is not (> 0 and var id) || world.Get<Building>(new(id)) is not { } place ? ""
        : Crews.IsSite(world, new(id)) ? AtSite(world, texts, person, new(id))
        : JobAt(texts, place);

    // Each people has its own words for its places, such as the quarry of Egypt.
    private static string JobAt(Texts texts, Building place) => texts.In(place.Builders)[$"job.{place.Type}"];

    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="person">The person.</param>
    /// <param name="isTool">Only the tool or the shield.</param>
    public static string Hands(World world, Texts texts, int person, bool isTool = false)
    {
        if (!isTool && Carriers.Led(world, new(person)) is { } led)
        {
            return texts[CartWords.Key(world, texts, "hands.cart", led)];
        }
        if (!isTool && Sim.Homes.Basket.Of(world, new(person)) is { Total: > 0 } basket)
        {
            return KeeperWords.Units(texts, basket);
        }
        var hands = world.Get<Hands>(new(person));
        var load = isTool || hands.Load == Good.None ? "" : texts[$"units.{hands.Load}", hands.Amount];
        var tool = hands.HasShield ? texts["units.Shield", 1]
            : hands.HasTool ? ToolWords.One(texts, hands.Tool) : "";
        return (load, tool) switch
        {
            ("", "") => texts["hands.empty"],
            (_, "") => load,
            ("", _) => tool,
            _ => texts["hands.both", load, tool],
        };
    }

    /// <summary>The skill with the most practice, or null for a person with no practice.</summary>
    public static (Skill Skill, int Level)? BestSkill(World world, int person)
    {
        var skills = world.Get<Skills>(new(person));
        var best = Enum.GetValues<Skill>().Where(skill => skill != Skill.None).MaxBy(skills.Practice);
        return skills.Practice(best) == 0 ? null : (best, skills.Level(best));
    }

    /// <summary>The action of this moment, such as "Goes to cut a tree" or "Bakes bread".</summary>
    public static string Doing(World world, Texts texts, int person)
    {
        var entity = new Entity(person);
        if (world.Has<Leaving>(entity))
        {
            return texts["doing.leaves"];
        }
        if (world.TryGet<Traveller>(entity, out var traveller))
        {
            return texts[traveller.Stood < 0 ? "doing.traveller.comes" : traveller.Speaks(world) ? "doing.traveller.rests" : "doing.traveller.goes"];
        }
        if (world.TryGet<Journey>(entity, out var journey))
        {
            return MessengerWords.Doing(texts, journey);
        }
        if (SwimRules.IsInDeepWater(world, world.Get<Position>(entity)))
        {
            return texts["doing.deep"];
        }
        if (FightWords.Doing(world, texts, person) is { } fight)
        {
            return fight;
        }
        if (world.TryGet<Stay>(entity, out var stay))
        {
            return texts[stay.Until == 0 ? "doing.sent" : "doing.stay"];
        }
        if (!world.TryGet<Doing>(entity, out var doing))
        {
            return texts["doing.idle"];
        }
        var act = doing.Act;
        var isOnTheWay = act.Deed is Deed.Walk or Deed.Enter;
        if (!world.TryGet<Errand>(entity, out var errand))
        {
            if (FreeTime(world, entity, act, isOnTheWay) is { } fun)
            {
                return texts[fun];
            }
            return texts[act.Deed switch
            {
                Deed.Walk or Deed.Wait when world.Has<Waits>(entity) && !world.Has<Controlled>(entity) => Crews.SiteOf(world, entity) is null ? "doing.waits-work" : "doing.waits-site",
                Deed.Walk => "doing.walk",
                Deed.Put => "doing.put",
                _ => "doing.idle",
            }];
        }
        if (ReturnsTool(world, entity))
        {
            return texts["doing.return-tool"];
        }
        if (errand.Kind == ErrandKind.Haul)
        {
            var haul = Haul(world, texts, person, errand);
            return errand.By == 0 ? haul : texts[CartWords.Key(world, texts, "doing.with-cart", new(errand.By)), haul];
        }
        if (errand.Kind == ErrandKind.Fetch)
        {
            return KeeperWords.Doing(world, texts, entity, errand);
        }
        if (errand.Kind == ErrandKind.Park)
        {
            return texts[CartWords.Key(world, texts, "goes.Park", new(errand.By))];
        }
        if (errand.Kind == ErrandKind.Cook)
        {
            return SupperWords.Cooks(world, texts, entity, errand, act);
        }
        if (errand.Kind >= ErrandKind.Eat)
        {
            return SupperWords.Eats(world, texts, entity, errand, isOnTheWay || act.Deed == Deed.Take) ?? texts[isOnTheWay || act.Deed == Deed.Take ? $"goes.{errand.Kind}" : $"does.{errand.Kind}"];
        }
        if (errand.Kind == ErrandKind.MakeTool)
        {
            return errand.From != 0 ? texts["doing.fetch", texts[$"good.{GoodKinds.Of(errand.Good).Tool!.From}"]] : texts[isOnTheWay ? "goes.MakeTool" : "does.MakeTool", ToolWords.One(texts, errand.Good)];
        }
        if (errand.Kind == ErrandKind.Hunt && (world.Has<Prey>(new(act.Target)) || world.Has<FlyingSpear>(new(act.Target))))
        {
            return texts[world.Has<Prey>(new(act.Target)) ? "doing.hunt.prey" : "doing.hunt.spear"];
        }
        return FetchesTool(world, entity, errand, act) ? texts["doing.fetch-tool"] : Work(world, texts, errand, isOnTheWay);
    }

    /// <summary>The tool of another work goes home first, before the errand of now.</summary>
    internal static bool ReturnsTool(World world, Entity person) =>
        world.TryGet<Doing>(person, out var doing) && world.TryGet<Errand>(person, out var errand) && errand.Kind < ErrandKind.Eat
        && world.Get<Hands>(person) is { HasTool: true, ToolHome: not 0 and var home } && doing.Act.Target == home && home != errand.To && home != errand.From
        && doing.Act.Deed is Deed.Walk or Deed.Put;

    // Nobody needs a tool to say goodbye, and the walk goes to a place beside the grave.
    internal static bool FetchesTool(World world, Entity person, Errand errand, Act act) =>
        errand.Kind is not (ErrandKind.Mourn or ErrandKind.MakeTool or ErrandKind.Haul or ErrandKind.Park or ErrandKind.Fetch) and < ErrandKind.Eat && !ReturnsTool(world, person)
        && (act.Deed == Deed.Take || (act.Deed is Deed.Walk or Deed.Enter && act.Target != 0 && act.Target != errand.To))
        && !world.Has<Prey>(new(act.Target)) && !world.Has<FlyingSpear>(new(act.Target));

    internal static string Work(World world, Texts texts, Errand errand, bool isOnTheWay)
    {
        var work = errand.Kind switch
        {
            ErrandKind.Build when world.TryGet<Building>(new(errand.To), out var site) => $"Build.{site.Type}",
            ErrandKind.Craft when world.TryGet<Building>(new(errand.To), out var workshop) => $"Craft.{workshop.Type}",
            ErrandKind.Gather => WildWords.Work(world, errand),
            ErrandKind.Hunt => HuntWords.Work(world, errand),
            _ => $"{errand.Kind}",
        };

        // An Egyptian villa in a Roman city is still a villa.
        var words = world.TryGet<Building>(new(errand.To), out var place) && errand.Kind == ErrandKind.Build ? texts.In(place.Builders) : texts;
        var makes = AskRules.Now(world, new(errand.To));
        work = makes is null && errand.Kind == ErrandKind.Craft && place?.Kind.HasChoice is true ? "Craft" : work;
        var line = words[isOnTheWay ? $"goes.{work}" : $"does.{work}", makes is null ? "" : texts[$"good.{makes.Out}"]];
        return errand.ForHome == 0 ? line : texts["doing.own", line];
    }

    // Without a visit, the player leads this body.
    private static string? FreeTime(World world, Entity person, Act act, bool isOnTheWay)
    {
        if (!world.TryGet<Visit>(person, out var visit))
        {
            return act.Deed >= Deed.Browse ? $"does.{act.Deed}" : null;
        }
        if (act.Deed != Deed.Celebrate && StageFeast.BringsWood(world, person))
        {
            return "goes.Celebrate.wood";
        }
        if (visit.Deed == Deed.Rest && world.TryGet<Needs>(person, out var needs) && Suppers.Waits(world, person, needs))
        {
            return isOnTheWay ? "goes.Rest.supper" : "does.Rest.supper";
        }
        var isHost = visit.At != 0 && visit.Number < Visits.GuestsOf(world, new(visit.At))?.Hosts;
        return isOnTheWay ? $"goes.{visit.Deed}" : isHost ? $"does.{visit.Deed}.host" : $"does.{visit.Deed}";
    }

    private static string Haul(World world, Texts texts, int person, Errand errand)
    {
        // A full cart that still stands on the road is not on the way yet.
        var isLoading = errand.By != 0 && (errand.From != 0 || Carriers.Led(world, new(person)) == null);
        var held = isLoading ? 0 : Carriers.Holds(world, new(person), errand.Good);
        if (held == 0)
        {
            return texts["doing.fetch", texts[$"good.{errand.Good}"]];
        }
        var load = texts[$"units.{errand.Good}", held];
        return errand.To != 0 && world.Has<Building>(new(errand.To)) ? texts["doing.bring", load, Where(world, texts, person, errand.To)] : texts["doing.put"];
    }

    /// <summary>Such as "home", "to the home of Livia Fabia", "to the store" or "to the building site".</summary>
    internal static string Where(World world, Texts texts, int person, int place)
    {
        var into = world.Get<Building>(new(place))!;
        return world.Has<Site>(new(place)) ? texts["where.site"]
            : FamilyWords.HomeOf(world, person) == place ? texts["where.home"]
            : HomeWords.IsHome(world, place) && HomeWords.People(world, place).OrderBy(id => world.Get<Citizen>(new(id))!.Born).FirstOrDefault() is > 0 and var oldest
                ? texts["where.home-of", Name(world, texts, oldest)]
            : texts.In(into.Builders)[$"to.{into.Type}"];
    }
}
