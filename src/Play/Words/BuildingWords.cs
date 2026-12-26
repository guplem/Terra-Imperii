using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Says in words what a building does and why it waits.</summary>
public static class BuildingWords
{
    /// <summary>The key of the name. A building that a city can learn from others has a name with its people, such as "Egyptian villa".</summary>
    public static string KeyOf(Design design) => design.People is { } people ? $"learned.{people}.{design.Type}" : $"building.{design.Type}";

    /// <summary>The name of a building of the menu.</summary>
    public static string Name(Texts texts, Design design) => texts[KeyOf(design)];

    /// <summary>The name of a building of the city. One of another people says so.</summary>
    public static string Name(World world, Texts texts, Building building) => Name(world, texts, building.Type, building.Builders);

    public static string Name(World world, Texts texts, BuildingType type, Civilization builders) => Named(world, texts, type, builders, "");

    /// <summary>The name in the middle of a sentence. In English, the name of a people keeps its capital letter.</summary>
    public static string NameInside(World world, Texts texts, Building building) => Named(world, texts, building.Type, building.Builders, ".inside") is var name
        && building.Builders != Culture.Of(world) && texts.Has(KeyOf(new(building.Type, building.Builders))) ? name : name.ToLowerInvariant();

    private static string Named(World world, Texts texts, BuildingType type, Civilization builders, string end)
    {
        if (builders == Culture.Of(world))
        {
            return texts[$"building.{type}"];
        }
        var learned = KeyOf(new(type, builders));
        return texts.Has(learned) ? texts[learned + end] : texts.In(builders)[$"building.{type}"];
    }

    /// <summary>The state of this moment, in one short sentence.</summary>
    public static string State(World world, Texts texts, int id)
    {
        var entity = new Entity(id);
        var building = world.Get<Building>(entity);
        if (world.Has<Site>(entity))
        {
            return Site(world, texts, entity);
        }
        if (world.TryGet<Demolition>(entity, out var demolition))
        {
            var share = Demolishing.Progress(world, entity) / 10;
            return demolition.Next is { } next ? texts["state.replace", Name(world, texts, next), share] : texts["state.demolition", share];
        }
        if (HomeWords.IsHome(world, id) && HomeWords.People(world, id).Count == 0)
        {
            return texts["state.home-empty"];
        }
        if (Storage.IsStore(world, entity))
        {
            return IsFull(world, entity) ? texts["state.store-full"]
                : HireSystem.Workers(world, entity).Count == 0 && StoreWork.Wanted(world, entity) == 0 && Ownership.All<Citizen>(world, Ownership.FirstCity).Count < StoreWork.FirstAt
                    ? texts["state.store-small", StoreWork.FirstAt] : texts["state.Store"];
        }
        if (world.TryGet<Channel>(entity, out var channel) && !channel.HasWater)
        {
            return texts["state.canal-dry"];
        }
        if (building.Kind.Jobs == 0)
        {
            return texts[$"state.{building.Type}"];
        }
        return EffortWords.LacksPeople(world, entity) ? texts["state.no-workers"]
            : EffortWords.WhyEmpty(world, texts, entity) ?? Waits(world, texts, entity);
    }

    /// <summary>The state for a panel that shows the goods as signs, so the words do not repeat them.</summary>
    public static string StateBesideGoods(World world, Texts texts, int id) =>
        world.Has<Site>(new(id)) ? Site(world, texts, new(id), true)
        : State(world, texts, id) is var words && world.TryGet<Flock>(new(id), out var flock) && words == Sheep(world, texts, new(id), flock)
            ? texts[$"{SheepKey(world, new(id))}.beside"]
        : words;

    /// <summary>What a site or a workplace waits for, for a person who wants to work there.</summary>
    public static string Waits(World world, Texts texts, Entity entity)
    {
        if (world.Has<Site>(entity))
        {
            return Site(world, texts, entity);
        }
        var building = world.Get<Building>(entity);
        if (world.TryGet<Field>(entity, out var field))
        {
            return Farm(world, texts, field);
        }
        if (!Digging.HasLeft(world, building))
        {
            return texts["state.dug-out"];
        }
        if (EffortWords.Enough(world, building.Type) is { } enough)
        {
            return EffortWords.EnoughOf(world, texts, enough, HireSystem.Workers(world, entity).Count > 0 ? "state.enough.carry" : "state.enough");
        }
        if (world.TryGet<Flock>(entity, out var flock) && Storage.Room(world, entity, Good.Wool) >= Flocks.WoolOfASheep && !Storage.CanCraft(world, entity))
        {
            return flock.Fleece < Flocks.FullFleece && Flocks.HasNoGrass(world, entity) ? texts["state.sheep-no-grass"]
                : flock.Fleece < Flocks.FullFleece && Flocks.IsThirsty(world, flock) ? texts["state.sheep-dry"]
                : Sheep(world, texts, entity, flock);
        }
        if (building.Kind.Recipes.Count > 1)
        {
            // What each line waits for stands at the line.
            return AskRules.Now(world, entity) is { } now && HireSystem.Workers(world, entity).Count > 0 ? texts["state.makes", texts[$"good.{now.Out}"]] : texts[$"state.{building.Type}"];
        }
        if (building.Kind.Recipe is not { } recipe)
        {
            if (EffortWords.HasNoTrees(world, entity))
            {
                return texts["state.no-trees"];
            }
            if (building.Role == Role.Gather && WildWords.HasNothingNear(world, entity))
            {
                return texts["state.nothing-wild"];
            }
            if (building.Role == Role.Gather && Supply.Of(world, Ownership.Of(world, entity), building.Type) == SupplyLevel.Plenty)
            {
                return texts["state.enough-wild"];
            }
            return texts[$"state.{building.Type}"];
        }
        if (Storage.Room(world, entity, recipe.Out) < Gains.Batch(world, Ownership.Of(world, entity), recipe))
        {
            return texts["state.output-full", texts[$"good.{recipe.Out}"]];
        }
        if (building.Role == Role.School && Schools.Subject(world, Ownership.Of(world, entity)) is null)
        {
            return texts["state.school-done"];
        }
        if (building.Role == Role.School
            && GoodKinds.All.FirstOrDefault(good => recipe.In[good] > 0 && !Schools.MayTake(world, entity, good)) is var first and not Good.None)
        {
            return texts["state.school-waits", texts[$"good.{first}"]];
        }
        var held = world.Get<Stock>(entity).Held;
        var missing = GoodKinds.All.Where(good => held[good] < recipe.In[good]).Select(good => texts[$"good.{good}"]).ToArray();
        return missing.Length > 0
            ? texts["state.waits-for", string.Join(texts["and"], missing)]
            : texts[$"state.{building.Type}"];
    }

