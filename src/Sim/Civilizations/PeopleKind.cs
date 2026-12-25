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

/// <summary>One people as the rules see it. It is data: its look and its words are in <c>Terra.Play.Civilizations</c>.</summary>
public sealed class PeopleKind
{
    // One row for each building, so that a question in the middle of a tick makes no new record.
    private readonly BuildingKind[] _kinds;
    private readonly bool[] _builds;
    private readonly BookRow?[] _rows;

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
        _rows = [.. Enum.GetValues<Piece>().Select(piece => book.SingleOrDefault(row => row.Piece == piece))];
        FoodChain = BestChain();
    }

    /// <summary>In the order of the types.</summary>
    public IReadOnlyList<BuildingType> Buildings { get; }

    public IReadOnlyList<string> Towns { get; }

    public IReadOnlyList<CarrierType> Carriers { get; }

    /// <summary>What they can find alone. A piece that is not here comes only from another city.</summary>
    public IReadOnlyList<BookRow> Book { get; }

    /// <summary>Where they go in their free time.</summary>
    public IReadOnlyList<Pastime> Pastimes { get; init; } = PastimeKinds.Shared;

    /// <summary>
    /// The workplaces between the field and the meal, such as the farm, the mill and the bakery. The last one makes the
    /// food. The well is not one of them, because each city needs it for its people.
    /// </summary>
    public IReadOnlyList<BuildingType> FoodChain { get; private set; }

    /// <summary>The table of the peoples says it once, because the row of a good names the peoples who grow it.</summary>
    internal void Grow(Good crop)
    {
        var farm = (int)BuildingType.Farm;
        if (_kinds[farm].Gathers == BuildingKinds.Shared(BuildingType.Farm).Gathers && _kinds[farm].Gathers != crop)
        {
            _kinds[farm] = _kinds[farm] with { Gathers = crop };
            Array.Clear(_makers);
            FoodChain = BestChain();
        }
    }

    /// <summary>How they learn the piece, or null when they cannot find it alone.</summary>
    public BookRow? Row(Piece piece) => _rows[(int)piece];

    public bool Builds(BuildingType type) => _builds[(int)type];

    /// <summary>
    /// The numbers of a building as these people make it. For one that they never build, it is the shared row, so that a
    /// plan on the screen still has a size when the rules refuse it.
    /// </summary>
    public BuildingKind Of(BuildingType type) => _kinds[(int)type];

    /// <summary>The same for a building of this length. One that is too long has the numbers of the longest.</summary>
    public BuildingKind Of(BuildingType type, int length) =>
        length > 0 && _long[(int)type] is { } rows ? rows[Math.Min(length, rows.Length) - 1] : _kinds[(int)type];

    /// <summary>The first workplace that makes the good, or null.</summary>
    public BuildingType? Maker(Good good) => Buildings.Select(type => (BuildingType?)type).FirstOrDefault(type => Makes(Of(type!.Value), good));

    /// <summary>The makers of the good and of all that it needs, the first work first. Empty when these people cannot make it.</summary>
    public IReadOnlyList<BuildingType> Makers(Good good) => _makers[(int)good] ??= Chain(good);

    /// <summary>They eat, drink or wear it, work with it or build with it. The flour of another people is worth nothing to them.</summary>
    public bool Uses(Good good) => good is Good.Water or Good.Tool || GoodKinds.Of(good).Meal is not null
        || (GoodKinds.Of(good).IsWorn && Maker(good) is not null)
        || Buildings.Any(type => Of(type) is var kind && (kind.Cost[good] > 0 || kind.Recipe?.In[good] > 0));

    private static bool Makes(BuildingKind kind, Good good) => kind.Recipe?.Out == good || kind.Gathers == good;

    // The best food that these people make from the field on. Bread is no help when nobody grows its grain.
    private List<BuildingType> BestChain() =>
        GoodKinds.Foods.Select(Chain).FirstOrDefault(chain => chain.Contains(BuildingType.Farm)) ?? [];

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
                if (Of(maker).Recipe?.In[need] > 0)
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
