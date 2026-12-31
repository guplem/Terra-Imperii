using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace Terra.Sim.Tests.Sight;

// The mind of a computer city must ask Outlook about another city. In the files of the mind, the own city is always
// `city` or `victim`, so each other name in a question to the world is a look through the fog. This reads the text of the
// files. It finds the usual ways to look, and not each possible one.
public sealed partial class OneDoorTests
{
    // What the computer cities decide, feel and send.
    private static readonly string[] Mind =
    [
        "Cities/MayorAnswers.cs", "Cities/MayorSystem.cs", "Cities/Soil.cs", "Cities/Surveyor.cs", "Cities/Planning/CityPlanner.cs", "Cities/Planning/CityPlannerBetter.cs", "Cities/Planning/Treasurer.cs", "Cities/Planning/Paving.cs", "Cities/Planning/Places.cs", "Cities/Planning/Prospect.cs",
        "Diplomacy/Amends.cs", "Diplomacy/DiplomacySystem.cs", "Diplomacy/Grievance.cs", "Diplomacy/JourneySteps.cs", "Diplomacy/LandWatch.cs",
        "Diplomacy/Market.cs", "Diplomacy/Messages.cs", "Diplomacy/Outcomes.cs", "Diplomacy/Raid.cs", "Diplomacy/RaidSystem.cs", "Diplomacy/Scouts.cs", "Diplomacy/Topics.cs", "Diplomacy/War.cs",
        "Cities/MayorAnswers.cs", "Cities/MayorSystem.cs", "Deals/DealJudge.cs", "Deals/DealTalks.cs", "Deals/NeedOffers.cs", "Deals/Proposals.cs", "Deposits/DigRights.cs", "Diplomacy/Amends.cs", "Diplomacy/DigTalks.cs", "Diplomacy/DiplomacySystem.cs",
        "Diplomacy/Grievance.cs", "Diplomacy/JourneySteps.cs", "Diplomacy/LandWatch.cs",
        "Diplomacy/Market.cs", "Diplomacy/Messages.cs", "Diplomacy/Outcomes.cs", "Diplomacy/Raid.cs", "Diplomacy/RaidSystem.cs", "Diplomacy/Replies.cs", "Diplomacy/Rhythm.cs", "Diplomacy/Scouts.cs", "Diplomacy/Topics.cs", "Diplomacy/War.cs",
    ];

    // They know all cities, but they decide nothing for one of them.
    private static readonly string[] Others = ["Cities/City.cs", "Deals/DealRules.cs", "Cities/HardTimesSystem.cs", "Diplomacy/RelationDiary.cs", "Knowledge/KnowledgeSystem.cs"];

