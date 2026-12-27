using Terra.Sim.Goods;

namespace Terra.Sim.Work;

/// <summary>The workplace of a person.</summary>
/// <param name="Workplace">The number of the entity of the building.</param>
/// <param name="ByOrder">The player chose it. So the person leaves it only for something urgent, such as food.</param>
/// <param name="IsFixed">The player locked the person in it, also when the person took it alone. Nothing takes it away.</param>
/// <param name="Until">The person stays at least to this tick. It is for an order in a time when something urgent is short already.</param>
public sealed record Job(int Workplace, bool ByOrder, bool IsFixed = false, long Until = 0)
{
    // The text of the state hash. A job with no order has the same one as before the locks, so a test proves that a city
    // with no order of the player lives as before.
    public override string ToString() =>
        $"Job {{ Workplace = {Workplace}, ByOrder = {ByOrder}{(IsFixed ? ", IsFixed = True" : "")}{(Until == 0 ? "" : $", Until = {Until}")} }}";
}

/// <summary>What is so short that a person leaves the job that the player gave.</summary>
public enum Urgency : byte
{
    None,
    Food,
    Wood,
}

/// <summary>The player controls this body directly. The automatic plan does not touch it.</summary>
public sealed record Controlled;

public enum ErrandKind : byte
{
    /// <summary>Take goods at one place and put them in another one.</summary>
    Haul,
    Build,
    Chop,
    Craft,
    Sow,
    Harvest,

    /// <summary>Take what a wild source gives, until the hands are full.</summary>
    Gather,

    /// <summary>Go near a wild herd, throw, and bring the meat home.</summary>
    Hunt,
    Demolish,

    /// <summary>Fetch a log or a stone, and make a simple tool of it by hand.</summary>
    MakeTool,

    /// <summary>Sit in a lesson of a school.</summary>
    Learn,

    /// <summary>Practice with weapons in a training ground.</summary>
    Train,

    /// <summary>Lead the sheep of a sheepfold to the grass and home.</summary>
    Herd,

    /// <summary>Stand behind the table of a store or a market, and sell to families.</summary>
    Sell,

    /// <summary>Bring an empty cart home. The target is its building.</summary>
    Park,

    /// <summary>Go to a grave and stand there for a moment.</summary>
    Mourn,

    /// <summary>The keeper of a home fetches several goods for the family in one basket.</summary>
    Fetch,

    // For the body, and not for the work.

    /// <summary>Take food at one place and eat it.</summary>
    Eat,

    /// <summary>Drink at a well, or at the river when the target is 0.</summary>
    Drink,

    /// <summary>Sleep at home, or on the ground when the target is 0.</summary>
    Sleep,

    /// <summary>Sit at the fire at home.</summary>
    Warm,

    /// <summary>Take warm clothes at one place and put them on.</summary>
    Dress,
}

/// <summary>Why a family takes something from the land for its own home, and not from a store.</summary>
public enum OwnReason : byte
{
    None,

    /// <summary>The land needs less time, also when the store asks for nothing.</summary>
    StoreIsFar,

    /// <summary>No store and no workplace of the city has any.</summary>
    NothingInStores,

    /// <summary>The family cannot pay for it, and nobody is cold or hungry yet.</summary>
    EmptyPurse,

    /// <summary>The coins are worth more to the family than the time.</summary>
    SavesCoins,
}

/// <summary>
/// What a person tries to do now, in several actions. It is also the reservation: nobody else plans with the same
/// goods, room, tree or plot. When the errand goes away, for any reason, the reservation goes with it.
/// </summary>
/// <param name="Kind">The kind of errand.</param>
/// <param name="To">The entity where the work is, or where the goods go.</param>
/// <param name="From">For a haul or a meal: where the goods are, or 0 when they are already in the hands. For a canal: where the spade is. For a new tool: where its material is. For a hunt by order: where the spear is.</param>
/// <param name="Good">For a haul, a meal or a tool. For a tree: wood, when the same person then carries the first load of it.</param>
/// <param name="Amount">For a haul or a meal: the units. For work for the own home: the units that it gets.</param>
/// <param name="By">For a haul: the cart that carries the goods, or 0 for the hands. With no From, the goods are on the cart already.</param>
public sealed record Errand(ErrandKind Kind, int To, int From = 0, Good Good = Good.None, int Amount = 0, int By = 0)
{
    /// <summary>For a walk with the basket: all goods of it. <see cref="Good"/> is the one that started the walk.</summary>
    public Amounts? List { get; init; }

    /// <summary>The own home, when somebody cuts, gathers or hunts only for it, or 0. The city does not pay for such work.</summary>
    public int ForHome { get; init; }

    /// <summary>Why the family does it alone.</summary>
    public OwnReason Why { get; init; }

    // The text of the state hash. It names the cart only when there is one, so work by hand has the same hash as before.
    public override string ToString() =>
        $"Errand {{ Kind = {Kind}, To = {To}, From = {From}, Good = {Good}, Amount = {Amount}{(By == 0 ? "" : $", By = {By}")}{(List is null ? "" : $", List = {List}")}{(ForHome == 0 ? "" : $", ForHome = {ForHome}, Why = {Why}")} }}";
}
