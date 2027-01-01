using System.Globalization;
using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Moods;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Play.Wishes;

/// <summary>Says when a wish becomes a row of the notices, and what the save keeps of it.</summary>
public sealed partial class WishList
{
    public const string Key = "notice.Wish";
    public const string ThanksKey = "notice.WishThanks";

    /// <summary>The first half hour belongs to the lessons.</summary>
    internal const int FirstTime = 30 * Minute;

    /// <summary>A wish that is still true comes back after this time, and not before.</summary>
    internal const int Again = 30 * Minute;

    /// <summary>At most one new wish in this time.</summary>
    internal const int Pause = 10 * Minute;

    private const int Minute = 60 * World.TicksPerSecond;
    private const char Open = '@';
    private const char Over = '!';
    private const char Between = ';';

    // What the plate of older versions wrote before its wish when it was closed.
    private const char Closed = '-';

    private readonly Dictionary<string, Told> _told = [];
    private IReadOnlyList<Wish> _shown = [];
    private (PeopleWish Wish, long At)? _thanks;

    /// <summary>For the save: when each wish was told, and the whole wish until its thanks.</summary>
    public string State => _kept.Length > 0 ? _kept : string.Join(Between, _told.OrderBy(item => item.Value.At).Select(item =>
        $"{item.Value.At}{(item.Value.IsOver ? Over : Open)}{(item.Value.Waits ? _people.Find(wish => wish.Key == item.Key)?.State : null) ?? item.Key}"));

    /// <summary>The rows of the wishes that are true now, and the thanks.</summary>
    public IEnumerable<Notice> Notices(World world, Texts texts)
    {
        foreach (var wish in _shown)
        {
            if (wish.Speaker(world) is not (not 0 and var speaker))
            {
                continue;
            }
            yield return new(WishWords.Words(world, texts, wish), speaker, wish.Needs, Key: Key)
            {
                Line = WishWords.Line(world, texts, wish),
                Id = IdOf(wish.Key),
                Since = _told[wish.Key].At,
                Length = Length.News,
                IsFavorite = world.Has<Remembered>(new(speaker)),
                Place = (wish as PeopleWish)?.Place,
                Way = wish is ComfortWish { Store: not 0 and var store } ? new(StepKind.Look, "", world.Get<Building>(new(store)).Type, store) : null,
            };
        }
        if (_thanks is var (granted, at) && world.Now - at < Minute && granted.Gift(world) is not null)
        {
            var words = WishWords.Thanks(world, texts, granted);
            var isFavorite = world.Has<Remembered>(new(granted.Speaker(world)));
            yield return new(words, granted.New, Key: ThanksKey)
            {
                Line = words,
                Id = $"wish:thanks:{granted.Key}:{at}",
                Since = at,
                Until = at + Minute,
                Length = isFavorite ? Length.News : Length.Moment,
                IsFavorite = isFavorite,
            };
        }
    }

    private static string IdOf(string key) => $"wish:{key}";

    private IEnumerable<Wish> All => _comfort is null ? _people : _people.Append<Wish>(_comfort);

    private long LastAt => _told.Count == 0 ? -Pause : _told.Values.Max(told => told.At);

    private bool CanTell(World world) => world.Now >= FirstTime && world.Now - LastAt >= Pause;

    // The next wish can come, and nobody has one. Before that, a search would be work for nothing. Nothing is told before the
    // first search, so that one never waits for a wish.
    private bool LacksNext(World world) => CanTell(world) && (!_hasSearched || !All.Any(wish => IsNext(world, wish)));

    // Something can take the place while a wish waits for its turn. The next search finds another place.
    private bool IsNext(World world, Wish wish) => IsTrue(world, wish) && !_isPinned(IdOf(wish.Key)) && (wish is not PeopleWish people || people.IsPossible(world)) && (!_told.TryGetValue(wish.Key, out var told) || world.Now - told.At >= Again);

    private void Tell(World world)
    {
        Wish[] open = world.Now < FirstTime ? [] : [.. All.Where(wish => IsTrue(world, wish))];
        foreach (var (key, told) in _told)
        {
            // It ended, so it comes back only after its time. A pinned row stays pinned for a short end.
            told.IsOver |= !open.Any(wish => wish.Key == key) && !_isPinned(IdOf(key));
            told.Waits &= _people.Exists(wish => wish.Key == key);
        }
        // The search takes a moment, and a comfort must not take the turn of water near home in that time.
        if (_hasSearched && CanTell(world) && open.Where(wish => IsNext(world, wish)).MinBy(wish => _told.TryGetValue(wish.Key, out var told) ? told.At : -1) is { } next)
        {
            _told[next.Key] = new() { At = world.Now, Waits = next is PeopleWish };
        }
        foreach (var (key, _) in _told.Where(item => item.Value is { IsOver: true, Waits: false } && world.Now - item.Value.At >= Again).ToArray())
        {
            _told.Remove(key);
        }
        _shown = [.. open.Where(wish => _told.TryGetValue(wish.Key, out var told) && !told.IsOver)];
    }

    // A person says thank you only for what the player could read.
    private bool Thank(World world, PeopleWish granted)
    {
        if (!_told.TryGetValue(granted.Key, out var told) || !told.Waits)
        {
            return false;
        }
        (told.Waits, told.IsOver, _thanks) = (false, true, (granted, world.Now));
        return true;
    }

    // Nobody began the building, nobody has a worse trouble, and no log of the winter is in danger.
    private static bool IsTrue(World world, Wish wish) =>
        (wish.Needs is null || !LacksWinterWood(world)) && (wish is not PeopleWish people
            || (people.New == 0 && !people.HasUnknown(world) && people.Site(world) is null && !people.IsQuiet(world) && !people.IsDone(world)

                // One row about water is enough, and the notice says the worse thing.
                && !(BuildingKinds.RoleOf(people.Build) == Role.Water && world.Ours<Household>().Any(item => item.Component.WaterMetres > MoodSystem.FarWater))));

    private static bool LacksWinterWood(World world) =>
        Clock.SeasonOf(world.Now) is Season.Autumn or Season.Winter && Pantry.MissingWinterLogs(world) > 0;

    private void ReadKept(World world)
    {
        foreach (var text in _kept.TrimStart(Closed).Split(Between, StringSplitOptions.RemoveEmptyEntries))
        {
            // An older version kept only the wish that the player followed, with no time.
            var mark = text.IndexOfAny([Open, Over]);
            var (state, at) = (text[(mark + 1)..], 0L);
            if (mark >= 0 && !long.TryParse(text[..mark], NumberStyles.None, CultureInfo.InvariantCulture, out at))
            {
                continue;
            }
            var isOver = mark >= 0 && text[mark] == Over;
            if (PeopleWish.Read(world, state) is { } people)
            {
                _people.Add(people);
                _told[people.Key] = new() { At = at, IsOver = isOver, Waits = true };
            }
            else if (ComfortWish.Read(state) is { } comfort)
            {
                _comfort = isOver ? _comfort : comfort;
                _told[comfort.Key] = new() { At = at, IsOver = isOver };
            }
            else if (mark >= 0 && PeopleWish.IsKey(state))
            {
                _told[state] = new() { At = at, IsOver = true };
            }
        }
        _kept = "";
    }

    private sealed class Told
    {
        public required long At { get; init; }

        /// <summary>It is not true any more, or somebody works on it. Its row does not come back before its time.</summary>
        public bool IsOver { get; set; }

        /// <summary>The people say thank you when they have it.</summary>
        public bool Waits { get; set; }
    }
}
