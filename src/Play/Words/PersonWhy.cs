using Terra.Play.Goods;
using Terra.Play.Cities;
using Terra.Play.Stories;
using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>
/// Why a person does this now. Each reason comes from the rules, and it is empty when none is certain. <see cref="WaitWords"/>
/// has the reasons of a person with no errand.
/// </summary>
public static class PersonWhy
{
    // In hundredths, as the pantry counts.
    private const int Day = 100;

    // The rules send a person to the fire at this warmth.
    private const int Chilly = 300;

    /// <summary>The reason as a short sentence, such as "The building site still needs 4 stones".</summary>
    public static string Of(World world, Texts texts, int person)
    {
        var entity = new Entity(person);
        if (world.IsForeign(person))
        {
            return "";
        }
        if (world.Has<Leaving>(entity))
        {
            return texts[FamilyWords.Of(world, person).Count > 0 ? "why.leaves.family" : "why.leaves"];
        }
        if (world.Has<Journey>(entity) || world.Has<Traveller>(entity) || world.Has<Flight>(entity) || world.Has<Fighter>(entity)
            || world.Has<Stay>(entity) || world.Has<Controlled>(entity))
        {
            // The action itself says why, such as "Runs away from the danger" or "Goes where you said".
            return "";
        }
        if (Sent.Is(world, entity) || (world.TryGet<Visit>(entity, out var visit) && visit.ByOrder && !world.Has<Errand>(entity)))
        {
            return texts["why.order"];
        }
        return world.TryGet<Errand>(entity, out var errand) ? OfErrand(world, texts, entity, errand)
            : world.Has<Duty>(entity) ? ""
            : WaitWords.Of(world, texts, entity);
    }

    private static string OfErrand(World world, Texts texts, Entity person, Errand errand) => errand.Kind switch
    {
        _ when PersonWords.ReturnsTool(world, person) => texts["why.tool-home"],
        _ when errand.Why != OwnReason.None => texts[$"why.own.{(errand.Good == Good.Wood ? "Wood" : "Food")}.{errand.Why}"],
        ErrandKind.Haul or ErrandKind.Fetch => OfLoad(world, texts, person, errand),
        ErrandKind.Build => world.Has<Site>(new(errand.To)) ? texts["why.Build", Construction.Progress(world, new(errand.To)) / 10] : texts["why.Build", 100],
        ErrandKind.Chop => !world.Has<Tree>(new(errand.To)) ? texts["why.falls"] : world.Has<Felling>(new(errand.To)) ? texts["why.fell"] : OfStock(world, texts, person, Good.Wood),
        ErrandKind.Craft => world.TryGet<Building>(new(errand.To), out var workshop) ? OfCraft(world, texts, person, workshop) : "",
        ErrandKind.MakeTool => texts["why.MakeTool", texts[$"tool.{ToolRules.UseOf(errand.Good)}"]],
        ErrandKind.Gather => world.TryGet<Wild>(new(errand.To), out var wild) ? OfWild(world, texts, person, wild.Kind.Good) : "",
        ErrandKind.Hunt => texts["why.Hunt", texts[$"units.{Good.Meat}", CityGoods.Of(world, Ownership.Of(world, person))[Good.Meat]]],
        ErrandKind.Mourn => world.Has<Grave>(new(errand.To)) ? texts["why.Mourn", StoryWords.NameOn(world, texts, errand.To)] : "",
        ErrandKind.Eat when errand.Good == Good.Stew && world.TryGet<Resident>(person, out var at) && Supper.IsWarm(world, new(at.Home)) => texts["why.supper"],
        ErrandKind.Eat => OfBody(world, texts, needs => needs.Food, person, "hungry"),
        ErrandKind.Drink => OfBody(world, texts, needs => needs.Water, person, "thirsty"),
        ErrandKind.Sleep => texts[Clock.IsNight(world.Now) ? "why.night" : world.Has<Wound>(person) ? "why.wound" : "why.tired"],
        ErrandKind.Warm => texts[world.TryGet<Needs>(person, out var body) && body.Warmth > Chilly ? "why.Warm.more" : "why.Warm"],
        ErrandKind.Park => texts[CartWords.Key(world, texts, "why.Park", new(errand.By))],
        _ => texts[$"why.{errand.Kind}"],
    };

    // A person who is not hungry eats early for one of two reasons: the night, or a long way to the work or to the well.
    private static string OfBody(World world, Texts texts, Func<Needs, int> need, Entity person, string key) =>
        !world.TryGet<Needs>(person, out var needs) ? ""
        : texts[need(needs) < Needs.Low ? $"why.{key}" : Clock.IsNight(world.Now) ? "why.before-bed" : "why.long-way"];

