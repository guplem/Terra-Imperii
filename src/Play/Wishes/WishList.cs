using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Play.Wishes;

/// <summary>
/// The wishes of the people. This half looks for them, and <c>WishTelling</c> says when each one becomes a row of the notices.
/// </summary>
/// <param name="kept">The <see cref="State"/> of a save, or an empty text.</param>
/// <param name="search">Another way to look for the wishes of the people. A test gives one that ends at once.</param>
public sealed partial class WishList(string kept = "", Func<World, Task<IReadOnlyList<PeopleWish>>>? search = null)
{
    private const int Interval = World.TicksPerSecond;
    private const int SearchInterval = 20 * World.TicksPerSecond;

    private readonly Func<World, Task<IReadOnlyList<PeopleWish>>> _look = search ?? LookBeside;
    private readonly List<PeopleWish> _people = [];
    private ComfortWish? _comfort;
    private Task<IReadOnlyList<PeopleWish>>? _search;
    private Task<IReadOnlyList<PeopleWish>>? _judges;
    private string _kept = kept;
    private bool _hasSearched;
    private Func<string, bool> _isPinned = _ => false;
    private BuildingType[] _blocked = [];
    private long _lookedAt = long.MinValue / 2;
    private long _searchedAt = long.MinValue / 2;

    /// <summary>
    /// Looks at the world. It gives the wish that came true now, or null when nobody has to say thank you.
    /// </summary>
    /// <param name="world">The world to look at.</param>
    /// <param name="canThank">Without it, a wish that came true stays until somebody can read the thanks.</param>
    /// <param name="isPinned">The player keeps the row with this <c>Id</c>.</param>
    public PeopleWish? Update(World world, bool canThank = true, Func<string, bool>? isPinned = null)
    {
        // During a pause the time stands still, but the search ends.
        if (world.Now - _lookedAt < Interval && _search is not { IsCompleted: true })
        {
            return null;
        }
        _lookedAt = world.Now;
        _isPinned = isPinned ?? (_ => false);
        ReadKept(world);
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
        _comfort = ComfortWish.Find(world, _comfort);
        var isThanked = granted is not null && Thank(world, granted);
        Tell(world);
        return isThanked ? granted : null;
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
        if (_search is null && world.Now - _searchedAt >= SearchInterval && (LacksNext(world) || _people.Exists(wish => !wish.IsPossible(world))))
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
        _people.AddRange(fresh.Where(wish => !_people.Exists(wish.IsSameAs)));
    }

    // The picture goes on, so the search has a copy of the world for itself.
    private static Task<IReadOnlyList<PeopleWish>> LookBeside(World world)
    {
        var copy = world.Copy([]);
        return Task.Run(() => PeopleWishes.Find(copy));
    }
}
