using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Work;

/// <summary>The tool that somebody with nothing better to do makes by hand.</summary>
internal sealed partial class TaskBoard
{
    private bool _hasFirstPick;

    /// <summary>
    /// A new city has an axe and no pick. The first person with nothing to do makes one for the quarry that comes, so a new
    /// player sees from the first minute that people make tools. The answer is null when nobody has to make it.
    /// </summary>
    public Errand? FirstPick(Entity person)
    {
        if (_hasFirstPick || _stores.Count == 0 || _world.Get<Hands>(person) != Hands.Empty)
        {
            return null;
        }
        _hasFirstPick = true;
        foreach (var (_, building) in Ownership.All<Building>(_world, _city))
        {
            // With a quarry its workers make their own, and a bench makes all. It also keeps the search below out of a large city.
            if (building.Role is Role.Stone or Role.Blocks or Role.Tools)
            {
                return null;
            }
        }
        return Has(ToolUse.Axe) && !Has(ToolUse.Pick) && Supply.Spare(_world, _city, Good.Stone) > 0
            && !Ownership.All<Errand>(_world, _city).Any(item => item.Component.Kind == ErrandKind.MakeTool && ToolRules.UseOf(item.Component.Good) == ToolUse.Pick)
            && ToolWork.ByHand(_world, _ways, _ledger, _foraging, _stores[0], _city, ToolUse.Pick) is { } make ? Promise(make, person) : null;
    }

    private bool Has(ToolUse use) => GoodKinds.ToolsFor(use).Any(tool => Storage.Owned(_world, _city, tool) > 0);
}