    private static string OfLoad(World world, Texts texts, Entity person, Errand errand)
    {
        var into = new Entity(errand.To);
        if (GoodKinds.IsTool(errand.Good) && errand.To != 0 && errand.To == world.Get<Hands>(person)!.ToolHome)
        {
            return texts["why.tool-home"];
        }
        if (!world.TryGet<Building>(into, out var building))
        {
            return texts["why.no-room"];
        }
        if (AskRules.Of(world, into).Any(line => line.IsBring && line.Good == errand.Good))
        {
            return texts["why.asked"];
        }
        if (world.Has<Site>(into))
        {
            return Storage.Room(world, into, errand.Good) is > 0 and var room ? texts["why.site", texts[$"units.{errand.Good}", room]] : "";
        }
        if (world.Has<Household>(into))
        {
            return errand.Kind == ErrandKind.Fetch && world.Has<Belongings>(person) ? texts["why.moved"]
                : errand.Kind == ErrandKind.Fetch && errand.From != 0 && Shops.IsCheaperThanNear(world, into, new(errand.From), errand.Good) ? texts["why.cheaper", texts[$"good.{errand.Good}"]]
                : OfHome(world, texts, into, errand.Good);
        }
        if (Storage.IsStore(world, into))
        {
            if (ShelfRules.Of(world, into, errand.Good) is { IsOwn: true } shelf && Storage.Held(world, into, errand.Good) < shelf.Least)
            {
                return texts["why.shelf", texts[$"units.{errand.Good}", shelf.Least], Storage.Held(world, into, errand.Good)];
            }
            if (world.TryGet<Job>(person, out var job) && job.Workplace == errand.To && Storage.Held(world, into, errand.Good) < Storage.Limit(world, into, errand.Good))
            {
                return texts["why.goal", texts[$"units.{errand.Good}", Storage.Limit(world, into, errand.Good)], Storage.Held(world, into, errand.Good)];
            }
            return texts[world.Has<Pile>(new(errand.From)) ? "why.pile" : "why.store", texts[$"units.{errand.Good}", Storage.Held(world, into, errand.Good)]];
        }
        return building.Kind.Gathers == errand.Good ? texts[building.Role == Role.Wood ? "why.stack" : "why.harvest-home"] : texts[world.TryGet<Job>(person, out var own) && own.Workplace == errand.To ? "why.needs.own" : "why.needs", texts[$"good.{errand.Good}"]];
    }

    private static string OfHome(World world, Texts texts, Entity home, Good good)
    {
        if (GoodKinds.Of(good).Home == HomeUse.Winter)
        {
            return Clock.IsWinter(world.Now) ? texts["why.fire"] : texts["why.winter-wood", Storage.Held(world, home, good), Pantry.WinterLogs];
        }
        if (GoodKinds.Of(good).Home == HomeUse.Kept)
        {
            return texts["why.pot"];
        }
        // A home with more than a day of food is no hurry, so its number would explain nothing.
        return HomeWords.FoodDays(world, home.Id) switch
        {
            0 => texts["why.pantry-empty"],
            < Day and var days => texts["why.pantry", CityWords.Days(texts, days)],
            _ => texts["why.meals"],
        };
    }

    // The homes come first, then the sites, and then the reserve. The work follows the same order.
    private static string OfStock(World world, Texts texts, Entity person, Good good)
    {
        var city = Ownership.Of(world, person);
        var (spare, goal) = (Supply.Spare(world, city, good), Supply.Goal(world, city, good));
        var missing = good == Good.Wood && Clock.SeasonOf(world.Now) >= Season.Autumn ? Pantry.MissingFuel(world, city) : 0;
        return missing > 0 ? texts["why.stock.homes", texts[$"units.{good}", missing]]
            : spare < 0 ? texts["why.stock.sites", texts[$"units.{good}", -spare]]
            : spare < goal ? texts["why.stock", texts[$"units.{good}", goal], spare]
            : texts["why.stock.enough"];
    }

    private static string OfWild(World world, Texts texts, Entity person, Good good) =>
        GoodKinds.Of(good).Meal is null ? OfStock(world, texts, person, good)
        : world.TryGet<Needs>(person, out var needs) && needs.Food < Needs.Low ? texts["why.hungry"]
        : texts["why.Gather", texts[$"units.{good}", CityGoods.Of(world, Ownership.Of(world, person))[good]]];

    private static string OfCraft(World world, Texts texts, Entity person, Building workshop) => AskRules.Of(world, new(world.Get<Errand>(person).To)).Any(line => !line.IsBring) ? texts["why.asked"] : workshop.Kind.Recipe?.Deed switch
    {
        Deed.Dig => OfStock(world, texts, person, workshop.Kind.Recipe.Out),
        Deed.Bake => texts[$"why.Craft.{workshop.Type}", CityWords.Days(texts, Pantry.FoodDays(world, 0, Ownership.Of(world, person)))],
        _ => texts[$"why.Craft.{workshop.Type}"],
    };
}
