using Terra.Play.Build;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Transport;
using Terra.Sim.Water;
using Terra.Sim.Homes;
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

    /// <summary>What stands behind the name of a building that is not ready, such as "(being built)", or nothing.</summary>
    public static string Unready(World world, Texts texts, Entity place) =>
        world.Has<Site>(place) ? texts["name.site"] : world.Has<Demolition>(place) ? texts["name.demolition"] : "";

    /// <summary>The state of this moment, in one short sentence.</summary>
    public static string State(World world, Texts texts, int id) => StateOf(world, texts, id).In(texts);

    /// <summary>The state of this moment with its key, so a panel can say it in fewer words.</summary>
    internal static Saying StateOf(World world, Texts texts, int id)
    {
        var entity = new Entity(id);
        var building = world.Get<Building>(entity);
        if (world.Has<Site>(entity))
        {
            return SiteOf(world, texts, entity);
        }
        if (world.TryGet<Demolition>(entity, out var demolition))
        {
            var share = Demolishing.Progress(world, entity) / 10;
            return demolition.Next is { } next ? new("state.replace", Name(world, texts, next), share) : new("state.demolition", share);
        }
        if (ChangeOf(world, texts, entity) is { } change)
        {
            return change;
        }
        if (HomeWords.IsHome(world, id) && HomeWords.People(world, id).Count == 0)
        {
            return new("state.home-empty");
        }
        if (Storage.IsStore(world, entity))
        {
            return StoreWork.StateOf(world, entity) switch
            {
                StoreState.NoWay => new("state.store-no-way"),
                StoreState.NoRoom => new("state.store-full"),
                StoreState.Idle => new(StoreWork.IsMet(world, entity) ? "state.store-done" : "state.store-idle"),
                StoreState.Serves => new("state.store-serves"),
                StoreState.Waits => new(HireSystem.Workers(world, entity).Count == 0 ? "state.store-small" : "state.store-brings"),
                _ => new("state.Store"),
            };
        }
        if (world.TryGet<Channel>(entity, out var channel) && !channel.HasWater)
        {
            return new("state.canal-dry");
        }
        if (Sim.Money.Shops.Jobs(world, entity) == 0)
        {
            return new($"state.{building.Type}");
        }
        return ImportanceWords.LacksPeople(world, entity) ? new("state.no-workers")
            : ImportanceWords.WhyEmpty(world, texts, entity) ?? WaitOf(world, texts, entity);
    }

    /// <summary>The state for a panel that shows the goods as signs, so the words do not repeat them.</summary>
    public static string StateBesideGoods(World world, Texts texts, int id) =>
        world.Has<Site>(new(id)) ? SiteBesideGoods(world, texts, new(id))
        : State(world, texts, id) is var words && world.TryGet<Flock>(new(id), out var flock) && words == Sheep(world, texts, new(id), flock)
            ? texts[$"{SheepKey(world, new(id))}.beside"]
        : words;

    /// <summary>What a home waits for before its new house comes, or nothing. It stays in the panel, also while the family is hungry.</summary>
    public static string Change(World world, Texts texts, Entity home) => ChangeOf(world, texts, home)?.In(texts) ?? "";

    private static Saying? ChangeOf(World world, Texts texts, Entity home)
    {
        if (!world.TryGet<HomeChange>(home, out var change) || HomeChange.WaitOf(world, home) is var wait && wait == ChangeWait.None)
        {
            return null;
        }
        var name = Name(world, texts, change.Next);
        return wait != ChangeWait.Goods ? new($"state.change.{wait}", name)
            : BuildMenu.LackWords(world, texts, Culture.DesignOf(world, change.Next)) is { } lack ? new("state.change.material", name, lack)
            : new("state.change.Goods", name, Price(texts, HomeChange.LacksOf(world, home)));
    }

    /// <summary>What a site or a workplace waits for, for a person who wants to work there.</summary>
    public static string Waits(World world, Texts texts, Entity entity) => WaitOf(world, texts, entity).In(texts);

    private static Saying WaitOf(World world, Texts texts, Entity entity)
    {
        if (world.Has<Site>(entity))
        {
            return SiteOf(world, texts, entity);
        }
        var building = world.Get<Building>(entity);
        if (world.TryGet<Field>(entity, out var field))
        {
            return Farm(world, field);
        }
        if (!Digging.HasLeft(world, building))
        {
            return new("state.dug-out");
        }
        if (ImportanceWords.Enough(world, building.Type) is { } enough)
        {
            return ImportanceWords.EnoughOf(world, texts, enough, "state.enough");
        }
        if (world.TryGet<Flock>(entity, out var flock) && Storage.Room(world, entity, Good.Wool) >= Flocks.WoolOfASheep && !Storage.CanCraft(world, entity))
        {
            return flock.Fleece < Flocks.FullFleece && Flocks.HasNoGrass(world, entity) ? new("state.sheep-no-grass")
                : flock.Fleece < Flocks.FullFleece && Flocks.IsThirsty(world, flock) ? new("state.sheep-dry")
                : SheepOf(world, texts, entity, flock);
        }
        if (building.Role == Role.Stable)
        {
            return new(StableKey(world, entity));
        }
        if (building.Kind.HasChoice)
        {
            if (building.Role == Role.Tools && !AskRules.HasWork(world, entity))
            {
                return IdleBench(world, texts, entity);
            }
            var isEmpty = building.Kind.Drill is { With: not Good.None and var arm } && Storage.Held(world, entity, arm) == 0;
            if (isEmpty && Drills.InUse(world, entity) > 0)
            {
                return new("state.arms-in-use");
            }
            // What each line waits for stands at the line.
            return AskRules.Now(world, entity) is { } now && HireSystem.Workers(world, entity).Count > 0 ? new("state.makes", texts[$"good.{now.Out}"]) : new(isEmpty ? "state.no-arms" : $"state.{building.Type}");
        }
        if (building.Kind.Recipe is not { } recipe)
        {
            if (building.Kind.Gathers is not Good.None and var stack && Storage.Room(world, entity, stack) <= 0)
            {
                return new("state.output-full", texts[$"good.{stack}"]);
            }
            if (ImportanceWords.HasNoTrees(world, entity))
            {
                return new("state.no-trees");
            }
            if (building.Role == Role.Gather && WildWords.HasNothingNear(world, entity))
            {
                return new("state.nothing-wild");
            }
            if (building.Role == Role.Hunt && HuntWords.Idle(world, entity) is { } idle)
            {
                return new(idle);
            }
            if (building.Role == Role.Hunt && Supply.Of(world, Ownership.Of(world, entity), building.Type) == SupplyLevel.Plenty)
            {
                return new("state.enough-game");
            }
            if (building.Role == Role.Gather && Supply.Of(world, Ownership.Of(world, entity), building.Type) == SupplyLevel.Plenty)
            {
                return new("state.enough-wild");
            }
            return new($"state.{building.Type}");
        }
        if (Storage.Room(world, entity, recipe.Out) < Gains.Batch(world, Ownership.Of(world, entity), recipe))
        {
            return new("state.output-full", texts[$"good.{recipe.Out}"]);
        }
        if (building.Role == Role.School && Schools.Subject(world, Ownership.Of(world, entity)) is null)
        {
            return new("state.school-done");
        }
        if (building.Role == Role.School
            && GoodKinds.All.FirstOrDefault(good => recipe.In[good] > 0 && !Schools.MayTake(world, entity, good)) is var first and not Good.None)
        {
            return new("state.school-waits", texts[$"good.{first}"]);
        }
        var held = world.Get<Stock>(entity).Held;
        var missing = GoodKinds.All.Where(good => held[good] < recipe.In[good]).Select(good => texts[$"good.{good}"]).ToArray();
        return missing.Length > 0
            ? new("state.waits-for", string.Join(texts["and"], missing))
            : WorkFire.LacksWood(world, entity) ? new(FireKey(world, entity, "state"))
            : new($"state.{building.Type}");
    }

    /// <summary>Why nobody makes a tool: none is missing, or the city has no material for it. With a list of the player, the bench looks only at the list.</summary>
    internal static Saying IdleBench(World world, Texts texts, Entity bench)
    {
        var calls = world.TryGet<Making>(bench, out var making) ? making.Calls : Amounts.Empty;
        var missing = GoodKinds.All.Where(good => calls[good] > 0 && Storage.Held(world, bench, good) == 0).Select(good => texts[$"good.{good}"]).ToArray();
        var lines = AskRules.Of(world, bench).Where(line => !line.IsBring).ToArray();
        return missing.Length > 0 ? new("state.waits-for", string.Join(texts["and"], missing))
            : lines.FirstOrDefault(line => line.Form != AskForm.Keep && AskRules.WaitOf(world, bench, line) == AskWait.Full) is { } full ? new("state.output-full", texts[$"good.{full.Good}"])
            : new(lines.Length > 0 ? "state.no-ask-left" : "state.no-tool-missing");
    }

    // With logs in the stores, "no wood" would be false: the homes get them first.
    internal static string FireKey(World world, Entity place, string kind)
    {
        var city = Ownership.Of(world, place);
        return WorkFire.HomesComeFirst(world, city) && Pantry.Wood(world, city) > 0 ? $"{kind}.fire-waits" : $"{kind}.no-fire";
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
        if (kind.HasChoice)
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

    private static string StableKey(World world, Entity stable)
    {
        var own = Ownership.All<Carrier>(world, Ownership.Of(world, stable)).Where(item => item.Component.Home == stable.Id && world.Has<Beast>(item.Entity)).ToArray();
        return own.Any(item => Beasts.IsHungry(world, item.Entity)) ? "state.stable-hungry"
            : own.Any(item => Beasts.IsShutOut(world, item.Entity)) ? "state.stable-shut"
            : own.Length > 0 && own.All(item => Beasts.IsInStall(world, item.Entity)) ? "state.stable-home" : "state.Stable";
    }

    private static string Sheep(World world, Texts texts, Entity fold, Flock flock) => SheepOf(world, texts, fold, flock).In(texts);

    private static Saying SheepOf(World world, Texts texts, Entity fold, Flock flock) =>
        new(SheepKey(world, fold), texts["units.Wool", Flocks.Wool(flock)]);

    private static string SheepKey(World world, Entity fold) => Flocks.IsHome(world, fold) ? "state.sheep-home" : "state.sheep-out";

    private static string SiteBesideGoods(World world, Texts texts, Entity site) =>
        SiteOf(world, texts, site) is var saying && texts.Has($"{saying.Key}.beside") ? texts[$"{saying.Key}.beside"] : saying.In(texts);

    private static Saying SiteOf(World world, Texts texts, Entity site)
    {
        if (!Construction.IsClear(world, site))
        {
            return new("state.site-trees");
        }
        if (Construction.CanBuild(world, site) || StillNeeds(world, texts, site).Length == 0)
        {
            return new("state.site", Construction.Progress(world, site) / 10);
        }
        var (key, goods) = SiteWords.Waits(world, texts, site);
        return new($"state.{key}", goods);
    }

    private static Saying Farm(World world, Field field)
    {
        var stages = Enumerable.Range(0, field.Cells.Count).Select(i => world.Get<Plot>(field.Plot(i)).Stage(world)).ToArray();
        int Share(PlotStage stage) => stages.Count(plot => plot == stage) * 100 / stages.Length;
        return Share(PlotStage.Ripe) > 20 ? new("state.farm-ripe")
            : Share(PlotStage.Bare) > 20 ? new("state.farm-sows")
            : new("state.farm-grows");
    }
}
