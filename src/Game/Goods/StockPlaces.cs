using System.Globalization;
using System.Text.RegularExpressions;
using Godot;
using Terra.Game.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;

namespace Terra.Game.Goods;

/// <summary>A place for a good at a building, in the space of the site.</summary>
/// <param name="Place">The middle of the first block.</param>
/// <param name="Form">The form of one block.</param>
/// <param name="Blocks">The blocks that have room.</param>
/// <param name="OnGround">Outside, the stack stands on the land and not on the floor.</param>
internal readonly record struct Shelf(Transform3D Place, Form Form, int Blocks, bool OnGround)
{
    /// <summary>More units have no room, so the picture leaves them out.</summary>
    public int Most(GoodLook look) => Stacks.Most(look, Form) * Blocks;
}

/// <summary>
/// Where each building keeps its goods, so that the player sees how full it is. The model has a marker for each good,
/// such as `StockGrain_6x3x2_each3`, so a new building brings its own places. A test proves that each good has a free
/// place with room for all that the building takes.
/// </summary>
internal sealed partial class StockPlaces
{
    // A marker at the height of the land stands on the land, and each floor is a little higher.
    private const float LowestFloor = 0.001f;

    /// <summary>One pot has all the bowls of a family, and it is never smaller.</summary>
    public const int Pot = 100;

    private static readonly Form SiteStone = new(4, 2, 4);

    private readonly Dictionary<(Good Good, bool IsSite), Shelf> _shelves = [];
    private readonly Dictionary<Good, List<Shelf>> _next = [];
    private readonly Transform3D _store;
    private readonly Rect2 _ground;
    private readonly Civilization _builders;

    /// <param name="places">The markers of the model on its site.</param>
    /// <param name="ground">The ground that the model covers.</param>
    /// <param name="builders">The people who built it. Their own look of a good can have another pile.</param>
    public StockPlaces(ModelPlaces places, Rect2 ground, Civilization builders)
    {
        (_store, _ground, _builders) = (At(places["Store"].Origin), ground, builders);
        foreach (var (name, place) in places.All.Where(item => IsStock(item.Key)).OrderBy(item => Number(item.Key)))
        {
            var (good, isSite, form, blocks) = Read(name, builders);
            var at = isSite ? BesideWalls(place) : place.Origin;
            var shelf = new Shelf(new(place.Basis.Orthonormalized() * Stand(name), at), form, blocks, at.Y < LowestFloor);
            if (Number(name) == 0)
            {
                _shelves.Add((good, isSite), shelf);
            }
            else
            {
                (_next.TryGetValue(good, out var next) ? next : _next[good] = []).Add(shelf);
            }
        }
        if (places.Count("Bed") > 0 && AtFire(places) is { } hearth)
        {
            _shelves.TryAdd((Good.Stew, false), new(At(hearth), new(1, 1, 1, Units: Pot), 1, false));
            _shelves.TryAdd((Good.Water, false), new(At(BesideFire(hearth, places)), new(1, 1, 1), 1, false));
        }
    }

    // The pot of a family is over its fire, and not with the sacks. The marker is in the middle of the flames, and the pot has its feet below them.
    private static Vector3? AtFire(ModelPlaces places) =>
        places.TryGet("Fire1", out var fire) || places.TryGet("YardFire1", out fire) ? fire.Value.Origin + (Vector3.Down * 0.24f) : null;

    // The jar stands outside the ring of stones, on the side where the keeper works, and nobody sits there.
    private static Vector3 BesideFire(Vector3 fire, ModelPlaces places)
    {
        var people = places.All.Where(item => IsStock(item.Key) || item.Key.StartsWith("Seat", StringComparison.Ordinal) || item.Key.StartsWith("Bed", StringComparison.Ordinal) || item.Key == "Store")
            .Select(item => item.Value.Origin).ToArray();
        var middle = new Vector3(places["Store"].Origin.X, fire.Y, places["Store"].Origin.Z);
        return Enumerable.Range(0, 48).Select(i => fire + (new Vector3(Mathf.Cos(i % 16 * Mathf.Tau / 16), 0, Mathf.Sin(i % 16 * Mathf.Tau / 16)) * (0.72f + (i / 16 * 0.15f))))
            .OrderByDescending(place => Math.Min(people.Min(other => new Vector2(other.X - place.X, other.Z - place.Z).Length()), 0.75f))
            .ThenBy(place => place.DistanceTo(middle)).First();
    }

    /// <summary>
    /// The goods that a market shows, when the city has them. Arms are not for sale. Each market has a marker for each one,
    /// and a test finds a missing one.
    /// </summary>
    public static IReadOnlyList<Good> OnStalls { get; } = [Good.Bread, Good.Grain, Good.Flour, Good.StoneAxe, Good.StoneFieldTools, Good.Water, Good.Pot, Good.Clothes, Good.Meat];

    /// <summary>The corners of the ground below the full stacks that stand outside of the rooms.</summary>
    public IEnumerable<Vector3> Corners(Civilization builders)
    {
        foreach (var ((good, _), shelf) in _shelves.Where(item => !item.Key.IsSite && item.Value.OnGround))
        {
            var (look, half) = (GoodLooks.Of(good, builders), Stacks.Half(GoodLooks.Of(good, builders), shelf.Form));
            for (var i = 0; i < shelf.Blocks * 4; i++)
            {
                yield return shelf.Place * (Stacks.Middle(look, shelf.Form, i / 4) + new Vector3(i % 2 == 0 ? -half.X : half.X, 0, i % 4 < 2 ? -half.Y : half.Y));
            }
        }
    }

