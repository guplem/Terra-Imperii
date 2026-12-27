using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Work;

/// <summary>The work that the tools of a workplace did, in ticks. At the end of a life, one of them breaks. So no tool needs its own memory.</summary>
public sealed record ToolWear(Amounts Ticks);

/// <summary>Which tool a work needs, how fast it goes with it, and how long the tool lasts.</summary>
public static class ToolRules
{
    /// <summary>The work to make a tool by hand. An average adult does 100 in a tick, and the bench needs less than half of it.</summary>
    internal const int HandWork = 100_000;

    /// <summary>What a person really works in one day. The rest is walks, food and sleep.</summary>
    internal const int TicksOfADay = Calendar.TicksPerDay * 5 / 12;

    /// <summary>The kind of tool that makes this work faster, or none when the hands are enough.</summary>
    public static ToolUse UseOf(World world, Act act) => act.Deed switch
    {
        Deed.Chop => ToolUse.Axe,
        Deed.Sow or Deed.Harvest => ToolUse.Field,
        Deed.Throw => ToolUse.Spear,
        Deed.Dig when world.TryGet<Building>(new(act.Target), out var pit) => pit.Kind.Tool,
        Deed.Build or Deed.Demolish when world.TryGet<Building>(new(act.Target), out var site) && site.Role == Role.Canal => ToolUse.Spade,
        _ => ToolUse.None,
    };

    /// <summary>The kind of tool that this one is, or none for empty hands and a shield.</summary>
    public static ToolUse UseOf(Good tool) => GoodKinds.Of(tool).Tool?.Use ?? ToolUse.None;

    /// <summary>The speed of the work in percent. The tool of another trade does not help.</summary>
    public static int Speed(Good tool, ToolUse use) =>
        use == ToolUse.None ? 100 : GoodKinds.Of(tool).Tool is { } kind && kind.Use == use ? kind.Speed : ToolKind.BareHands;

    /// <summary>The ticks of work after which one tool of the kind breaks.</summary>
    public static int Life(World world, int city, Good tool) =>
        GoodKinds.Of(tool).Tool is { } kind ? kind.Days * TicksOfADay * Gains.Percent(world, city, Gains.OfTool(kind.Use)) / 100 : 0;

    /// <summary>The place where a tool that somebody just made belongs.</summary>
    internal static int HomeOfNew(World world, Entity person, Good tool) =>
        world.TryGet<Job>(person, out var job) && world.TryGet<Building>(new(job.Workplace), out var own) && own.Kind.Tool == UseOf(tool) ? job.Workplace
        : world.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.MakeTool ? errand.To : 0;

    /// <summary>
    /// The end of some work with a tool. The tool of a person whom the player leads has no home, so it never breaks in the hand.
    /// </summary>
    internal static void Wear(World world, Entity person, Doing doing)
    {
        if (world.TryGet<Hands>(person, out var hands) && UseOf(hands.Tool) is not ToolUse.None and var use && UseOf(world, doing.Act) == use)
        {
            Wear(world, person, (int)(world.Now - doing.Since));
        }
    }

    /// <summary>The same for a tool that is in the hands now, after so many ticks of work.</summary>
    internal static void Wear(World world, Entity person, int ticks)
    {
        var hands = world.Get<Hands>(person);
        if (hands.ToolHome == 0 || !world.Has<Building>(new(hands.ToolHome)) || world.Has<Controlled>(person))
        {
            return;
        }
        var home = new Entity(hands.ToolHome);
        var worn = (world.TryGet<ToolWear>(home, out var before) ? before.Ticks : Amounts.Empty).With(hands.Tool, ticks);
        var city = Ownership.Of(world, home);
        var life = Life(world, city, hands.Tool);
        if (worn[hands.Tool] >= life)
        {
            worn = worn.With(hands.Tool, -life);
            world.Set(person, hands with { Tool = Good.None, ToolHome = 0 });
            GoodsLog.Use(world, city, hands.Tool, 1);
        }
        world.Set(home, new ToolWear(worn));
    }
}
