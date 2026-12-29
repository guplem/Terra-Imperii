using Terra.Play.Cities;
using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Pastimes;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Why somebody does no work now: the shelf is full, a good is missing, or it is evening.</summary>
internal static class WaitWords
{
    // The rules begin no far work so late in the day.
    private const int Late = Clock.NightStart * 7 / 8;

    public static string Of(World world, Texts texts, Entity person)
    {
        if (!world.Has<Visit>(person) && world.TryGet<Doing>(person, out var doing)
            && (doing.Act.Deed is Deed.Walk or Deed.Enter ? doing.Act.Target != 0 : doing.Act.Deed is not (Deed.Wait or >= Deed.Browse)))
        {
            // The plan never does this with no errand. Its own walks for rest go to no thing.
            return texts["why.order"];
        }
        if (!Body.IsAdult(world.Get<Citizen>(person)!, world.Now))
        {
            return texts["why.child"];
        }
        if (Clock.IsNight(world.Now))
        {
            return texts["why.evening"];
        }
        if (Crews.SiteOf(world, person) is { } site)
        {
            var lacks = world.Has<Site>(site) ? SiteWords.Lacks(world, site, SiteWords.There(world)) : Amounts.Empty;
            return lacks.Total > 0 ? texts["why.wait.site", BuildingWords.Price(texts, lacks)] : Clock.TimeOfDay(world.Now) >= Late ? texts["why.late"] : texts["why.wait.others"];
        }
        if (world.TryGet<Job>(person, out var job) && world.TryGet<Building>(new(job.Workplace), out var building) && Storage.IsReady(world, new(job.Workplace)))
        {
            // The place could go on, but this person does not: the walk can be too long, or no tree is free. We do not know it here.
            return AtWork(world, texts, person, new(job.Workplace), building) ?? (Clock.TimeOfDay(world.Now) >= Late ? texts["why.late"] : world.Has<Waits>(person) ? texts["why.wait.no-task"] : "");
        }
        return Clock.TimeOfDay(world.Now) >= Late ? texts["why.late"]
            : Waiting(world, texts) ?? texts["why.no-work"];
    }

    // What stops the own workplace, or null when nothing does.
    private static string? AtWork(World world, Texts texts, Entity person, Entity workplace, Building building)
    {
        var city = Ownership.Of(world, person);
        if (!Terra.Sim.Deposits.Digging.HasLeft(world, building))
        {
            return texts["why.wait.dug-out", texts[$"good.{building.Kind.Digs}"]];
        }
        if (ImportanceWords.Made(building.Type) is { } plenty && Supply.Of(world, city, building.Type) == SupplyLevel.Plenty)
        {
            return ImportanceWords.EnoughOf(world, texts, plenty, "why.wait.plenty").In(texts);
        }
        if (world.TryGet<Field>(workplace, out var field))
        {
            return OfField(world, texts, workplace, building.Kind.Gathers, field);
        }
        if (Storage.IsStore(world, workplace) && StoreWork.StateOf(world, workplace) is StoreState.Idle or StoreState.Serves)
        {
            return texts[StoreWork.IsMet(world, workplace) ? "why.wait.in-place" : "why.wait.nothing"];
        }
        if (building.Role == Role.Square)
        {
            return Clock.TimeOfDay(world.Now) >= Late ? null : texts[Clock.IsWinter(world.Now) ? "why.wait.square.winter" : "why.wait.square"];
        }
        if (building.Role == Role.Tools && !AskRules.HasWork(world, workplace))
        {
            return BuildingWords.IdleBench(world, texts, workplace).In(texts);
        }
        if (building.Kind.Recipe is not { } recipe)
        {
            return building.Kind.Gathers != Good.None && Storage.Room(world, workplace, building.Kind.Gathers) <= 0 ? Full(world, texts, workplace, building.Kind.Gathers) : null;
        }
        if (recipe.Out != Good.None && Storage.Room(world, workplace, recipe.Out) < Gains.Batch(world, city, recipe))
        {
            return Full(world, texts, workplace, recipe.Out);
        }
        foreach (var good in GoodKinds.All)
        {
            if (Storage.Held(world, workplace, good) < recipe.In[good])
            {
                return texts["why.wait.lacks", texts[$"good.{good}"]];
            }
        }
        if (WorkFire.LacksWood(world, workplace))
        {
            return texts[BuildingWords.FireKey(world, workplace, "why.wait")];
        }
        return null;
    }

    private static string? OfField(World world, Texts texts, Entity farm, Good crop, Field field)
    {
        var stages = Enumerable.Range(0, field.Cells.Count).Select(i => world.Get<Plot>(field.Plot(i))!.Stage(world)).ToHashSet();
        var isWinter = Clock.IsWinter(world.Now);
        return stages.Contains(PlotStage.Ripe) ? (Storage.Room(world, farm, crop) <= 0 ? Full(world, texts, farm, crop) : null)
            : isWinter ? texts["why.wait.winter"]
            : stages.Contains(PlotStage.Bare) ? null
            : texts["why.wait.field"];
    }

    private static string Full(World world, Texts texts, Entity place, Good good) =>
        ShelfRules.Of(world, place, good) is { IsOwn: true } shelf && shelf.Most < shelf.Room ? texts["why.wait.full.own", texts[$"good.{good}"]]
        : texts["why.wait.full", Storage.Held(world, place, good), texts[$"units.{good}", Storage.Limit(world, place, good)]];

    // The oldest site that calls nobody, because the city has not enough goods for it.
    private static string? Waiting(World world, Texts texts)
    {
        var there = SiteWords.There(world);
        foreach (var (site, _) in world.Ours<Site>())
        {
            var lacks = Construction.CanBuild(world, site) || HireSystem.Workers(world, site).Count > 0 ? Amounts.Empty : SiteWords.Lacks(world, site, there);
            if (lacks.Total > 0)
            {
                return texts["why.wait.site", BuildingWords.Price(texts, lacks)];
            }
        }
        return null;
    }
}
