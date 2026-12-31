// `bun run rivals` plays whole games with a mayor for every city. scripts/rivals.ts lists the commands.
using System.Globalization;
using System.Text.Json;
using Terra.Rivals;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Saves;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

// The lands of the daily work begin with 1. Those of the league are other ones, so that no version learns them by heart.
const int LeagueLands = 1_001;
const int QuickLands = 10;
const int QuickYears = 3;
string[] options = ["--lands=", "--years=", "--from=", "--save=", "--file=", "--people=", "--vision=", "--place=", "--neighbors=", "--land="];

string[] words = [.. args.Where(word => !word.StartsWith("--", StringComparison.Ordinal))];
try
{
    foreach (var option in args.Where(word => word.StartsWith("--", StringComparison.Ordinal)))
    {
        if (!options.Any(name => option.StartsWith(name, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"There is no option {option}.");
        }
    }
    return words.FirstOrDefault() switch
    {
        "quick" => Quick(),
        "watch" => WatchOne(),
        "league" => PlayLeague(),
        "robot" => AgainstRobot(),
        "skills" => Skills(),
        "places" => Places(),
        _ => Compare(),
    };
}
catch (Exception error) when (error is ArgumentException or FormatException or OverflowException or IOException or JsonException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

int Compare()
{
    var one = MayorOf(0) ?? Mayors.Now;
    var other = MayorOf(1) ?? one;
    var (lands, years) = (Lands(1), Years());
    var games = Play(lands, one, other, years);
    var all = games.SelectMany(game => game.Cities).ToArray();
    Console.WriteLine(one == other
        ? $"{one.Name} leads all cities on {games.Length} lands (from {lands[0]}) for {years} years.\n"
        : $"{one.Name} against {other.Name} on {games.Length / 2} lands (from {lands[0]}) for {years} years, each two times with changed places.\n");
    Console.WriteLine(Table.Of(one == other
        ? [.. all.GroupBy(city => city.Place).OrderBy(place => place.Key).Select(place => ($"In place {place.Key + 1}", place.ToArray())), ("All", all)]
        : [(one.Name, [.. all.Where(city => city.Mayor == one.Name)]), (other.Name, [.. all.Where(city => city.Mayor == other.Name)])]));
    foreach (var version in all.GroupBy(city => city.Mayor))
    {
        Console.WriteLine(TownTable.Of(version.Key, [.. version]));
    }
    Console.WriteLine(Table.Wars(games));
    if (one != other)
    {
        Console.WriteLine(Verdict(one, other, Score.Of(games, one.Name)));
    }
    Console.WriteLine(Table.WorstOf(games, years, one.Name));
    TellTime(all);
    return 0;
}

// The place of the player, one time with the mayor and one time with the robot.
int AgainstRobot()
{
    var mayor = MayorOf(1) ?? Mayors.Now;
    var (lands, years) = (Lands(1), Years());
    Story[] all = [.. Match.PlayRobot(lands, mayor, years, Choices()).Select(game => game.Cities[0])];
    Console.WriteLine($"{mayor.Name} and a robot that plays like a person, each in the place of the player on {all.Length / 2} lands (from {lands[0]}) for {years} years.\n");
    Console.WriteLine(Table.Of([(mayor.Name, [.. all.Where(city => city.Mayor == mayor.Name)]), (Match.Robot, [.. all.Where(city => city.Mayor == Match.Robot)])]));
    foreach (var leader in all.GroupBy(city => city.Mayor))
    {
        Console.WriteLine(TownTable.Of(leader.Key, [.. leader]));
    }
    return 0;
}

// Each skill against the one below. The goal is a win on 70 of 100 lands.
int Skills()
{
    var skills = Mayors.Skills;
    for (var i = 1; i < skills.Count; i++)
    {
        var score = Score.Of(Play(Lands(1), skills[i], skills[i - 1], Years()), skills[i].Name);
        Console.WriteLine(Verdict(skills[i], skills[i - 1], score));
    }
    return 0;
}

// As a new game begins, with fog. A real place, all of them, or new lands of a size.
int Places()
{
    var choices = Choices() with { Vision = Option("vision") is null ? new(IsMapKnown: true, HasFog: true) : Sight() };
    var scale = Option("land");
    string[] maps = scale is not null ? [] : choices.Place.Length > 0 ? [choices.Place] : [.. NewGame.Maps];
    return PlaceTour.Print(maps, Lands(1, 2), Number("years", 3), choices with { Place = "", Scale = scale is null ? LandScale.Small : Enum.Parse<LandScale>(scale, true) }) ? 0 : 1;
}

int Quick()
{
    var (lands, years) = (Lands(1, QuickLands), Number("years", QuickYears));
    var games = Play(lands, Mayors.Now, Mayors.Now, years);
    var dead = games.SelectMany(game => game.Cities).Where(city => city.Died != null).ToArray();
    foreach (var city in dead)
    {
        Console.WriteLine($"Land {city.Land}: the city in place {city.Place + 1} died out on day {city.Died}. See `bun run rivals watch {city.Land} {Mayors.Now.Name} --years={years}`.");
    }
    var fewest = games.SelectMany(game => game.Cities).MinBy(city => city.People)!;
    Console.WriteLine($"{Mayors.Now.Name}: {games.Length} lands, {years} years, {dead.Length} cities died out. The smallest one has {fewest.People} people (land {fewest.Land}, place {fewest.Place + 1}).");
    // A land that nobody played proves nothing.
    return dead.Length == 0 && games.Length == lands.Length ? 0 : 1;
}

int WatchOne()
{
    if (words.Length < 2 || !ulong.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var land))
    {
        throw new ArgumentException("Give the number of a land, such as `bun run rivals watch 17`.");
    }
    var first = MayorOf(2) ?? Mayors.Now;
    var game = Match.Play(land, first, MayorOf(3) ?? first, Years(), Choices(), world =>
    {
        if (Option("save") is not { } file)
        {
            return;
        }
        var people = Ownership.All<Terra.Sim.Citizens.Citizen>(world, Ownership.FirstCity).Count;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        File.WriteAllBytes(file, SaveFile.Write(world, new SaveHeader { City = (long)land, People = people, Speed = 1 }, []));
        foreach (var (city, place) in Ownership.Cities(world).Select((city, place) => (city, place)))
        {
            var at = Ownership.Middle(world, city);
            Console.WriteLine($"For a picture of place {place + 1}: bun run capture captures/rivals-{land}-{place + 1}.png \"--save={Path.GetFullPath(file)}\" --view={at.X / 1000},{at.Z / 1000},60,20,35");
        }
    }) ?? throw new ArgumentException($"Land {land} has no place for a second city.");
    Console.WriteLine(Table.Diary(game));
    Console.WriteLine(Table.Wars([game]));
    return 0;
}

int PlayLeague()
{
    var file = Option("file") ?? throw new ArgumentException("The league needs --file=league.json.");
    var known = League.Read(file);
    var mayor = MayorOf(1) ?? Mayors.Now;
    var older = League.Older(mayor);
    if (older.Count == 0 && known.All(rank => rank.Name != mayor.Name))
    {
        known = [.. known, new(mayor.Name, League.Start, 0)];
        League.Write(file, known);
    }
    if (older.Count > 0)
    {
        var (lands, years) = (Lands(LeagueLands), Years());
        List<(int, Score)> results = [];
        foreach (var other in older)
        {
            var strength = known.FirstOrDefault(rank => rank.Name == other.Name)?.Strength
                ?? throw new ArgumentException($"{other.Name} has no number yet. Run `bun run rivals league {other.Name}` first.");
            var score = Score.Of(Play(lands, mayor, other, years), mayor.Name);
            results.Add((strength, score));
            Console.WriteLine(Verdict(mayor, other, score));
        }
        var rank = new Rank(mayor.Name, League.Strength(results), results.Sum(result => result.Item2.Lands));
        known = [.. known.Where(item => item.Name != rank.Name), rank];
        // A number counts only when each version got it in the same way.
        if (Option("lands") == null && Option("years") == null && Option("from") == null)
        {
            League.Write(file, known);
        }
        else
        {
            Console.WriteLine("Only a try: with --lands, --years or --from, league.json stays as it is.\n");
        }
    }
    Console.WriteLine("| Version | Strength | Lands |\n| ------- | -------: | ----: |");
    foreach (var rank in known.OrderByDescending(rank => rank.Strength))
    {
        Console.WriteLine($"| {rank.Name} | {rank.Strength} | {rank.Lands} |");
    }
    return 0;
}

Game[] Play(ulong[] lands, Mayor one, Mayor other, int years)
{
    var games = Match.PlayAll(lands, one, other, years, Choices());
    if (lands.Except(games.Select(game => game.Land)).ToArray() is { Length: > 0 } missing)
    {
        Console.WriteLine($"Without a place for a second city, so nobody played there: {string.Join(", ", missing)}.");
    }
    return games.Length > 0 ? games : throw new ArgumentException("No land has a place for two cities.");
}

static string Verdict(Mayor one, Mayor other, Score score) =>
    string.Create(CultureInfo.InvariantCulture, $"{one.Name} did better than {other.Name} on {score.Wins} lands, worse on {score.Losses}, and nearly the same on {score.Draws}. ")
    + string.Create(CultureInfo.InvariantCulture, $"By luck alone this happens in {100 * score.Chance:0.0}% of all tries, so it is {(score.IsBetter ? "better by more than chance" : "NOT proven better")}.\n");

// A clock never says the same twice, so this line stands outside of the table.
static void TellTime(Story[] all)
{
    foreach (var cities in all.GroupBy(city => city.Mayor))
    {
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"Time of the decisions of {cities.Key} (a clock, so it changes): {cities.Average(city => city.DecisionTime):0.0000} ms in a tick for one city, {cities.Average(city => city.SlowestDecision):0} ms for the slowest decision of a game."));
    }
}

