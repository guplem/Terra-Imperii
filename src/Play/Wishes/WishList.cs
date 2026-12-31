using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Play.Wishes;

/// <summary>
/// The wishes that the plate offers, and the one that the player follows. An offer stays until it is done
/// or not true any more, so the plate never changes under the mouse without a reason.
/// </summary>
/// <param name="kept">The state of the wish that the player followed in the save, or an empty text.</param>
/// <param name="search">Another way to look for the wishes of the people. A test gives one that ends at once.</param>
public sealed class WishList(string kept = "", Func<World, Task<IReadOnlyList<PeopleWish>>>? search = null)
{
    public const int Most = 2;
    private const int Interval = World.TicksPerSecond;
    private const int SearchInterval = 20 * World.TicksPerSecond;

    /// <summary>The first half hour belongs to the lessons.</summary>
    private const int FirstTime = 30 * 60 * World.TicksPerSecond;

    private readonly Func<World, Task<IReadOnlyList<PeopleWish>>> _look = search ?? LookBeside;
    private readonly List<PeopleWish> _people = [];
    private readonly List<PeopleWish> _calm = [];
    private ComfortWish? _comfort;
    private Task<IReadOnlyList<PeopleWish>>? _search;
    private Task<IReadOnlyList<PeopleWish>>? _judges;
    private string _kept = kept;
    private string _followed = "";
    private bool _hasSearched;
    private BuildingType[] _blocked = [];
    private long _lookedAt = long.MinValue / 2;
    private long _searchedAt = long.MinValue / 2;

    /// <summary>
    /// The people wish for nothing in the first half hour, and for nothing in the second half of the first autumn: each log is for
    /// the winter then.
    /// </summary>
    public static bool IsTime(World world) => world.Now >= FirstTime && world.Now is not (>= 5 * Calendar.TicksPerDay / 2 and < 3 * Calendar.TicksPerDay);

    /// <summary>Up to two wishes. What the people would buy comes first.</summary>
    public IReadOnlyList<Wish> Offers => [.. All.Take(Most)];

    private IEnumerable<Wish> All => _comfort is null ? _calm : _calm.Prepend<Wish>(_comfort);

    /// <summary>The wish that the player follows, or null.</summary>
    /// <remarks>It is also null while the people of the wish have a worse trouble. Then it comes back.</remarks>
    public Wish? Followed => All.FirstOrDefault(wish => wish.Key == _followed);

    /// <summary>The first search is over. Before that, a new offer would come under the mouse of the player.</summary>
    public bool IsReady => _hasSearched;

    /// <summary>For the save.</summary>
    public string State => _kept.Length > 0 ? _kept : All.Concat(_people).FirstOrDefault(wish => wish.Key == _followed)?.State ?? "";

    public void Follow(Wish wish) => (_followed, _kept) = (wish.Key, "");

    /// <summary>Back to the offers.</summary>
    public void Leave() => (_followed, _kept) = ("", "");

    /// <summary>
    /// Looks at the world. It gives the wish of the people that came true now, or null.
    /// </summary>
    /// <param name="world">The world to look at.</param>
    /// <param name="canThank">Without it, a wish that came true stays until somebody can read the thanks.</param>
    public PeopleWish? Update(World world, bool canThank = true)
    {
        // During a pause the time stands still, but the search ends.
        if (world.Now - _lookedAt < Interval && _search is not { IsCompleted: true })
        {
            return null;
        }
        _lookedAt = world.Now;
        if (PeopleWish.Read(world, _kept) is { } old)
        {
            _people.Add(old);
            (_followed, _kept) = (old.Key, "");
        }
        JudgeNew(world);
        for (var i = 0; i < _people.Count; i++)
        {
            _people[i] = _people[i].Look(world);
        }

        // With no new building, only the people changed, and there is nothing to thank for.
        // Hungry or cold people do not feast, so their thanks wait.
        var granted = !canThank ? null : _people.FirstOrDefault(wish => wish.New != 0 && wish.IsDone(world) && !wish.IsQuiet(world));
        _people.RemoveAll(wish => wish == granted || (wish.New == 0 && !wish.HasUnknown(world) && wish.IsDone(world)) || wish.IsGone(world));
        TakeSearch(world);
        _calm.Clear();
        _calm.AddRange(_people.Where(wish => !wish.IsQuiet(world)));
        _comfort = ComfortWish.Find(world, _comfort);
        if (_kept.Length > 0)
        {
            // A comfort. A strange one goes away below, and so does an achievement that an older game offered here.
            (_followed, _kept) = (_kept, "");
        }
        if (!All.Concat(_people).Any(wish => wish.Key == _followed))
        {
            _followed = "";
        }
        return granted;
    }

    // Measures the ways to a new building, beside the picture.
    private void JudgeNew(World world)
    {
        if (_judges is null && _people.Exists(wish => wish.HasUnknown(world)))
        {
            var (copy, wishes) = (world.Copy([]), _people.ToArray());
            IReadOnlyList<PeopleWish> Judge() => [.. wishes.Select(wish => wish.Judge(copy))];
            _judges = search is null ? Task.Run(Judge) : Task.FromResult(Judge());
        }
        if (_judges is not { IsCompleted: true } done)
        {
            return;
        }
        _judges = null;
        foreach (var judged in done.IsCompletedSuccessfully ? done.Result : [])
        {
            // Another wish can have its place by now.
            if (_people.FindIndex(wish => wish.IsSameAs(judged) && wish.Homes == judged.Homes) is >= 0 and var i)
            {
                _people[i] = _people[i].With(judged);
            }
        }
    }

    private void TakeSearch(World world)
    {
        if (_search is { IsCompleted: true } done)
        {
            (_search, _hasSearched) = (null, true);
            if (done.IsCompletedSuccessfully)
            {
                Take(world, done.Result);
            }
        }
        if (_search is null && world.Now - _searchedAt >= SearchInterval && (_people.Count < Most || _people.Exists(wish => !wish.IsPossible(world))))
        {
            _searchedAt = world.Now;
            _blocked = [.. _people.Where(wish => !wish.IsPossible(world)).Select(wish => wish.Build)];
            _search = _look(world);
        }
    }

    private void Take(World world, IReadOnlyList<PeopleWish> found)
    {
        // The world went on during the search.
        var fresh = found.Select(wish => wish.Look(world)).Where(wish => !wish.IsDone(world) && !wish.IsGone(world) && wish.IsPossible(world)).ToList();

        // Something took the place, so the wish gets another place, or it goes away.
        for (var i = _people.Count - 1; i >= 0; i--)
        {
            if (_people[i].IsPossible(world))
            {
                continue;
            }
            if (fresh.Find(_people[i].IsSameAs) is { } other)
            {
                _people[i] = other;
            }
            else if (_blocked.Contains(_people[i].Build))
            {
                // A search that began before the place was taken does not know it, so the next search decides then.
                _people.RemoveAt(i);
            }
        }
        foreach (var wish in fresh.Where(wish => !_people.Exists(wish.IsSameAs)))
        {
            if (_people.Count < Most)
            {
                _people.Add(wish);
            }
        }
    }

    // The picture goes on, so the search has a copy of the world for itself.
    private static Task<IReadOnlyList<PeopleWish>> LookBeside(World world)
    {
        var copy = world.Copy([]);
        return Task.Run(() => PeopleWishes.Find(copy));
    }
}