    // Each look at the truth that is right, with its reason.
    private static readonly (string File, string Line, string Reason)[] Permitted =
    [
        ("Cities/MayorAnswers.cs", "Grievances.BuildingOf(world, wrong) : null) is { } building", "The host answers about the own building."),
        ("Cities/MayorAnswers.cs", "world.Has<Building>(building) && !Ownership.All", "The host answers about the own building."),
        ("Cities/MayorAnswers.cs", "world.Get<Building>(building).Role", "The host answers about the own building."),
        ("Cities/Surveyor.cs", "Placement.Check(world, place, city) == Refusal.None", "A player also hears why an order fails."),
        ("Cities/Surveyor.cs", "Farms.Check(world, place, farm.Field, city)", "A player also hears why an order fails."),
        ("Cities/Surveyor.cs", "Canals.Check(world, way, city) == Refusal.None", "A player also hears why an order fails."),
        ("Cities/Surveyor.cs", "CanalRoute.ToDryFields(world, city, isFree).FirstOrDefault(IsPossible)", "The order failed, so the mayor heard of the thing."),
        ("Cities/Planning/Paving.cs", "Role.Road, cell.C, cell.R, 0, city), city) == Refusal.None", "A player also hears why an order fails."),
        ("Cities/Planning/Prospect.cs", "Pantry.FoodDays(world, Ahead - People, city)", "It is the own food. The first number is the people who will come."),
        ("Cities/Soil.cs", "world.TryGet<Field>(farm, out var field)", "The mayor counts the soil of the own farms."),
        ("Deals/DealJudge.cs", "new(StoreNews.Look(world, judge, judge), Character.Of(world, judge).Greed, null)", "The judge looks at the own stores."),
        ("Deals/DealJudge.cs", "new HomeList(world, judge).LargestRoom", "The judge asks about the own homes."),
        ("Deals/DealJudge.cs", "Ownership.All<Needs>(world, judge)", "The judge counts the own people."),
        ("Deals/DealJudge.cs", "(world.TryGet<Building>(new(building), out var place)", "The deal names this building, and it stands on the land of one of the two."),
        ("Deals/DealJudge.cs", "DealKind.Land when world.Has<Site>(new(part.Place))", "The deal names this building, and it stands on the own land."),
        ("Deals/DealJudge.cs", "DealRules.CanGive(world, other, judge, part, ", "The messenger stands at the door and says what the other city has. At home, Seems asks the news."),
        ("Deals/DealJudge.cs", "DealRules.CanGive(world, judge, other, part)", "The messenger also says if the other city can take it."),
        ("Deals/Proposals.cs", "DealRules.Lessons(world, other, city)", "Outlook.KnowsLife comes before it."),
        ("Deals/Proposals.cs", "DealRules.Lessons(world, city, other)", "Outlook.KnowsLife comes before it."),
        ("Deals/Proposals.cs", "DealRules.CanGive(world, city, other, DealPart.Family)", "Outlook.KnowsLife comes before it."),
        ("Deals/Proposals.cs", "DealRules.CanGive(world, city, other, part, gives)", "The own part. Only a family looks at the others, and Outlook.KnowsLife comes before it."),
        ("Deals/DealTalks.cs", "DealRules.CanGive(world, city, other, part)))", "A player also hears why an order fails."),
        ("Deals/DealTalks.cs", "DealRules.CanGive(world, city, other, part, gives, order)", "A player also hears why an order fails."),
        ("Deals/DealTalks.cs", "!Ownership.HasPeople(world, other)", "A player also hears why an order fails."),
        ("Deals/DealTalks.cs", "!Ownership.HasPeople(world, offer.From) || !Ownership.HasPeople(world, offer.To)", "Travellers tell on the road that nobody lives there any more."),
        ("Diplomacy/Amends.cs", "Grievances.BuildingOf(world, item.Grievance) != null", "It is for the page of the player, who knows the own buildings."),
        ("Diplomacy/DiplomacySystem.cs", "!Ownership.HasPeople(world, other))", "Travellers tell on the road that nobody lives there any more."),
        ("Diplomacy/Grievance.cs", "Ownership.All<Building>(world, wrong.Offender)", "It is the truth itself. Each caller has its own line here."),
        ("Diplomacy/Grievance.cs", "isAtHome ? Believes(world, wrong) : BuildingOf(world, wrong)", "At our door, the messenger hears the truth."),
        ("Diplomacy/Grievance.cs", "? !world.Has<Building>(new(journey.Subject))", "At our door, the messenger hears the truth."),
        ("Diplomacy/JourneySteps.cs", "&& Grievances.IsSolved(world, journey);", "The messenger or the carrier stands at the door."),
        ("Diplomacy/JourneySteps.cs", "Store(world, city, store => world.Get<Stock>(store).Held[load.Good] > 0)", "The person takes goods from the store where the journey is."),
        ("Diplomacy/JourneySteps.cs", "Math.Min(missing, world.Get<Stock>(store).Held[load.Good])", "The person takes goods from the store where the journey is."),
        ("Diplomacy/JourneySteps.cs", "world.Get<Stock>(square).Held[load.Good]", "The person takes promised goods from the square where the journey is."),
        ("Diplomacy/Scouts.cs", "var middle = world.Get<Building>(square).Middle;", "The person stands before the first houses, and somebody there shows the way."),
        ("Diplomacy/JourneySteps.cs", "if (Center(world, journey.Host) is not { } place)", "ToTheKnownDoor brought the person near, and somebody there shows the way."),
        ("Diplomacy/JourneySteps.cs", "if (Center(world, host) is { } place && (Sights.Of(", "It asks at once if the city knows the place."),
        ("Diplomacy/JourneySteps.cs", "(Center(world, journey.Host) is { } place ? ErrandSteps", "The messenger or the carrier stands at the door."),
        ("Diplomacy/JourneySteps.cs", "isOwed && InStores(world, journey.Host", "The messenger or the carrier stands at the door."),
        ("Diplomacy/JourneySteps.cs", "journey.Gets.Amount == 0 && Store(world, journey.Host", "The messenger or the carrier stands at the door."),
        ("Diplomacy/JourneySteps.cs", "&& Center(world, journey.Host) is { } place)", "The messenger or the carrier stands at the door."),
        ("Diplomacy/JourneySteps.cs", "var isFair = journey.Gets.Amount == 0 || InStores(world, journey.Host", "The messenger or the carrier stands at the door."),
        ("Diplomacy/JourneySteps.cs", "return isFair && Store(world, journey.Host", "The messenger or the carrier stands at the door."),
        ("Diplomacy/JourneySteps.cs", "if (Center(world, next.Host) is { } store && Reach.At(", "The person writes news only at the store itself."),
        ("Diplomacy/Messages.cs", "StoreNews.Look(world, city, journey.Host)", "The messenger or the carrier stands at the door."),
        ("Diplomacy/Outcomes.cs", "JourneySteps.InStores(world, host, journey.Gets.Good)", "The host answers, and knows the own stores."),
        ("Diplomacy/Outcomes.cs", "choice == Choice.TakeAway && world.TryGet<Grievance>", "The host answers, and takes down the own building."),
        ("Diplomacy/Outcomes.cs", "journey.Purpose == Purpose.AskToShare && world.Has<Building>", "The host answers, and takes down the own building."),
        ("Diplomacy/Outcomes.cs", "NoticeKind.GiftCame, Severity.Info, Ownership.Middle(world, journey.Host)", "The place of a notice for the host."),
        ("Diplomacy/Outcomes.cs", "NoticeKind.TradeMissed, Severity.Warning, Ownership.Middle(world, journey.Host)", "The place of a notice for the host."),
        ("Diplomacy/Rhythm.cs", "Ownership.HasPeople(world, each) && Outlook.Knows(world, each, other)", "An empty city sends nobody, so it takes no turn from the others."),
        ("Diplomacy/Rhythm.cs", "Ownership.HasPeople(world, other)).OrderBy(", "Travellers tell on the road that nobody lives there any more. Else a messenger waits at an empty door."),
        ("Diplomacy/Raid.cs", "Ownership.HasPeople(world, item.Component.From)", "It protects the player from a second army, and a city with no people protects nobody."),
        ("Diplomacy/Raid.cs", "if (Grievances.BuildingOf(world, wrong) is { } building)", "The host gives in, and takes down the own building."),
        ("Diplomacy/Raid.cs", "Ownership.All<Duty>(world, raid.City)", "The city of the raid looks at its own soldiers."),
        ("Diplomacy/Raid.cs", "NoticeKind.SoldiersLeft, Severity.Info, Ownership.Middle(world, raid.City)", "The place of a notice for the host."),
        ("Diplomacy/Raid.cs", "world.Get<Building>(item.Entity).Kind.Drill is { SendsSoldiers: true }", "It is a building of the own city."),
        ("Diplomacy/RaidSystem.cs", "Ownership.HasPeople(world, raid.Victim)", "An empty city ends the war. Nobody decides anything with it."),
        ("Diplomacy/RaidSystem.cs", "Ownership.Middle(world, raid.City), Outlook.Middle(", "The city of the raid knows its own place."),
        ("Diplomacy/RaidSystem.cs", "Ownership.All<Duty>(world, raid.City)", "The city of the raid looks at its own soldiers."),
        ("Diplomacy/RaidSystem.cs", "Cell.Of(Ownership.Middle(world, raid.City))", "The city of the raid knows its own place."),
    ];

