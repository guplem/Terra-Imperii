using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Herding;

namespace Terra.Sim.Buildings;

/// <summary>What a home gives.</summary>
/// <param name="Beds">The most people who live here.</param>
/// <param name="Comfort">What it adds to the mood. A family moves to a better home when it is free.</param>
public sealed record HomeKind(int Beds, int Comfort);

/// <summary>
/// What a building gives to the people who visit it. What they do there is a <see cref="Pastimes.Pastime"/>. A later building has
/// more places or gives more joy than a simple one of the same role.
/// </summary>
/// <param name="places">The most visitors at one time. The model has the same number of places.</param>
/// <param name="joy">What a visit adds to the mood, at most.</param>
public sealed class GuestKind(int places, int joy)
{
    public int Places => places;

    public int Joy => joy;

    /// <summary>The first places are for people who show something to the others, such as the sellers behind the stalls.</summary>
    public int Hosts { get; init; }
}

/// <summary>A place where people learn to fight, and the arms that it keeps.</summary>
/// <param name="places">The people who can practice at the same time.</param>
/// <param name="made">The units of each arm that the city wants for such a place. The builders make them, from what is left of its wood and stone.</param>
/// <param name="room">The most units of each arm. The player can ask for more than the city wants.</param>
public sealed class DrillKind(int places, Amounts made, Amounts room)
{
    public int Places => places;

    public Amounts Made => made;

    public Amounts Room => room;

    /// <summary>People practice with this arm, from the rack. With none, the place has wooden swords for it.</summary>
    public Good With { get; init; }

    /// <summary>Its arms are good enough to go to another city with them. All others only defend the own one.</summary>
    public bool SendsSoldiers { get; init; }
}

/// <summary>What the workers of a building make in it.</summary>
/// <param name="Deed">The work that a person does with the body.</param>
/// <param name="In">The goods for one batch. They go away when the batch is ready.</param>
/// <param name="Out">The goods of one batch.</param>
/// <param name="Amount">The number of units in one batch.</param>
/// <param name="Work">The work for one batch. An average adult does 100 in a tick.</param>
public sealed record Recipe(Deed Deed, Amounts In, Good Out, int Amount, int Work);

/// <summary>How people make a floor over the ground. The rules only count the work, and the screen shows it.</summary>
public enum DeckStyle : byte
{
    /// <summary>Logs and boards on piles.</summary>
    Logs,

    /// <summary>Round arches of stone on piers.</summary>
    Arches,
}

/// <summary>
/// A floor over the ground, such as the one of a bridge. The player drags it to its length, and its row gives the cost and
/// the work of one cell of the length. People come on it only at its two ends.
/// </summary>
/// <param name="Most">The most cells of water that it crosses.</param>
/// <param name="Ramp">The dry cells at each end, where the floor rises from the ground.</param>
/// <param name="Rise">How much its middle is over its ends, in thousandths of its length.</param>
/// <param name="BankRise">The largest difference of height between its ends, in millimetres.</param>
/// <param name="TakesWheels">Carts can use it too.</param>
public sealed record Deck(int Most, int Ramp, int Rise, int BankRise, bool TakesWheels)
{
    public DeckStyle Style { get; init; }
}

/// <summary>One row of the table of buildings.</summary>
/// <param name="Width">The cells along the front.</param>
/// <param name="Depth">The cells from the front to the back.</param>
/// <param name="Cost">The goods that carriers bring to the site.</param>
/// <param name="Work">The work to build it.</param>
/// <param name="MostRise">The largest difference of height under it, in millimetres.</param>
public sealed record BuildingKind(int Width, int Depth, Amounts Cost, int Work, int MostRise)
{
    /// <summary>The shared table gives it. It is the same for each people, because the plans and the screen ask before they know the builders.</summary>
    public Role Role { get; init; }

    /// <summary>
    /// How far the craft of the city is, from 1 to 5. In Rome: straw and mud, timber and clay, brick, cut stone and iron, the
    /// rich city. It is a label and opens nothing. It sorts the buildings of one role, the simplest first.
    /// </summary>
    public int Stage { get; init; }

    /// <summary>What it gives to its people, or null when nobody sleeps in it.</summary>
    public HomeKind? Home { get; init; }

    /// <summary>What it gives to its visitors, or null when nobody visits it.</summary>
    public GuestKind? Guests { get; init; }

    /// <summary>How people learn to fight in it, or null when nobody does.</summary>
    public DrillKind? Drill { get; init; }

    /// <summary>The homes within so many metres have it near, such as a temple. With 0, the distance does not count.</summary>
    public int Reach { get; init; }

    public int Jobs { get; init; }

    public Skill Skill { get; init; }

    /// <summary>The workers take a tool of this kind here. Without one, they work slowly.</summary>
    public ToolUse Tool { get; init; }

    public bool NeedsTool => Tool != ToolUse.None;

    /// <summary>What people can make in it. With several, the lines of the player or the city say what comes now: see <c>AskRules</c>.</summary>
    public IReadOnlyList<Recipe> Recipes
    {
        get => _recipes;
        init
        {
            _recipes = [.. value];
            In = GoodKinds.All.Aggregate(Amounts.Empty, (all, good) => all.With(good, value.Select(recipe => recipe.In[good]).DefaultIfEmpty().Max()));
        }
    }

    private readonly Recipe[] _recipes = [];

    /// <summary>
    /// The player or the city says what people make here, and how much of it. A place with arms is one of them also with a single
    /// recipe, because its people stop when the city has enough.
    /// </summary>
    public bool HasChoice => _recipes.Length > 1 || (_recipes.Length > 0 && Drill is not null);