    /// <summary>The goods that a site still needs, such as "2 logs and 1 stone".</summary>
    public static string StillNeeds(World world, Texts texts, Entity site) =>
        string.Join(texts["and"], GoodKinds.All.Where(good => Storage.Room(world, site, good) > 0)
            .Select(good => texts[$"units.{good}", Storage.Room(world, site, good)]));

    /// <summary>A price in words, such as "12 logs and 4 stones".</summary>
    public static string Price(Texts texts, Amounts cost) =>
        string.Join(texts["and"], GoodKinds.All.Where(good => cost[good] > 0).Select(good => texts[$"units.{good}", cost[good]]));

    /// <summary>The same as a sentence. A canal takes only work.</summary>
    public static string Costs(Texts texts, Amounts cost) => cost.Total == 0 ? texts["price.work"] : texts["price", Price(texts, cost)];

    /// <summary>What a building makes, or null when it makes nothing: the ground under a quarry can be empty.</summary>
    public static string? Recipe(World world, Texts texts, Building building) =>
        Digging.HasLeft(world, building) ? Recipe(world, texts, building.Kind) : null;

    /// <summary>What a workshop makes from what, or null when it makes nothing.</summary>
    public static string? Recipe(World world, Texts texts, BuildingKind kind)
    {
        if (kind.Recipes.Count > 1)
        {
            return texts["recipe.gathers", string.Join(texts["and"], kind.Recipes.Select(recipe => texts[$"good.{recipe.Out}"]))];
        }
        if (kind.Recipe is not { } recipe)
        {
            return kind.Gathers == Good.None ? null : texts["recipe.gathers", texts[$"good.{kind.Gathers}"]];
        }
        if (recipe.Out == Good.None)
        {
            return texts["recipe.lesson", Price(texts, recipe.In)];
        }
        var made = texts[$"units.{recipe.Out}", Gains.Batch(world, Ownership.FirstCity, recipe)];
        return recipe.In.Total == 0 ? texts["recipe.free", made] : texts["recipe", Price(texts, recipe.In), made];
    }

    private static string Sheep(World world, Texts texts, Entity fold, Flock flock) =>
        texts[SheepKey(world, fold), texts["units.Wool", Flocks.Wool(flock)]];

    private static string SheepKey(World world, Entity fold) => Flocks.IsHome(world, fold) ? "state.sheep-home" : "state.sheep-out";

    private static string Site(World world, Texts texts, Entity site, bool isBesideGoods = false)
    {
        if (!Construction.IsClear(world, site))
        {
            return texts["state.site-trees"];
        }
        if (Construction.CanBuild(world, site))
        {
            return texts["state.site", Construction.Progress(world, site) / 10];
        }
        if (StillNeeds(world, texts, site).Length > 0)
        {
            var (key, goods) = SiteWords.Waits(world, texts, site);
            return isBesideGoods ? texts[$"state.{key}.beside"] : texts[$"state.{key}", goods];
        }
        return texts["state.site", Construction.Progress(world, site) / 10];
    }

    private static string Farm(World world, Texts texts, Field field)
    {
        var stages = Enumerable.Range(0, field.Cells.Count).Select(i => world.Get<Plot>(field.Plot(i)).Stage(world)).ToArray();
        int Share(PlotStage stage) => stages.Count(plot => plot == stage) * 100 / stages.Length;
        return Share(PlotStage.Ripe) > 20 ? texts["state.farm-ripe"]
            : Share(PlotStage.Bare) > 20 ? texts["state.farm-sows"]
            : texts["state.farm-grows"];
    }

    private static bool IsFull(World world, Entity store) =>
        GoodKinds.All.Any(good => Storage.Capacity(world, store, good) is > 0 and var room && Storage.Held(world, store, good) >= room);
}
