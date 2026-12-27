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
    /// The neighbor that goes to a number when the player clicks on it: the last one with a new home, or else the first one
    /// with a number. It is null when none has a number, and never a secret one.
    /// </summary>
    public int? Mover => _move is { Neighbor: var last } && last < NeighborCount && Home(last) != UnknownHome ? last
        : Enumerable.Range(0, NeighborCount).Where(neighbor => NumberOf(Home(neighbor)) is not null).Select(neighbor => (int?)neighbor).FirstOrDefault();

    /// <summary>The page knows the land, and the map shows these neighbors.</summary>
    public void See(int? room, IReadOnlyList<int?> seen) => (Room, Seen) = (room, seen);

    /// <summary>What the player can choose on this land. While nobody knows the land, it has no numbers.</summary>
    public IReadOnlyList<string> OptionsOf(SetupChoice choice) => choice.Topic != HomeTopic ? choice.Options
        : [.. choice.Options.Where(option => NumberOf(option) is not { } number || (Room is { } room ? number <= room : option == this[choice.Key]))];

    /// <summary>The option that counts on this land. A number that the land does not have is left to chance, and the map shows it.</summary>
    public string Now(SetupChoice choice) => this[choice.Key] is var option && OptionsOf(choice).Contains(option) ? option : KnownHome;

    /// <summary>The neighbor goes to this number. The one that has it goes to the old place of the first one.</summary>
    public void Settle(int neighbor, int number) => Settle(neighbor, $"{number}");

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
        var words = there == mover ? texts["setup.home.here", Name(mover)] : there < 0 ? texts["setup.home.moves", Name(mover)] : texts["setup.home.change", Name(mover), Name(there)];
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
            this[HomeOf(other)] = NumberOf(move.Before[neighbor]) is null ? FreeFor(other, neighbor, move) : move.Before[neighbor];
        }
        _move = move with { After = Homes() };
    }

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

    private string[] Homes() => [.. Enumerable.Range(0, GameChoices.MostNeighbors).Select(neighbor => this[HomeOf(neighbor)])];

    private string Home(int neighbor) => Now(Choices.Single(choice => choice.Key == HomeOf(neighbor)));

    private static int? NumberOf(string option) => int.TryParse(option, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static bool IsNumberOfHome(SetupChoice choice, string option) => choice.Topic == HomeTopic && NumberOf(option) is not null;
}
