using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Actions;

/// <summary>What a body can do. The automatic plan, an order and direct control all use the same list.</summary>
public enum Deed : byte
{
    Wait,
    Walk,
    Enter,

    /// <summary>Straight to a place, for a body under direct control.</summary>
    Stride,
    Take,
    Put,

    /// <summary>Takes the poles of a cart. From then on, a walk pulls it, and a take or a put moves its load.</summary>
    TakePoles,
    LetGo,

    // The movements of combat. The place of the act gives the direction.
    Strike,

    /// <summary>Holds the shield up.</summary>
    Guard,

    /// <summary>A quick step out of the way.</summary>
    Dodge,
    Chop,
    Build,
    Sow,
    Harvest,

    /// <summary>Takes a thing of the land by hand: berries, straw or small stones.</summary>
    Gather,

    /// <summary>Throws a spear at a wild animal, or a stone at a small one.</summary>
    Throw,

    /// <summary>Makes a simple tool from what is in the hands, at any place.</summary>
    MakeTool,
    Dig,
    Grind,
    Bake,
    DrawWater,
    Demolish,

    /// <summary>Gives a lesson in a school.</summary>
    Teach,

    /// <summary>Sits in a lesson.</summary>
    Learn,
    Shear,
    Weave,

    /// <summary>Makes a thing of wood by hand at a bench, such as the shaft of a spear.</summary>
    Carve,

    /// <summary>Forms a pot from clay with both hands.</summary>
    Shape,

    /// <summary>Watches the sheep on the grass. The target is the sheepfold, and the person stands near the flock.</summary>
    Herd,

    /// <summary>Practices with weapons in a training ground.</summary>
    Train,

    /// <summary>Stands before a grave.</summary>
    Mourn,

    // What the body needs. They come after the work: the order is part of the rules.
    Eat,
    Drink,
    Sleep,

    /// <summary>Puts a log into the fire at home.</summary>
    Kindle,

    /// <summary>Puts on the warm clothes that are in the hands.</summary>
    Dress,

    /// <summary>Fills a jar at a well or at the river, for the pot at home.</summary>
    Fill,

    /// <summary>Cooks a meal for the family at the fire at home.</summary>
    Cook,

    // What people do for pleasure. They come after the body, for the same reason.

    /// <summary>Looks at the goods of a market, or shows them.</summary>
    Browse,
    Pray,

    /// <summary>Talks with the people around a place.</summary>
    Talk,

    /// <summary>A child runs and jumps around a place.</summary>
    Play,

    /// <summary>Cheers with the others around a place, on the evening of a new stage.</summary>
    Celebrate,

    /// <summary>Sits at the fire at home.</summary>
    Rest,
}

/// <summary>One small action. Use the methods to make one: each deed uses only some of the values.</summary>
/// <param name="Deed">The kind of action.</param>
/// <param name="Target">The number of an entity, or 0.</param>
/// <param name="Good">For take and put.</param>
/// <param name="Amount">For take and put: the units. For wait, guard and all pleasures: the ticks. For a strike: the <see cref="Combat.Attack"/>.</param>
/// <param name="Place">For a walk or a stride to a place. For combat: the direction, as a place that the person looks at.</param>
public sealed record Act(Deed Deed, int Target = 0, Good Good = Good.None, int Amount = 0, Position? Place = null)
{
    public static Act Wait(int ticks) => new(Deed.Wait, Amount: ticks);

    public static Act WalkTo(Position place) => new(Deed.Walk, Place: place);

    /// <summary>Straight, with no search for a way. Only a body under direct control does it.</summary>
    public static Act StrideTo(Position place) => new(Deed.Stride, Place: place);

    /// <summary>To the entrance of a building, or next to a tree, a pile or a plot.</summary>
    public static Act WalkTo(Entity target) => new(Deed.Walk, target.Id);

    /// <summary>From the entrance to a place inside.</summary>
    public static Act Enter(Entity building) => new(Deed.Enter, building.Id);

    public static Act TakePoles(Entity cart) => new(Deed.TakePoles, cart.Id);

    public static Act LetGo() => new(Deed.LetGo);

    public static Act Take(Entity from, Good good, int amount) => new(Deed.Take, from.Id, good, amount);

    public static Act Put(Entity into, Good good, int amount) => new(Deed.Put, into.Id, good, amount);

    /// <summary>Puts goods on the ground.</summary>
    public static Act Drop(Good good, int amount) => new(Deed.Put, 0, good, amount);

    /// <summary>
    /// A blow or a shot toward a place. With a target, it hits this person or an enemy. Without one, it hits any stranger.
    /// </summary>
    public static Act Strike(Combat.Attack attack, Position toward, Entity target = default) =>
        new(Deed.Strike, target.Id, Amount: (int)attack, Place: toward);

    /// <summary>Holds the shield toward a place.</summary>
    public static Act Guard(Position toward, int ticks) => new(Deed.Guard, Amount: ticks, Place: toward);

    public static Act Dodge(Position toward) => new(Deed.Dodge, Place: toward);

    /// <summary>Makes the tool from the load in the hands.</summary>
    public static Act MakeTool(Good tool) => new(Deed.MakeTool, Good: tool, Amount: 1);

    /// <summary>
    /// Throws at an animal of the herd. With a number, it is this one. Else it is the one that is nearest to the place, or to the person.
    /// </summary>
    public static Act Throw(Entity herd, int? animal = null, Position? toward = null) => new(Deed.Throw, herd.Id, Amount: animal + 1 ?? 0, Place: toward);

    /// <summary>Some time at a market, in a temple or at the own fire.</summary>
    public static Act Visit(Deed deed, Entity building, int ticks) => new(deed, building.Id, Amount: ticks);

    /// <summary>Talks with the people around a place, plays there, or celebrates.</summary>
    public static Act Meet(Deed deed, Position middle, int ticks) => new(deed, Amount: ticks, Place: middle);

    /// <summary>Work on a tree, a site, a plot or in a workshop.</summary>
    public static Act Work(Deed deed, Entity on) => new(deed, on.Id);
}

/// <summary>
/// The player sent this person to a place. The person stays there for some time after the walk, and then works again.
/// </summary>
/// <param name="Until">The tick of the end, or 0 during the walk.</param>
public sealed record Stay(long Until);

/// <summary>The action of a person at this moment. A person without it is free for the next action.</summary>
/// <param name="Act">The action.</param>
/// <param name="Since">The tick of the start.</param>
/// <param name="Until">The tick of the end, or 0 if the end depends on the way or on the work.</param>
public sealed record Doing(Act Act, long Since, long Until);
