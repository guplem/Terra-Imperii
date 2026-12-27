using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Direct;

// The tools of the body: what a better one brings, and what these hands can make.
public sealed partial class Handwork
{
    // With the best tool, there is nothing to say. With a simple one, the line says how much it already brings.
    private string WithTool(string key, ToolUse use, params object[] values)
    {
        var words = texts[key, values];
        if (use == ToolUse.None)
        {
            return words;
        }
        var tool = Hands.Tool;
        if (ToolRules.UseOf(tool) == use)
        {
            return texts["hand.fast", words, ToolRules.Speed(tool, use) / (float)ToolKind.BareHands, ToolWords.One(texts, tool)];
        }
        if (_tip.Length == 0 && !Hands.HasTool)
        {
            _tip = WhereIs(use);
            _lacks = use;
        }
        return texts["hand.slow", words, texts[$"tool.{use}"]];
    }

    // At any place, from the log or the stones in the hands.
    private void MakeTools(Position at)
    {
        foreach (var tool in GoodKinds.Tools.Where(tool => ActionRules.Check(world, _me, Act.MakeTool(tool), at) == Refusal.None))
        {
            _choices.Add(new(Act.MakeTool(tool), texts["hand.MakeTool", ToolWords.One(texts, tool)]));
        }
    }
}
