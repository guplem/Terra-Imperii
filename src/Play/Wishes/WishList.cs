using Terra.Play.Achievements;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Play.Wishes;

/// <summary>
/// The wishes that the plate offers after the goals, and the one that the player follows. An offer stays until it is done
/// or not true any more, so the plate never changes under the mouse without a reason.
/// </summary>
/// <param name="kept">The state of the wish that the player followed in the save, or an empty text.</param>
/// <param name="search">Another way to look for the wishes of the people. A test gives one that ends at once.</param>
public sealed class WishList(string kept = "", Func<World, Task<IReadOnlyList<PeopleWish>>>? search = null)
{
    public const int Most = 3;

    private const int MostOfPeople = 2;
    private const int Interval = World.TicksPerSecond;
    private const int SearchInterval = 20 * World.TicksPerSecond;

    private readonly Func<World, Task<IReadOnlyList<PeopleWish>>> _look = search ?? LookBeside;
    private readonly List<PeopleWish> _people = [];
    private readonly List<PeopleWish> _calm = [];
    private readonly List<AchievementWish> _achievements = [];
    private ComfortWish? _comfort;
    private Task<IReadOnlyList<PeopleWish>>? _search;
    private Task<IReadOnlyList<PeopleWish>>? _judges;
    private string _kept = kept;
    private string _followed = "";
    private bool _hasSearched;
    private BuildingType[] _blocked = [];
    private long _lookedAt = long.MinValue / 2;
    private long _searchedAt = long.MinValue / 2;

    /// <summary>Up to three wishes. The people come first, and what they would buy is the first of all.</summary>
    public IReadOnlyList<Wish> Offers => [.. All.Except(_achievements).Take(MostOfPeople), .. _achievements.Take(Most - Math.Min(All.Count() - _achievements.Count, MostOfPeople))];

    private IEnumerable<Wish> All => _comfort is null ? _calm.Concat<Wish>(_achievements) : _calm.Concat<Wish>(_achievements).Prepend(_comfort);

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
    /// Looks at the world. It gives the wish of the people that came true now, or null. An achievement has its own feast.
    /// </summary>
    public PeopleWish? Update(World world, Texts texts)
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
        var granted = _people.FirstOrDefault(wish => wish.New != 0 && wish.IsDone(world) && !wish.IsQuiet(world));
        _people.RemoveAll(wish => wish == granted || (wish.New == 0 && !wish.HasUnknown(world) && wish.IsDone(world)) || wish.IsGone(world));
        TakeSearch(world);
        _calm.Clear();
        _calm.AddRange(_people.Where(wish => !wish.IsQuiet(world)));
        LookAtAchievements(world, texts);
        _comfort = ComfortWish.Find(world, _comfort);
        if (_kept.Length > 0)
        {
            // An achievement or a comfort. When it is earned or strange, it goes away below.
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
            if (_people.FindIndex(wish => wish.Build == judged.Build && wish.Homes == judged.Homes) is >= 0 and var i)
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
        if (_search is null && world.Now - _searchedAt >= SearchInterval && (_people.Count < MostOfPeople || _people.Exists(wish => !wish.IsPossible(world))))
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
            if (fresh.Find(wish => wish.Build == _people[i].Build) is { } other)
            {
                _people[i] = other;
            }
            else if (_blocked.Contains(_people[i].Build))
            {
                // A search that began before the place was taken does not know it, so the next search decides then.
                _people.RemoveAt(i);
            }
        }
        foreach (var wish in fresh.Where(wish => !_people.Exists(old => old.Build == wish.Build)))
        {
            if (_people.Count < MostOfPeople)
            {
                _people.Add(wish);
            }
        }
    }

    // One for each branch, the nearest to its end first.
    private void LookAtAchievements(World world, Texts texts)
    {
        var open = Enum.GetValues<Branch>().Select(branch => AchievementWords.City(world, texts, branch).Where(line => !line.IsDone).ToArray())
            .Where(lines => lines.Length > 0).ToArray();
        var before = _achievements.Select(wish => wish.Key).ToArray();
        var next = open.Select(lines => new AchievementWish(
            lines.FirstOrDefault(line => AchievementWish.KeyOf(line) == _kept)
            ?? lines.FirstOrDefault(line => before.Contains(AchievementWish.KeyOf(line)))
            ?? lines.MaxBy(line => line.Share)!)).ToArray();
        _achievements.Clear();
        _achievements.AddRange(next.OrderBy(wish => Array.IndexOf(before, wish.Key) is >= 0 and var place ? place : before.Length)
            .ThenByDescending(wish => wish.Line.Share));
    }

    // The picture goes on, so the search has a copy of the world for itself.
    private static Task<IReadOnlyList<PeopleWish>> LookBeside(World world)
    {
        var copy = world.Copy([]);
        return Task.Run(() => PeopleWishes.Find(copy));
    }
}