    [GeneratedRegex(
        @"\bworld\.All<(Building|Citizen|Needs|Stock|Pile|Household|Hands|Site|Demolition|Owner|Field|Flock|SightMap)>"
        + @"|\bworld\.(Get|TryGet|Has)<(Building|Stock|Pile|Household|Site|Demolition|Field|Flock|Heir)>"
        + @"|\b(Ownership\.(All<\w+>|HasPeople|Middle)|InStores|Store|Center|Supply\.\w+)\(world, (?!(city|victim)\b)"
        + @"|\bPantry\.\w+\(world(, 0)?(\)|, (?!(city|victim)\b|0\b))"
        + @"|\bStoreNews\.Look\(world, \w+, (?!(city|victim)\b)"
        + @"|(?<!Entity\? )\bBuildingOf\(|\bIsSolved\(world, journey\)"
        + @"|\bnew Territory\b|\bTerritory \w+ = new\b|\bPlacement\.Check\((?!.*asKnown: true)|\bFarms\.Check\((?!.*, true\))"
        + @"|\b(DealRules\.(CanGive|Lessons)|Movers\.Family)\(world, "
        + @"|\bCanals\.Check\((?!.*asKnown: true)|\bCanalRoute\.\w+\((?!.*asKnown: true)")]
    private static partial Regex Peek();