    /// <summary>The one recipe, or null for a building with none or with a choice. <c>AskRules.Now</c> gives the one of this moment.</summary>
    public Recipe? Recipe => _recipes.Length == 1 && !HasChoice ? _recipes[0] : null;

    /// <summary>The materials for one batch. With several recipes, it is the most that one of them takes of each good.</summary>
    public Amounts In { get; private init; } = Amounts.Empty;

    /// <summary>How its people make this good, or null.</summary>
    public Recipe? RecipeFor(Good good)
    {
        foreach (var recipe in _recipes)
        {
            if (recipe.Out == good)
            {
                return recipe;
            }
        }
        return null;
    }

    /// <summary>Its people make the good in it, or bring it from the land.</summary>
    public bool Makes(Good good) => good != Good.None && (Gathers == good || RecipeFor(good) is not null);

    /// <summary>The building has no use on a land without this material in the ground. Nobody reads of it there.</summary>
    public Good LandNeeds { get; init; }

    /// <summary>The good that the workers bring here from outside, such as the grain of the fields.</summary>
    public Good Gathers { get; init; }

    /// <summary>The most units of each finished good. The work stops at this number.</summary>
    public int OutputLimit { get; init; }

    /// <summary>A workshop keeps the goods for this many batches. More of them make fewer walks when a batch takes little of a good.</summary>
    public int Batches { get; init; } = 4;

    /// <summary>For a farm: the most plots of its field.</summary>
    public int MostPlots { get; init; } = Farming.Farms.MostCells;

    /// <summary>For a store: the most units of each good.</summary>
    public int ShelfLimit { get; init; }

    /// <summary>For a store: the most units of a good that builders use. With 0, it is the same as for the others.</summary>
    public int BuildersShelfLimit { get; init; }

    /// <summary>For a special store: the kinds of goods that it keeps, and it takes no other ones. A general store has none here, and it takes all.</summary>
    public IReadOnlyList<GoodGroup> Keeps
    {
        get => _keeps;
        init => _keeps = [.. value];
    }

    private readonly GoodGroup[] _keeps = [];

    /// <summary>It is a store, and it has shelves for this good.</summary>
    public bool Stores(Good good) => ShelfLimit > 0 && (Keeps.Count == 0 ? GoodKinds.Of(good).Stored : Keeps.Contains(GoodKinds.Of(good).Shelf) && (GoodKinds.Of(good).Stored || GoodKinds.IsArm(good)));

    /// <summary>It is a store, and people can eat from it.</summary>
    public bool StoresFood => ShelfLimit > 0 && (Keeps.Count == 0 || Keeps.Contains(GoodGroup.Food));

    /// <summary>
    /// For a store: the most units of this good, before the city learns to count better. A place for logs is only free ground, but
    /// food needs a dry floor. In a general store, all tools share one rack.
    /// </summary>
    public int ShelfLimitOf(Good good) => !Stores(good) ? 0
        : Keeps.Count == 0 && GoodKinds.IsTool(good) ? Storage.ToolsOnARack
        : BuildersShelfLimit > 0 && GoodKinds.Of(good).Group == GoodGroup.Building ? BuildersShelfLimit : ShelfLimit;

    /// <summary>The food of the animals that live here, as much as fits.</summary>
    public Amounts Fodder { get; init; } = Amounts.Empty;

    /// <summary>For a market: the most units of each food on its tables. It is a store that sells to families, in a city that knows coins.</summary>
    public int Counter { get; init; }

    /// <summary>The work here needs a fire, and one log burns for so many ticks. With 0, there is no fire.</summary>
    public int LogTicks { get; init; }

    /// <summary>What a city with coins pays the people who work here. A place with work needs its own row.</summary>
    public Money.PayKind Pay { get; init; } = Money.PayKind.ForTime;

    /// <summary>
    /// What it takes out of the ground, or nothing. It stands only in a zone that has it. One material can give two goods, so
    /// for what its people make, ask its recipe.
    /// </summary>
    public Good Digs => Recipe is { Deed: Deed.Dig } recipe ? (DigsFrom == Good.None ? recipe.Out : DigsFrom) : Good.None;

    /// <summary>The material of its zone, when it has another name than what its people make from it.</summary>
    public Good DigsFrom { get; init; }

    /// <summary>The units of the material for one unit of the good.</summary>
    public int GroundForOne { get; init; } = 1;

    /// <summary>
    /// The back of it is rock. The middle of a body stays this far from the back side, in millimetres. A test compares it with the
    /// model. With 0, people walk everywhere in it.
    /// </summary>
    public int Rock { get; init; }

    /// <summary>People walk over it.</summary>
    public bool Open { get; init; }

    /// <summary>The floor that people walk on, when it is over the ground.</summary>
    public Deck? Deck { get; init; }

    /// <summary>The work to take it down, in thousandths of the work to build it.</summary>
    public int Down { get; init; } = 500;

    /// <summary>What the builders need only during the work, such as the wood below a new arch. It lies beside the ready building.</summary>
    public Amounts GivesBack { get; init; } = Amounts.Empty;

    /// <summary>What comes back when people take the building down: half of the goods that are still in it.</summary>
    public int Rest(Good good) => (Cost[good] - GivesBack[good]) / 2;

    /// <summary>The same row for a building of this length.</summary>
    internal BuildingKind Along(int length) => this with
    {
        Depth = length,
        Cost = Cost.Times(length),
        GivesBack = GivesBack.Times(length),
        Work = Work * length,
    };
}
