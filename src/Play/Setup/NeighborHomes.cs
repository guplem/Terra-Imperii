using System.Globalization;
using Terra.Play.Words;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

// Where each neighbor lives: unknown, known or a number on the map.
public sealed partial class GameSetup
{
    // What the player chose before the neighbor began to go from number to number, and after the last step.
    private sealed record HomeMove(int Neighbor, string[] Before, IReadOnlyList<int?> Seen, string[] After);

    /// <summary>How many places the land of this moment has, or null while nobody knows it.</summary>
    public int? Room { get; private set; }

    /// <summary>The number of the place where the map shows each neighbor. A secret one has none.</summary>
    public IReadOnlyList<int?> Seen { get; private set; } = [];

    /// <summary>
    /// The neighbor that goes to a number when the player clicks on it: the last one with a new home or with a row that the
    /// player read, or else the first one on the map. It is never a secret one, and never one with no room on this land.
    /// </summary>
    public int? Mover => _last is { } last && IsOnMap(last) ? last
        : Enumerable.Range(0, NeighborCount).Where(IsOnMap).Select(neighbor => (int?)neighbor).FirstOrDefault();

    /// <summary>The page knows the land, and the map shows these neighbors.</summary>
    /// <param name="room">How many places the land has, or null while nobody knows it.</param>
    /// <param name="seen">The number of the place of each neighbor, and null for a secret one.</param>
    /// <param name="game">The game with this land. Another land ends the way of the arrows, because its numbers are other places.</param>
    public void See(int? room, IReadOnlyList<int?> seen, GameChoices? game = null)
    {
        var land = LandOf(game);
        _move = land == _land && room == Room ? _move : null;
        (Room, Seen, _land) = (room, seen, land);
        _shown = seen.Index().Where(item => item.Item is not null && Home(item.Index) == KnownHome).ToDictionary(item => _cards[item.Index], item => item.Item!.Value);
    }

    /// <summary>For a robot: the number that the player chose for each neighbor, or null.</summary>
    public IReadOnlyList<int?> Chosen => [.. Enumerable.Range(0, NeighborCount).Select(neighbor => NumberOf(Home(neighbor)))];

    private static (string, ulong, LandScale)? LandOf(GameChoices? game) => game is null ? null : (game.Place, game.Number, game.Scale);

    // A known neighbor stays where the map shows it, until somebody takes its place. Else it would jump to a better place that
    // becomes free, and nothing on the page says why.
    private GameChoices Stay(GameChoices game) => LandOf(game) != _land ? game : game with
    {
        Neighbors =
        [
            .. game.Neighbors.Select((neighbor, at) => _shown.TryGetValue(_cards[at], out var place) && Home(at) == KnownHome && game.Neighbors.All(other => other.Place != place)
                ? neighbor with { Place = place } : neighbor),
        ],
    };

    /// <summary>What the player can choose on this land. While nobody knows the land, it has no numbers.</summary>
    public IReadOnlyList<string> OptionsOf(SetupChoice choice) => choice.Topic != HomeTopic ? choice.Options
        : [.. choice.Options.Where(option => NumberOf(option) is not { } number || (Room is { } room ? number <= room : option == this[choice.Key]))];

    /// <summary>The option that counts on this land. A number that the land does not have is left to chance, and the map shows it.</summary>
    public string Now(SetupChoice choice) => this[choice.Key] is var option && OptionsOf(choice).Contains(option) ? option : KnownHome;

    /// <summary>The neighbor goes to this number. The one that has it goes to the old place of the first one.</summary>
    public void Settle(int neighbor, int number)
    {
        // This is one whole step, and not the way of the arrows over many numbers.
        _move = null;
        Settle(neighbor, $"{number}");
        _move = null;
    }

    /// <summary>The player clicked on a number of the map.</summary>
    public void MoveTo(int number)
    {
        if (Mover is { } mover && Seen.ElementAtOrDefault(mover) != number)
        {
            Settle(mover, number);
        }
    }

