using Terra.Game.Goods;
using Terra.Game.People;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>What the body of a person shows for each work: the motion, the tool and the load.</summary>
internal static class Motions
{
    /// <summary>What the body does at each work. Without an axe, a person hits the tree with a stone.</summary>
    public static Move Of(Deed deed, bool hasNoAxe = false) => deed switch
    {
        Deed.Chop when hasNoAxe => Move.Hammer,
        Deed.Chop => Move.Chop,
        Deed.Build or Deed.Demolish => Move.Hammer,
        Deed.Sow => Move.Sow,
        Deed.Harvest or Deed.Shear => Move.Harvest,
        Deed.Gather => Move.Gather,
        Deed.Dig => Move.DigStone,
        Deed.Grind => Move.Grind,

        // Both hands move a blade along the wood, to and fro.
        Deed.Bake or Deed.Weave or Deed.Carve => Move.Knead,
        Deed.DrawWater => Move.DrawWater,
        Deed.Teach => Move.Talk,
        Deed.Learn => Move.Sit,
        Deed.Take or Deed.Drink => Move.Take,
        Deed.Put or Deed.Kindle or Deed.Dress => Move.Put,
        Deed.Sleep => Move.Sleep,
        Deed.Train => Move.Ready,
        Deed.Browse => Move.Browse,
        Deed.Pray => Move.Pray,
        Deed.Talk => Move.Talk,
        Deed.Play => Move.Cheer,
        _ => Move.Idle,
    };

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
        if (DeedOf(world, person) == Deed.Train)
        {
            return Tool.TrainingSword;
        }
        if (hands.Weapon is Good.Sword or Good.Spear)
        {
            return hands.Weapon == Good.Sword ? Tool.Gladius : Tool.Spear;
        }
        if (motion == Move.Harvest && !hands.HasTool && DeedOf(world, person) == Deed.Harvest)
        {
            // The hands pull the grain, and this is slow too. The shears for the wool are always there.
            return Tool.None;
        }
        var home = hands.HasTool ? PersonWords.ToolOf(world, person.Id) : null;
        if (home is null && (!hands.HasTool || motion is Move.Chop or Move.DigStone or Move.Harvest))
        {
            // A tool from a store is what the work needs.
            return motion switch { Move.Chop => Tool.Axe, Move.DigStone => Tool.Pick, Move.Harvest => Tool.Sickle, _ => Tool.None };
        }
        return (home is { } type ? BuildingKinds.RoleOf(type) : Role.None) switch
        {
            Role.Stone => Tool.Pick,
            Role.Farm => motion == Move.Harvest ? Tool.Sickle : motion == Move.Sow ? Tool.None : Tool.Hoe,
            Role.Wood => Tool.Axe,
            _ => Tool.Hammer,
        };
    }

    /// <summary>The hands have no tool. The work is slow then, and the picture shows why.</summary>
    public static bool HasNoAxe(SimWorld world, int person) => !(world.TryGet<Hands>(new(person), out var hands) && hands.HasTool);

    /// <summary>The person cuts a tree with a stone in the hand.</summary>
    public static bool HasStone(SimWorld world, Entity person) =>
        DeedOf(world, person) == Deed.Chop && HasNoAxe(world, person.Id);

    private static Deed? DeedOf(SimWorld world, Entity person) => world.TryGet<Doing>(person, out var doing) ? doing.Act.Deed : null;

    /// <summary>What the arms carry.</summary>
    public static Load LoadOf(Good good, Civilization people) => good == Good.None ? Load.None : GoodLooks.Of(good, people).Load;
}
