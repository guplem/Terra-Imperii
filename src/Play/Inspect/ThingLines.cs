using Terra.Play.Cities;
using Terra.Play.Panels;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Work;
using static Terra.Play.Inspect.InspectLines;

namespace Terra.Play.Inspect;

/// <summary>The state of one thing in the text of F3. Of a thing of another city it says only what everybody sees.</summary>
public static class ThingLines
{
    private static readonly Lazy<Texts> English = new(() => Texts.Load("en"));

    public static IReadOnlyList<string> Of(World world, int id, double? floor = null)
    {
        var entity = new Entity(id);
        var kind = Kind.Of(world, id);
        if (kind.Thing == Thing.None || !world.TryGet<Position>(entity, out var position))
        {
            return [];
        }
        var what = kind.IsBuilt ? $"{kind.Thing} {kind.Type}" : kind.Thing.ToString();
        var head = Line($"#{id} {what} at {position.X / 1000.0:F2},{position.Z / 1000.0:F2}");
        if (world.IsForeign(id))
        {
            return [$"{head} · of another city"];
        }
        List<string> lines = [head];
        if (kind.IsPerson)
        {
            Person(world, entity, lines);
        }
        else if (world.TryGet<Building>(entity, out var building))
        {
            OfBuilding(world, entity, building, floor, lines);
        }
        else
        {
            if (world.TryGet<Pile>(entity, out var pile))
            {
                lines.Add($"holds {pile.Good} {pile.Amount}");
            }
            if (world.TryGet<Stock>(entity, out var stock))
            {
                lines.Add($"goods: {List(stock.Held)}");
            }
        }
        return lines;
    }

    private static void Person(World world, Entity person, List<string> lines)
    {
        if (world.TryGet<Errand>(person, out var errand))
        {
            lines.Add($"errand {errand.Kind} to #{errand.To}{(errand.From == 0 ? "" : $" from #{errand.From}")}{(errand.Good == Good.None ? "" : $" · {errand.Good} {errand.Amount}")}{(errand.By == 0 ? "" : $" by cart #{errand.By}")}");
        }
        else
        {
            lines.Add("errand none");
        }
        lines.Add(world.TryGet<Doing>(person, out var doing)
            ? $"action {doing.Act.Deed}{(doing.Act.Target == 0 ? "" : $" on #{doing.Act.Target}")} for {world.Now - doing.Since} ticks"
            : "action none");
        if (Now(world, person) is { At: { } end } now)
        {
            lines.Add(Line($"goal {end.X / 1000.0:F2},{end.Z / 1000.0:F2} · {now.Metres} m"));
        }
        if (world.TryGet<Detour>(person, out var detour))
        {
            lines.Add($"detour to cell {detour.Goal.C},{detour.Goal.R} since tick {detour.Since}");
        }
        if (world.TryGet<Hands>(person, out var hands))
        {
            lines.Add($"hands: {(hands.Load == Good.None ? "empty" : $"{hands.Load} {hands.Amount}")}{(hands.HasTool ? $" · tool {hands.Tool}" : "")}");
        }
        if (world.TryGet<Needs>(person, out var needs))
        {
            lines.Add($"food {needs.Food} water {needs.Water} sleep {needs.Sleep} warmth {needs.Warmth} health {needs.Health}");
        }
        if (world.TryGet<Waits>(person, out var waits))
        {
            lines.Add($"waits at #{waits.Site} since tick {waits.Since}");
        }
        if (world.TryGet<Idled>(person, out var idled))
        {
            lines.Add($"idle until tick {idled.Until}");
        }
        if (PersonWhy.Of(world, English.Value, person.Id) is { Length: > 0 } why)
        {
            lines.Add($"why: {why}");
        }
    }

    private static PersonNow Now(World world, Entity person) => PersonNow.Of(world, English.Value, person.Id);

    private static void OfBuilding(World world, Entity entity, Building building, double? floor, List<string> lines)
    {
        var door = building.Entrance.Center;
        lines.Add(Line($"cell {building.Column},{building.Row} · turn {building.Turn} · door {door.X / 1000.0:F2},{door.Z / 1000.0:F2}{(floor is { } height ? Line($" · floor {height:F2} m") : "")}"));
        if (world.TryGet<Stock>(entity, out var stock))
        {
            lines.Add($"goods: {List(stock.Held)}");
        }
        var (taken, coming) = Bookings.Of(world, entity);
        lines.Add($"reserved to take: {List(taken)} · on the way: {List(coming)}");
        var work = world.TryGet<WorkDone>(entity, out var done) ? done.Amount : 0;
        var state = world.Has<Site>(entity) ? "site" : world.Has<Demolition>(entity) ? "demolition" : "ready";
        var brief = BuildingNow.Of(world, English.Value, entity.Id).Words;
        lines.Add($"{state} · work {work}{(brief.Length == 0 ? "" : $" · {brief}")}");
        var workers = PlaceParts.Workers(world, entity);
        lines.Add($"workers {workers.Count} of {PlaceParts.WorkPlaces(world, entity)}{string.Concat(workers.Select(worker => $" #{worker.Id}"))}");
    }

    internal static string List(Amounts amounts)
    {
        var parts = string.Join(", ", GoodKinds.All.Where(good => amounts[good] > 0).Select(good => $"{good} {amounts[good]}"));
        return parts.Length == 0 ? "none" : parts;
    }
}
