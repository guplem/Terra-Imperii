using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>What a workplace says of its tools: how many it has, where the next one comes from, and what a better one brings.</summary>
public static class ToolWords
{
    /// <summary>A tool with its article, such as "a stone axe".</summary>
    public static string One(Texts texts, Good tool) => texts[$"tool.{tool}"];

    /// <summary>
    /// The one line for all tools of a workplace. It counts the tools in the hands of the workers too, because an empty rack
    /// during the work is no problem.
    /// </summary>
    internal static ShelfRow Row(World world, Texts texts, Entity place)
    {
        var kind = world.Get<Building>(place).Kind;
        var tools = GoodKinds.ToolsFor(kind.Tool);
        var rack = ToolNeeds.Of(world, place, tools[^1]);

        // The picture is the best tool that is here. With none, it is the one that people can make at once.
        var shown = tools.FirstOrDefault(tool => ToolNeeds.Of(world, place, tool).Has > 0, tools.First(tool => GoodKinds.Of(tool).Tool!.IsByHand));
        var room = Math.Max(kind.Jobs, rack.Has);
        return new(shown, texts[$"good.{shown}"], rack.Has, room, room)
        {
            IsMissing = rack.Lacks > 0,
            Count = $"{rack.Has}/{room}",
            State = texts["goal.here", rack.Has],
            Note = string.Join('\n', new[] { Next(world, texts, place, rack), Better(texts, kind.Tool, rack.Has == 0 ? Good.None : shown, tool => CanCome(world, tool)) }.Where(text => text.Length > 0)),
        };
    }

    /// <summary>Where the missing tool is now. It is empty when nobody lacks one.</summary>
    public static string Next(World world, Texts texts, Entity place, ToolRack rack)
    {
        if (rack.Lacks == 0)
        {
            return "";
        }
        var use = world.Get<Building>(place).Kind.Tool;
        var errands = world.All<Errand>().Where(item => item.Component.To == place.Id && ToolRules.UseOf(item.Component.Good) == use).Select(item => item.Component.Kind).ToArray();
        return texts[errands.Contains(ErrandKind.MakeTool) ? "tools.by-hand"
            : errands.Contains(ErrandKind.Haul) ? "tools.on-the-way"
            : world.Ours<Making>().Any(item => ToolRules.UseOf(item.Component.Good) == use) ? "tools.at-bench"
            : world.Ours<Building>().Any(item => item.Component.Role == Role.Tools && Storage.IsReady(world, item.Entity)) ? "tools.lacks"
            : "tools.lacks-bench"];
    }

    /// <summary>What the next better tool brings, such as "With stone axes: more than twice as fast". The numbers are the ones of the rules.</summary>
    /// <param name="texts">The words.</param>
    /// <param name="use">The work.</param>
    /// <param name="now">The tool of today.</param>
    /// <param name="canCome">Only such a tool counts. Without it, all do.</param>
    public static string Better(Texts texts, ToolUse use, Good now, Func<Good, bool>? canCome = null)
    {
        var speed = ToolRules.Speed(now, use);
        var next = GoodKinds.ToolsFor(use).Where(tool => ToolRules.Speed(tool, use) > speed && canCome?.Invoke(tool) != false).OrderBy(tool => ToolRules.Speed(tool, use)).FirstOrDefault(Good.None);
        return next == Good.None ? "" : texts["tools.better", texts[$"good.{next}"], Faster(texts, ToolRules.Speed(next, use) * 100 / speed)];
    }

    // A village must not read of iron before it can build a smithy, and a land with no ore never.
    private static bool CanCome(World world, Good tool) => world.Ours<Stock>().Any(item => item.Component.Held[tool] > 0)
        || Culture.PeopleOf(world) is var people && people.Buildings.Any(type => people.Of(type).Makes(tool) && StageRules.LandGives(world, type) && KnowledgeRules.Check(world, new(type), Ownership.FirstCity) == Refusal.None);

    private static string Faster(Texts texts, int percent) => percent > 200 ? texts["tools.twice"] : texts["tools.faster", percent - 100];
}