Mayor? MayorOf(int word) => words.Length <= word ? null
    : Mayors.All.FirstOrDefault(mayor => mayor.Name == words[word])
        ?? throw new ArgumentException($"There is no mayor {words[word]}. There are: {string.Join(", ", Mayors.All.Select(mayor => mayor.Name))}.");

string? Option(string name) =>
    args.FirstOrDefault(word => word.StartsWith($"--{name}=", StringComparison.Ordinal))?[(name.Length + 3)..];

int Number(string name, int usual) => Option(name) is not { } text ? usual
    : int.Parse(text, CultureInfo.InvariantCulture) is > 0 and var number ? number : throw new ArgumentException($"--{name} must be more than 0.");

GameChoices Choices() => new() { People = People(), Vision = Sight(), Place = Place(), Neighbors = [.. Enumerable.Repeat(People(), Number("neighbors", 1))] };

// On a real place, the number of the land is only the luck of the people.
string Place() => Option("place") is not { } name ? "" : NewGame.Maps.Contains(name) ? name
    : throw new ArgumentException($"There is no place {name}. Choose from: {string.Join(", ", NewGame.Maps)}.");

// Without a word, everybody sees all, as in the games of the league.
Vision Sight() => Option("vision") switch
{
    null => Vision.Absolute,
    "fog" => new(IsMapKnown: true, HasFog: true),
    "explore" => new(IsMapKnown: false, HasFog: true),
    var other => throw new ArgumentException($"There is no vision {other}. Choose fog or explore."),
};

Civilization People() => Option("people") is not { } name ? Civilization.Rome
    : Enum.TryParse<Civilization>(name, out var people) && Enum.IsDefined(people) ? people : throw new ArgumentException($"There is no people {name}.");

int Years() => Number("years", 5);

ulong[] Lands(int usualStart, int usual = 50) => [.. Enumerable.Range(Number("from", usualStart), Number("lands", usual)).Select(land => (ulong)land)];