    /// <summary>The player reads the words of a row. When it is the location of a neighbor, a click on the map moves this neighbor from now on.</summary>
    /// <returns>Another neighbor moves now.</returns>
    public bool Read(SetupChoice choice)
    {
        var isPassed = IsPassed(choice);
        _last = isPassed ? choice.Neighbor : _last;
        return isPassed;
    }

    /// <summary>It is the location of a neighbor on the map, but a click there moves another one.</summary>
    public bool IsPassed(SetupChoice choice) => choice is { Topic: HomeTopic, Neighbor: { } neighbor } && IsOnMap(neighbor) && Mover != neighbor;

    /// <summary>What a click on a number of the map does.</summary>
    /// <param name="number">The number of the place.</param>
    public string SayOfPlace(int number, Texts texts)
    {
        if (Mover is not { } mover)
        {
            return "";
        }
        string Name(int neighbor) => NeighborCount == 1 ? texts["setup.neighbor-called-only"] : texts["setup.neighbor-called", neighbor + 1];
        var there = Seen.ToList().IndexOf(number);
        var words = there == mover ? texts["setup.home.here", Name(mover)]
            : there < 0 ? texts["setup.home.moves", Name(mover)]
            : texts[NumberOf(Home(there)) == number ? "setup.home.swap" : "setup.home.push", Name(mover), Name(there)];
        return $"{char.ToUpper(words[0], CultureInfo.InvariantCulture)}{words[1..]}";
    }

    // The arrows go over numbers that others have. Only the last one counts, so each step begins with the homes from before.
    private void Settle(int neighbor, string option)
    {
        var now = Homes();
        var move = _move is { } last && last.Neighbor == neighbor && last.After.SequenceEqual(now) ? last : new HomeMove(neighbor, now, [.. Seen], now);
        foreach (var (at, home) in move.Before.Index())
        {
            this[HomeOf(at)] = home;
        }
        this[HomeOf(neighbor)] = option;
        var other = NumberOf(option) is null ? -1 : Array.FindIndex(move.Before, home => home == option);
        if (other >= 0 && other != neighbor && other < NeighborCount)
        {
            var old = NumberOf(move.Before[neighbor]);
            var next = other >= Room || old <= (Room ?? old) ? Or(old) : FreeFor(other, neighbor, move);

            // A neighbor with no room here can hold that number for another land. It takes the number that nobody has now.
            var absent = Enumerable.Range(0, NeighborCount).FirstOrDefault(at => at != other && at != neighbor && NumberOf(next) is not null && this[HomeOf(at)] == next, -1);
            this[HomeOf(other)] = next;
            if (absent >= 0)
            {
                this[HomeOf(absent)] = Or(old);
            }
        }
        (_move, _last) = (move with { After = Homes() }, neighbor);
    }

    private static string Or(int? number) => number is { } place ? $"{place}" : KnownHome;

    // The old place of the one that comes, when the map shows it. The place of a secret one would tell the secret, so then it is
    // the first one that looks free.
    private string FreeFor(int other, int neighbor, HomeMove move)
    {
        if (move.Seen.ElementAtOrDefault(neighbor) is { } old)
        {
            return $"{old}";
        }
        var taken = Homes().Where((_, at) => at != other && at < NeighborCount).Select(NumberOf).Concat(move.Seen).ToArray();
        return Enumerable.Range(1, Room ?? 0).Where(number => !taken.Contains(number)).Select(number => $"{number}").FirstOrDefault(KnownHome);
    }

    private bool IsOnMap(int neighbor) => neighbor < Math.Min(NeighborCount, Room ?? NeighborCount) && Home(neighbor) != UnknownHome;

    private string[] Homes() => [.. Enumerable.Range(0, GameChoices.MostNeighbors).Select(neighbor => this[HomeOf(neighbor)])];

    private string Home(int neighbor) => Now(Choices.Single(choice => choice.Key == HomeOf(neighbor)));

    private static int? NumberOf(string option) => int.TryParse(option, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static bool IsNumberOfHome(SetupChoice choice, string option) => choice.Topic == HomeTopic && NumberOf(option) is not null;
}