    [GeneratedRegex(@"\bAll<City>\(\)")]
    private static partial Regex EachCity();

    [GeneratedRegex(@"//.*$")]
    private static partial Regex Comment();

    private static string SimFolder([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "../../../../src/Sim"));

    [Theory]
    [InlineData("var all = Ownership.All<Building>(world, other);")]
    [InlineData("foreach (var (entity, building) in world.All<Building>())")]
    [InlineData("return Pantry.FoodDays(world, 0, partner) < 300;")]
    [InlineData("return Pantry.FuelDays(world, other) < 300;")]
    [InlineData("var held = JourneySteps.InStores(world, payer, good);")]
    [InlineData("private readonly Territory _territory = new Territory();")]
    [InlineData("private readonly Territory _territory = new();")]
    [InlineData("return Grievances.BuildingOf(world, wrong) != null;")]
    [InlineData("var type = world.Get<Building>(entity).Type;")]
    [InlineData("return world.TryGet<Building>(new(wrong.Place), out var building);")]
    [InlineData("return Placement.Check(world, place, city) == Refusal.None;")]
    [InlineData("return Canals.Check(world, way, city) == Refusal.None;")]
    [InlineData("var theirs = DealRules.Lessons(world, other, city);")]
    [InlineData("var ways = CanalRoute.ToDryFields(world, city, IsFree);")]
    public void The_check_sees_a_look_through_the_fog(string line) => Assert.Matches(Peek(), line);

    [Theory]
    [InlineData("var own = Ownership.All<Needs>(world, city).Count;")]
    [InlineData("return Pantry.FoodDays(world, 0, city) < 300;")]
    [InlineData("var news = Outlook.Stores(world, city, other);")]
    public void The_check_accepts_the_own_city_and_the_one_door(string line) => Assert.DoesNotMatch(Peek(), line);

    [Fact]
    public void The_mind_of_a_computer_city_reads_another_city_only_through_the_one_door()
    {
        var looks = Mind.SelectMany(file => File.ReadLines(Path.Combine(SimFolder(), file)).Select(line => (File: file, Line: Comment().Replace(line, "").Trim())))
            .Where(item => Peek().IsMatch(item.Line)).ToArray();
        Assert.Equal([], looks.Where(look => !Permitted.Any(item => item.File == look.File && look.Line.Contains(item.Line, StringComparison.Ordinal))));

        // A permission that nobody needs any more must go away.
        Assert.Equal([], Permitted.Where(item => !looks.Any(look => item.File == look.File && look.Line.Contains(item.Line, StringComparison.Ordinal))));
    }

    [Fact]
    public void Each_file_that_goes_through_all_cities_is_known_here()
    {
        var files = Directory.EnumerateFiles(SimFolder(), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && EachCity().IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(SimFolder(), file).Replace('\\', '/'));
        Assert.Empty(files.Except(Mind).Except(Others));
    }
}
