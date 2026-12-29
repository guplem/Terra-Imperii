using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Play.Direct;

/// <summary>The hands at a place where people practice with weapons.</summary>
public sealed partial class Handwork
{
    // Where people practice with an arm of the rack, to take it is the first step.
    private void Practice(Entity thing, BuildingKind kind)
    {
        if (!Drills.HasPlace(world, thing, _me))
        {
            var isFull = kind.Drill is { With: var arm } && (arm == Good.None || Drills.IsArmed(world, _me, thing) || Storage.Held(world, thing, arm) > 0);
            Explain(isFull ? texts["hand.Train.full"] : BuildingWords.Waits(world, texts, thing));
        }
        else if (Drills.IsArmed(world, _me, thing))
        {
            Work(thing, Deed.Train, texts["hand.Train"], true);
        }
        else
        {
            Offer(Act.Take(thing, kind.Drill!.With, 1), texts["hand.take-to-train", Units(kind.Drill.With, 1)]);
        }
    }
}
