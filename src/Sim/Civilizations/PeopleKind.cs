using System.Collections;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Pastimes;
using Terra.Sim.Transport;

namespace Terra.Sim.Civilizations;

/// <summary>
/// What a people builds. An entry can change the shared row of <see cref="BuildingKinds"/>: the site, the cost, the jobs
/// or the recipe. A building that is not here does not exist for them.
/// </summary>
public sealed class BuildingList : IEnumerable<BuildingType>
{
    private readonly Dictionary<BuildingType, BuildingKind> _kinds = [];

    public void Add(BuildingType type) => _kinds.Add(type, BuildingKinds.Shared(type));

    public void Add(BuildingType type, Func<BuildingKind, BuildingKind> change) => _kinds.Add(type, change(BuildingKinds.Shared(type)));

    public IEnumerator<BuildingType> GetEnumerator() => _kinds.Keys.Order().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    internal BuildingKind? Find(BuildingType type) => _kinds.GetValueOrDefault(type);
}

/// <summary>
/// The first village of a city: its people, its homes, its field and its goods. The homes, the store and the farm are always the
/// simplest ones of the people.
/// </summary>
/// <param name="inTheStore">The goods in the first store.</param>
public sealed class FirstVillage(Amounts inTheStore)
{
    public Amounts InTheStore => inTheStore;

    /// <summary>The adults. The first four are two couples.</summary>
    public int Adults { get; init; } = 10;

    /// <summary>The children belong to the couples in turns.</summary>
    public int Children { get; init; } = 4;

    public int Homes { get; init; } = 3;

    /// <summary>The plots of the first field.</summary>
    public int Plots { get; init; } = 40;
}

/// <summary>One people as the rules see it. It is data: its look and its words are in <c>Terra.Play.Civilizations</c>.</summary>
public sealed class PeopleKind
{
    // One row for each building, so that a question in the middle of a tick makes no new record.
    private readonly BuildingKind[] _kinds;
    private readonly bool[] _builds;
    private readonly BookRow?[] _rows;

    // The buildings of each role, and for a role that they lack an empty list.
    private readonly IReadOnlyList<BuildingType>[] _roles;

    // The chain of each good. Each one is made at the first question.
    private readonly List<BuildingType>?[] _makers = new List<BuildingType>?[Enum.GetValues<Good>().Length];

    // The rows of a bridge, one for each length.
    private readonly BuildingKind[]?[] _long;

    /// <param name="buildings">Everything that these people build.</param>
    /// <param name="towns">The names of the towns that can be a neighbor.</param>
    /// <param name="book">How they learn each piece that they can find alone.</param>
    /// <param name="carriers">The carts, animals and boats that they have. With none, people carry everything by hand.</param>
    public PeopleKind(BuildingList buildings, IReadOnlyList<string> towns, IReadOnlyList<BookRow> book, params IReadOnlyList<CarrierType> carriers)
    {
        var types = Enum.GetValues<BuildingType>();
        _builds = [.. types.Select(type => buildings.Find(type) is not null)];
        _kinds = [.. types.Select(type => buildings.Find(type) ?? BuildingKinds.Shared(type))];
        _long = [.. _kinds.Select(kind => kind.Deck is { } deck
            ? Enumerable.Range(1, deck.Most + (2 * deck.Ramp)).Select(kind.Along).ToArray()
            : null)];
        (Buildings, Towns, Book, Carriers) = ([.. buildings], towns, book, carriers);
        _roles = [.. Enum.GetValues<Role>().Select(role => (BuildingType[])[.. Buildings.Where(type => BuildingKinds.RoleOf(type) == role).OrderBy(type => Of(type).Keeps.Count > 0).ThenBy(type => Of(type).Stage)])];
        _rows = [.. Enum.GetValues<Piece>().Select(piece => book.SingleOrDefault(row => row.Piece == piece))];
        FoodChain = BestChain();
    }

    // For each stage and each good. The stages of a people come after the constructor.
    private int[][]? _most;

    /// <summary>In the order of the types.</summary>
    public IReadOnlyList<BuildingType> Buildings { get; }

    public IReadOnlyList<string> Towns { get; }

