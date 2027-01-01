using Terra.Play.Cities;
using Terra.Play.Orders;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>One row of the list above the card of a person.</summary>
/// <param name="Words">The action.</param>
/// <param name="Number">Its number in the list and on the ground, or 0 for what the person chose alone.</param>
/// <param name="Step">The number of the <see cref="ChainStep"/>, which the cross takes away. It is null when the player cannot.</param>
/// <param name="Goal">The thing where it happens, or 0.</param>
/// <param name="At">The place on the ground, or null.</param>
/// <param name="HasPin">The person stays there.</param>
public sealed record StepRow(string Words, int Number = 0, int? Step = null, int Goal = 0, Position? At = null, bool HasPin = false);

/// <summary>What a person does now and what comes after it. It says only what the game knows.</summary>
public static class PersonSteps
{
    /// <summary>The first row is the action of now. A stranger has only this one.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="waiting">The clicks that wait for their tick.</param>
    /// <param name="person">The person.</param>
    /// <param name="now">What the person does.</param>
    public static IReadOnlyList<StepRow> Of(World world, Texts texts, IReadOnlyList<Order> waiting, int person, PersonNow now)
    {
        var first = new StepRow(now.Brief, 0, null, now.Goal, now.At ?? PlaceOf(world, now.Goal));
        if (world.IsForeign(person))
        {
            return [first];
        }
        var plan = Plan.Of(world, waiting, person);
        if (plan.Steps.Count == 0)
        {
            // After a walk by order, the person stays there for a minute, and the cross ends this.
            first = first with { Step = world.Has<Stay>(new(person)) ? 0 : null };
            return now.Then.Length == 0 ? [first] : [first, new(Large(now.Then))];
        }
        List<StepRow> rows = [plan.IsBegun ? first with { Number = 1, Step = plan.Steps[0].Number, At = Ground(world, plan.Steps[0].Order) ?? first.At } : first];
        foreach (var step in plan.Steps.Skip(plan.IsBegun ? 1 : 0))
        {
            var number = rows.Count + (plan.IsBegun ? 1 : 0);
            rows.Add(new(Words(world, texts, person, step.Order), number, step.Number == Plan.Waits ? null : step.Number, Goal(world, step.Order), Ground(world, step.Order), step.Order is AssignJob { IsForADay: false }));
        }
        return rows;
    }

    /// <summary>A step of later in a few words, such as "Cuts a tree".</summary>
    public static string Words(World world, Texts texts, int person, Order order) => order switch
    {
        Send { Errand: { Kind: ErrandKind.Haul } haul } => world.Has<Tree>(new(haul.From)) || world.Has<Stump>(new(haul.From))
            ? texts["step.logs", Where(world, texts, person, haul.To)]
            : texts["doing.bring", texts[$"units.{haul.Good}", haul.Amount], Where(world, texts, person, haul.To)],
        Send { Errand: var errand } => PersonWords.Work(world, texts, errand, false),
        Perform { Act: { Deed: Deed.Take } take } => texts["step.take", texts[$"units.{take.Good}", 1]],
        GoOut visit when Visits.Open(world, new(person), new(visit.Building)) is { } pastime => texts[$"does.{pastime.Deed}"],
        AssignJob assign => PersonWords.JobOf(world, texts, new(person), new(assign.Workplace)),
        StartDuty duty => texts[$"duty.{duty.Kind}"],
        _ => texts["step.go"],
    };

    /// <summary>Why the person leaves a step out. It names the step when its thing is still there.</summary>
    public static string LeftOut(World world, Texts texts, int person, Order step, Refusal refusal)
    {
        var (name, reason) = (PersonWords.Name(world, texts, person), Small(texts[Response.KeyOf(refusal)]));
        var isThere = step is Perform { Act.Deed: Deed.Walk } || (Goal(world, step) != 0 && (step is not Send { Errand.From: not 0 and var from } || world.Has<Position>(new(from))));
        return isThere ? texts["step.left-out.named", name, Small(Words(world, texts, person, step)), reason] : texts["step.left-out", name, reason];
    }

    private static string Small(string text) => $"{char.ToLowerInvariant(text[0])}{text[1..]}";

    private static string Where(World world, Texts texts, int person, int place) =>
        world.Has<Building>(new(place)) ? PersonWords.Where(world, texts, person, place) : "";

    private static int Goal(World world, Order order)
    {
        var thing = order switch
        {
            // The logs lie at the tree, but the wish is the place where they go.
            Send send => send.Errand.To,
            GoOut visit => visit.Building,
            AssignJob assign => assign.Workplace,
            StartDuty duty => duty.Target,
            Perform { Act.Target: var target } => target,
            _ => 0,
        };
        return world.Has<Position>(new(thing)) ? thing : 0;
    }

    private static Position? Ground(World world, Order order) => order switch
    {
        Perform { Act.Place: { } place } => place,
        StartDuty { Route: [var first, ..] } => first.Center,
        _ => PlaceOf(world, Goal(world, order)),
    };

    private static Position? PlaceOf(World world, int thing) =>
        world.TryGet<Building>(new(thing), out var building) ? building.Entrance.Center : world.TryGet<Position>(new(thing), out var at) ? at : null;

    private static string Large(string text) => $"{char.ToUpperInvariant(text[0])}{text[1..]}";
}