    public bool Has(Good good) => _shelves.ContainsKey((good, false));

    public Shelf Of(Good good, bool isSite) =>
        _shelves.TryGetValue((good, isSite), out var shelf) ? shelf
        : isSite ? Site(good)
        : new(_store, Usual(good, false, _builders), 1, false);

    /// <summary>
    /// All places of a good in the ready building, in the order in which they fill, with the units that lie in each one. A
    /// granary puts its last sacks on the porch, so the player sees from far that it is full.
    /// </summary>
    public IEnumerable<(Shelf Shelf, int Units)> Filled(Good good, bool isSite, int units, GoodLook look)
    {
        foreach (var shelf in isSite || !_next.TryGetValue(good, out var next) ? [Of(good, isSite)] : (IEnumerable<Shelf>)[Of(good, isSite), .. next])
        {
            var here = Math.Min(units, shelf.Most(look));
            if (here > 0)
            {
                yield return (shelf, here);
            }
            units -= here;
        }
    }

    /// <summary>Beside the way to a bridge that people build. The place is in the space of its stack.</summary>
    public static Shelf OfBridge(Civilization builders, Good good) => new(At(Vector3.Zero), Usual(good, true, builders), good == Good.Wood ? 2 : 1, true);

    public static bool IsStock(string marker) => marker.StartsWith("Stock", StringComparison.Ordinal) || marker.StartsWith("Site", StringComparison.Ordinal);

    /// <summary>
    /// The good and the form of a marker. `StockWood_3x1x8_posts_apart120_blocks4` is wood in the building, in blocks of 3
    /// wide, 1 deep and 8 high. `SiteStone` is stone beside the site, in the usual form of the builders.
    /// </summary>
    public static (Good Good, bool IsSite, Form Form, int Blocks) Read(string marker, Civilization builders)
    {
        if (Mark().Match(marker) is not { Success: true } match || !Enum.TryParse<Good>(match.Groups["good"].Value, out var good))
        {
            throw new FormatException($"The marker {marker} is no place for a good. art/buildings/AGENTS.md has the form of its name.");
        }
        int Number(string name, int usual) => match.Groups[name] is { Success: true } found ? int.Parse(found.Value, CultureInfo.InvariantCulture) : usual;
        var isSite = match.Groups["kind"].Value == "Site";
        var usual = Usual(good, isSite, builders);
        var form = !match.Groups["wide"].Success ? usual : new Form(Number("wide", 1), Number("deep", 1), Number("high", 1), match.Groups["posts"].Success)
        {
            Units = Number("each", 0),
            Bend = Number("bend", 0) / 100f,
            IsStaggered = match.Groups["staggered"].Success,
        };
        return (good, isSite, match.Groups["apart"].Success ? form with { Apart = Number("apart", 0) / 100f } : form, Number("blocks", 1));
    }

    // The first place of a good has no number.
    private static int Number(string marker) => Mark().Match(marker).Groups["then"] is { Success: true } then ? int.Parse(then.Value, CultureInfo.InvariantCulture) : 0;

    // A shield hangs with its back to the wall, and a spear stands on its foot. Then the next layer comes to the front.
    private static Basis Stand(string marker) =>
        marker.Contains("_hung", StringComparison.Ordinal) ? new(Vector3.Right, Vector3.Back, Vector3.Down)
        : marker.Contains("_upright", StringComparison.Ordinal) ? new(Vector3.Up, Vector3.Back, Vector3.Right)
        : Basis.Identity;

    [GeneratedRegex(@"^(?<kind>Stock|Site)(?<good>[A-Z][A-Za-z]+)(_(?<wide>\d+)x(?<deep>\d+)x(?<high>\d+)(?<posts>_posts)?(_apart(?<apart>\d+))?(_each(?<each>\d+))?(_bend(?<bend>\d+))?(_blocks(?<blocks>\d+))?(?<staggered>_staggered)?(_hung|_upright)?(_then(?<then>\d))?)?$")]
    private static partial Regex Mark();

    private static Form Usual(Good good, bool isSite, Civilization builders) => isSite && (good is Good.Stone or Good.Block) ? SiteStone : GoodLooks.Of(good, builders).Loose;

    // At the front, where the carriers come from and where no rope is. The stones or the blocks lie beside the wood: no price has both.
    // The bricks lie beside them.
    private Shelf Site(Good good)
    {
        var x = good switch
        {
            Good.Stone or Good.Block => Mathf.Max(_ground.End.X - 4.05f, _ground.Position.X + 1.2f),
            Good.Bricks => Mathf.Max(_ground.End.X - 6.4f, _ground.Position.X + 0.8f),
            _ => _ground.End.X - 1.4f,
        };
        return new(At(new(x, 0, _ground.End.Y + 0.3f)), Usual(good, true, _builders), 1, true);
    }

    // A smaller model has the same goods beside it. So the way from the corner of its walls stays the same in metres.
    private Vector3 BesideWalls(Transform3D place)
    {
        var corner = new Vector3(_ground.End.X, 0, _ground.End.Y);
        return corner + ((place.Origin - corner) / place.Basis.X.Length());
    }

    private static Transform3D At(Vector3 place) => new(Basis.Identity, place);
}