    public IReadOnlyList<CarrierType> Carriers { get; }

    /// <summary>What they can find alone. A piece that is not here comes only from another city.</summary>
    public IReadOnlyList<BookRow> Book { get; }

    /// <summary>
    /// The steps from the first huts to a city. Each of their buildings comes with one of them. The number of a step is its place
    /// in this list.
    /// </summary>
    public IReadOnlyList<CityStage> Stages { get; init; } = CityStage.Shared;

    /// <summary>
    /// The first village. Without a row of its own, a people has stone for a well and for the way from the grain to the
    /// bread, also on a land where nobody finds a place for a quarry. The tools are the least that starts the work: people make
    /// all others. A good that they cannot use stays away.
    /// </summary>
    public FirstVillage Start { get; init; } = new(Amounts.Of(
        (Good.Wood, 24), (Good.Stone, 24), (Good.Grain, 24), (Good.Bread, 60), (Good.StoneAxe, 1), (Good.WoodFieldTools, 2)));

    /// <summary>What a family with savings buys, one after another. The first one that it lacks comes first.</summary>
    public IReadOnlyList<Good> Comforts { get; init; } = [Good.Pot, Good.Clothes, Good.Meat];

    /// <summary>Where they go in their free time.</summary>
    public IReadOnlyList<Pastime> Pastimes { get; init; } = PastimeKinds.Shared;

    /// <summary>
    /// The work between the field and the meal, such as the farm, the mill and the kitchen. The last one makes the food. The well is
    /// not one of them, because each city needs it for its people.
    /// </summary>
    public IReadOnlyList<Role> FoodChain { get; private set; }

    // The buildings that do the work of the food chain. A vineyard is a farm too, and it feeds nobody.
    private readonly bool[] _food = new bool[Enum.GetValues<BuildingType>().Length];

    /// <summary>It does a step between the field and the meal.</summary>
    public bool MakesFood(BuildingType type) => _food[(int)type];

    /// <summary>The table of the peoples says it once, because the row of a good names the peoples who grow it.</summary>
    internal void Grow(Good crop)
    {
        // A farm for something else, such as a vineyard, keeps its own crop.
        var usual = BuildingKinds.Shared(BuildingKinds.Simplest(Role.Farm)).Gathers;
        foreach (var farm in Enum.GetValues<BuildingType>().Where(type => BuildingKinds.RoleOf(type) == Role.Farm && Of(type).Gathers == usual))
        {
            _kinds[(int)farm] = Of(farm) with { Gathers = crop };
        }
        Array.Clear(_makers);
        FoodChain = BestChain();
    }

    /// <summary>How they learn the piece, or null when they cannot find it alone.</summary>
    public BookRow? Row(Piece piece) => _rows[(int)piece];

    public bool Builds(BuildingType type) => _builds[(int)type];

    /// <summary>Their buildings for this role, the simplest first. The special stores come after the general ones. Empty when they have none.</summary>
    public IReadOnlyList<BuildingType> All(Role role) => _roles[(int)role];

    /// <summary>
    /// The simplest building for this role. When they have none, it is the one of the shared table, and <see cref="Builds"/>
    /// says no to it.
    /// </summary>
    public BuildingType First(Role role) => All(role) is [var first, ..] ? first : BuildingKinds.Simplest(role);

    // A search for a place asks this thousands of times, so each answer is made once.
    private int[]? _stageOfType;
    private int[]? _stageOfRole;

    /// <summary>The number of the stage that brings this building. See <see cref="StageRules"/> for a city on its land.</summary>
    internal int StageOf(BuildingType type) => (_stageOfType ??= [.. Enum.GetValues<BuildingType>().Select(each => FirstStage(type => type == each))])[(int)type];

    /// <summary>The first stage with a building of this role.</summary>
    internal int StageOf(Role role) => (_stageOfRole ??= [.. Enum.GetValues<Role>().Select(each => FirstStage(type => BuildingKinds.RoleOf(type) == each))])[(int)role];

    private int FirstStage(Func<BuildingType, bool> isWanted) => Stages.Index().FirstOrDefault(stage => stage.Item.Buildings.Any(isWanted)).Index;

