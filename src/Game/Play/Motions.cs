using Terra.Game.Goods;
using Terra.Game.People;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>What the body of a person shows for each work: the motion, the tool and the load.</summary>
internal static class Motions
{
    /// <summary>What the body does at each work. Without an axe, a person hits the tree with a stone.</summary>
    public static Move Of(Deed deed, bool hasNoTool = false) => deed switch
    {
        Deed.Chop when hasNoTool => Move.Hammer,
        Deed.Chop => Move.Chop,
        Deed.Build or Deed.Demolish => Move.Hammer,
        Deed.Sow => Move.Sow,
        Deed.Harvest or Deed.Shear => Move.Harvest,
        Deed.Gather => Move.Gather,
        Deed.Throw => Move.Throw,
        Deed.Dig => Move.DigStone,
        Deed.Grind => Move.Grind,

        // Both hands move a blade along the wood, to and fro, or the spoon in the pot.
        Deed.Bake or Deed.Cook or Deed.Weave or Deed.Carve or Deed.MakeTool or Deed.Shape => Move.Knead,
        Deed.DrawWater => Move.DrawWater,
        Deed.Teach => Move.Talk,
        Deed.Learn => Move.Sit,
        Deed.Take or Deed.Drink or Deed.Fill => Move.Take,
        Deed.Put or Deed.Kindle or Deed.Dress => Move.Put,
        Deed.Sleep => Move.Sleep,
        Deed.Train => Move.Ready,
        Deed.Browse => Move.Browse,
        Deed.Pray => Move.Pray,
        Deed.Talk => Move.Talk,
        Deed.Play or Deed.Celebrate => Move.Cheer,
        _ => Move.Idle,
    };

    private static readonly Dictionary<Good, Tool> ArmTool = new() { [Good.Sword] = Tool.Gladius, [Good.Spear] = Tool.Spear, [Good.HardenedSpear] = Tool.WoodSpear };

    /// <summary>The tool in the right hand at this motion.</summary>
    public static Tool ToolOf(SimWorld world, Entity person, Move motion)
    {
        if (motion is Move.Stroke or Move.StrokeLow or Move.Gather)
        {
            return Tool.None;
        }
        var hands = world.Get<Hands>(person);
        if (motion == Move.Hammer)
        {
            return HasStone(world, person) ? Tool.Stone : Tool.Hammer;
        }
        if (ArmTool.TryGetValue(hands.Weapon, out var arm))
        {
            return arm;
        }
        if (DeedOf(world, person) == Deed.Train)
        {
            // Only who has no weapon in the hands takes a wooden one of the place.
            return Tool.TrainingSword;
        }
        if (motion == Move.Harvest && DeedOf(world, person) == Deed.Shear)
        {
            // The shears are always at the sheepfold.
            return Tool.Sickle;
        }
        return hands.Tool switch
        {
            // Without a pick, a stone breaks the stone. In the grain, bare hands pull.
            Good.None => motion == Move.DigStone || (motion == Move.Throw && DeedOf(world, person) == Deed.Throw) ? Tool.Stone : Tool.None,
            Good.StoneAxe => Tool.Axe,
            Good.StonePick => Tool.Pick,
            Good.WoodSpade => Tool.Spade,
            Good.MetalAxe => Tool.IronAxe,
            Good.MetalPick => Tool.IronPick,
            Good.MetalSpade => Tool.IronSpade,
            Good.WoodFieldTools or Good.StoneFieldTools or Good.MetalFieldTools when motion == Move.Sow => Tool.None,
            Good.WoodFieldTools => motion == Move.Harvest ? Tool.WoodSickle : Tool.WoodHoe,
            Good.StoneFieldTools => motion == Move.Harvest ? Tool.Sickle : Tool.Hoe,
            Good.MetalFieldTools => motion == Move.Harvest ? Tool.IronSickle : Tool.IronHoe,
            Good.WoodSpear => Tool.WoodSpear,
            Good.StoneSpear => Tool.StoneSpear,
            _ => Tool.None,
        };
    }

    /// <summary>The hands do not have the tool for this work. The work is slow then, and the picture shows why.</summary>
    public static bool HasNo(SimWorld world, int person, ToolUse use) => !(world.TryGet<Hands>(new(person), out var hands) && ToolRules.UseOf(hands.Tool) == use);

    /// <summary>The person cuts a tree with a stone in the hand.</summary>
    public static bool HasStone(SimWorld world, Entity person) =>
        DeedOf(world, person) == Deed.Chop && HasNo(world, person.Id, ToolUse.Axe);

    private static Deed? DeedOf(SimWorld world, Entity person) => world.TryGet<Doing>(person, out var doing) ? doing.Act.Deed : null;

    /// <summary>What the arms carry.</summary>
    public static Load LoadOf(Good good, Civilization people) => good == Good.None ? Load.None : GoodLooks.Of(good, people).Load;
}