    /// <summary>
    /// The buildings that do the same work as this one, the simplest first: the same role and the same good. A special store is no better
    /// general one, because it keeps other goods. All arms are one
    /// kind of work, because a better place makes better ones.
    /// </summary>
    public IEnumerable<BuildingType> Alike(BuildingType type) => All(BuildingKinds.RoleOf(type))
        .Where(other => Of(other).Gathers == Of(type).Gathers && Of(other).Keeps.SequenceEqual(Of(type).Keeps) && (Of(type).Drill is not null || IsSameCraft(Of(other), Of(type))));

    // A better workshop makes all that the simple one makes, and sometimes more: a smithy takes the place of a tool bench.
    private static bool IsSameCraft(BuildingKind one, BuildingKind other) => (one.Recipes.Count == 0) == (other.Recipes.Count == 0)
        && (one.Recipes.All(recipe => other.Makes(recipe.Out) || recipe.Out == Good.None) || other.Recipes.All(recipe => one.Makes(recipe.Out) || recipe.Out == Good.None));

    /// <summary>
    /// The numbers of a building as these people make it. For one that they never build, it is the shared row, so that a
    /// plan on the screen still has a size when the rules refuse it.
    /// </summary>
    public BuildingKind Of(BuildingType type) => _kinds[(int)type];

    /// <summary>The same for a building of this length. One that is too long has the numbers of the longest.</summary>
    public BuildingKind Of(BuildingType type, int length) =>
        length > 0 && _long[(int)type] is { } rows ? rows[Math.Min(length, rows.Length) - 1] : _kinds[(int)type];

    /// <summary>The simplest workplace that makes the good, or null.</summary>
    public BuildingType? Maker(Good good) => Buildings.OrderBy(type => Of(type).Stage).Select(type => (BuildingType?)type).FirstOrDefault(type => Of(type!.Value).Makes(good));

    /// <summary>The makers of the good and of all that it needs, the first work first. Empty when these people cannot make it.</summary>
    public IReadOnlyList<BuildingType> Makers(Good good) => _makers[(int)good] ??= Chain(good);

    /// <summary>They eat, drink or wear it, work with it or build with it. The flour of another people is worth nothing to them.</summary>
    public bool Uses(Good good) => good == Good.Water || GoodKinds.IsTool(good) || GoodKinds.Of(good).Meal is not null
        || (GoodKinds.Of(good) is { IsWorn: true } or { Home: HomeUse.Kept } && Maker(good) is not null)
        || Buildings.Any(type => Of(type) is var kind && (kind.Cost[good] > 0 || kind.In[good] > 0));

    /// <summary>The most units of the good that one of their buildings takes, up to this stage.</summary>
    internal int MostCost(Good good, int stage) => (_most ??= [.. Stages.Select((_, last) => (int[])[.. Enum.GetValues<Good>()
        .Select(each => Buildings.Where(type => StageOf(type) <= last).Select(type => Of(type).Cost[each]).DefaultIfEmpty().Max())])])[stage][(int)good];

    // The best food that these people make from the field on. Bread is no help when nobody grows its grain.
    private List<Role> BestChain()
    {
        var chain = GoodKinds.Foods.Select(Chain).FirstOrDefault(chain => chain.Any(type => BuildingKinds.RoleOf(type) == Role.Farm)) ?? [];
        Array.Clear(_food);
        foreach (var type in chain.SelectMany(Alike))
        {
            _food[(int)type] = true;
        }
        return [.. chain.Select(BuildingKinds.RoleOf).Distinct()];
    }

    private List<BuildingType> Chain(Good good)
    {
        List<BuildingType> chain = [];
        List<Good> seen = [Good.Water];
        void Follow(Good wanted)
        {
            if (seen.Contains(wanted) || Maker(wanted) is not { } maker)
            {
                return;
            }
            seen.Add(wanted);
            foreach (var need in GoodKinds.All)
            {
                if (Of(maker).RecipeFor(wanted)?.In[need] > 0)
                {
                    Follow(need);
                }
            }
            chain.Add(maker);
        }
        Follow(good);
        return chain;
    }
}
