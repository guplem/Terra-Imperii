using System.Globalization;
using Godot;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Play;

/// <summary>What the robot does and asks about the other cities. All questions are about the neighbor of the open page, or about the first one.</summary>
internal sealed partial class Robot
{
    // `messenger:Greet` (somebody waits with it), `coming:30` (a messenger walks, and is so many metres from our square, or from our store when the city has none), `trust:8` and `trust:-5` (at least so good or so bad), `wrongs:20`,
    // `closed:1` (their doors), `deals:1`, `can-send` (the square takes the new deal), `orders:2` (so many wait for an answer), `order:Walks` (one of our orders is at this step), `promises:1` (deals that go on), `their-offer` (their messenger waits with one), `peace`, `peace:12` (one of so many seasons),
    // `answered:TooLittle` (what they said to our last deal), `exchanges:4` (what the loads of the deals are worth to them) and `relation:1` (the page is open), and `whose:2` (it is about the second neighbor).
    private bool? Neighbor(string[] parts, int number)
    {
        var world = play.World;
        if (play.Neighbor is not { } city)
        {
            return parts[0] == "relation" ? number == 0 : null;
        }
        var trust = Relations.Of(world, city, Ownership.FirstCity).Trust;
        return parts[0] switch
        {
            "messenger" => MessengerWords.Waiting(world) is { } person && world.Get<Journey>(new(person)).Purpose == Enum.Parse<Purpose>(parts[1]),
            "coming" => MessengerWords.Coming(world).Any(person => At(person).DistanceTo(Ground(Squares.Of(world, Ownership.FirstCity).Any() ? "door:Square" : "door:Store")) < number),
            "trust" => number < 0 ? trust <= number : trust >= number,
            "wrongs" => Grievances.Total(world, city, Ownership.FirstCity) is var wrongs && (number == 0 ? wrongs == 0 : wrongs >= number),
            "closed" => Relations.Of(world, city, Ownership.FirstCity).Stance == Stance.Closed == (number != 0),
            "deals" => RelationWords.Deals(world, play.Texts, city).Count == number,
            "can-send" => DealGuess.Obstacle(play.Whole, play.Texts, play.Draft) is null == (number != 0),
            "orders" => Squares.Open(play.Whole, Ownership.FirstCity) == number,
            "order" => SquareRows.Orders(play.Whole, play.Texts).Any(order => $"{order.Step}" == parts[1]) == (number != 0),
            "promises" => DealRows.Agreed(play.Whole, play.Texts, city).Count == number,
            "their-offer" => DealRows.Waiting(play.Whole, city) is not null == (number != 0),
            "peace" => parts.Length > 1 && number != 0 ? DealRules.Between(world, city, Ownership.FirstCity).Any(item => DealRules.PromisesOf(world, item.Entity).Any(known => known.Promise.Part == DealPart.PeaceFor(number)))
                : DealRules.HavePeace(world, city, Ownership.FirstCity) == (number != 0),
            "answered" => DealTalks.LastReply(world, city, Ownership.FirstCity) is { } reply && $"{reply.Why}" == parts[1],
            // The patience of a neighbor grows with each load of a deal.
            "exchanges" => Relations.Of(world, city, Ownership.FirstCity).Trade >= number,
            // The selected person is so many metres from the middle of their city.
            "beside" => play.Selection.Items is [var only] && world.Get<Sim.Core.Position>(new(only)) is var at
                && new Vector2(at.X / 1000f, at.Z / 1000f).DistanceTo(Abroad(["theirs", "0,14"])) < number,
            "foreign" => play.Selection.Items.Count(world.IsForeign) == number,
            "whose" => play.IsRelationOpen && play.Neighbor == play.Neighbors[number - 1],
            "relation" => play.IsRelationOpen == (number != 0),
            // With fog: we know where they live, our news of the place are old, and what the screen has of them.
            "met" => NeighborNews.IsMet(play.Whole, city) == (number != 0),
            "old-news" => (NeighborNews.Place(play.Whole, city) is { } place && NeighborNews.Age(play.Whole, play.Texts, place) is not null) == (number != 0),
            "near-them" => NeighborNews.Place(play.Whole, city) is { } known && play.Camera.Target.DistanceTo(new(known.X / 1000f, known.Z / 1000f)) < number,
            "strangers" => world.All<Citizen>().Count(item => world.IsForeign(item.Entity.Id)) is var strangers && (number == 0 ? strangers == 0 : strangers >= number),
            "their-houses" => world.All<Building>().Count(item => world.IsForeign(item.Entity.Id)) is var houses && (number == 0 ? houses == 0 : houses >= number),
            _ => null,
        };
    }

    // `life:Food` (the page of our own city is open there), `life:0`, `importance:WoodCamp:High`, or `traveller` (one of them speaks at the store).
    // Also `flock:Herd` while the shepherd watches the sheep on the grass, and `flock:home`.
    // `achievements:1`: the page of the achievements is open.
    private bool? Life(string[] parts, int number) => parts[0] == "achievements" ? play.IsAchievementsOpen == (number != 0) : parts[0] == "traveller" ? GrowthWords.Speaker(play.World) is not null
        : parts[0] == "shelf" ? play.ShelvesOf(new(play.Selection.Items[0])).First(row => $"{row.Good}" == parts[1]) is var row && Told($"{row.Least}:{row.Most}:{(row.IsOwn ? "own" : "city")}").EndsWith(string.Join(':', parts[2..]), StringComparison.Ordinal)
        // The city lacks this good for the site that is selected.
        : parts[0] == "short" ? Terra.Play.Panels.GoodCounts.Site(play.World, play.Texts, new(play.Selection.Items[0])).Any(good => $"{good.Good}" == parts[1] && good.IsShort) == (number != 0)
        // The line below the name of the selected building, such as `now:site-people`.
        : parts[0] == "now" ? Terra.Play.Panels.BuildingNow.Of(play.World, play.Texts, play.Selection.Items[0]).Words == play.Texts[$"brief.{parts[1]}"]
        : parts[0] == "importance" ? $"{play.ImportanceOf(Enum.Parse<Sim.Buildings.BuildingType>(parts[1]))}" == parts[2]
        : parts[0] == "flock" ? parts[1] == "home" ? Sim.Herding.Flocks.IsHome(play.World, play.World.All<Sim.Herding.Flock>()[0].Entity) : play.World.All<Sim.Actions.Doing>().Any(item => item.Component.Act.Deed == Sim.Actions.Deed.Herd)
        // `counted:TreesCut:3`: the imperium did it so many times, and the open page of the statistics shows the true number.
        : parts[0] == "counted" ? IsCounted(Enum.Parse<Sim.History.Statistic>(parts[1]), number)
        // `zoom:30`: how far the camera is, in whole meters.
        : parts[0] == "zoom" ? Mathf.RoundToInt(play.Camera.View.Zoom) == number
        : parts[0] != "life" ? null : number == 0 ? !play.IsLifeOpen : play.IsLifeOpen && $"{play.LifePage}" == parts[1];

    private bool IsCounted(Sim.History.Statistic statistic, int least) =>
        Terra.Play.History.StatisticWords.Of(play.World, play.Texts).Rows.FirstOrDefault(row => row.Statistic == statistic) is { } row
        && Sim.History.Statistics.Of(play.World).Total[statistic] >= least
        && GetTree().Root.FindChild($"Statistic{statistic}", owned: false) is Control { AccessibilityName: var shown } && shown == $"{row.Name}: {row.Total}";

    // `knowledge:1` (the page is open), `piece:Bricks` (it shows this one), `study:TreesCut` (the player chose it for the school), `practiced:TreesCut:8` (the lessons added so much), `chosen:TreesCut` (the panel of the school shows it), `tally:Carpentry:3:8` (3 from work and 8 from the school) and `knows:Mortar` or `knows:Mortar:0`.
    private bool? Knowledge(string[] parts, int number)
    {
        Piece Named() => Enum.Parse<Piece>(parts[1]);
        var known = KnowledgeRules.Of(play.World);
        return parts[0] switch
        {
            "knowledge" => play.IsKnowledgeOpen == (number != 0),
            "piece" => play.IsKnowledgeOpen && play.Piece == Named(),
            "study" => parts[1] == "0" ? known?.Study is null : $"{known?.Study}" == parts[1],
            // The card of a land has the same question, and its name is no practice.
            "chosen" => !Enum.TryParse<Sim.History.Statistic>(parts[1], out _) ? null : GetTree().Root.FindChild($"Practice{parts[1]}", owned: false) is Knowledge.PracticeTile { IsNow: true },
            "tally" => play.IsKnowledgeOpen && Headway.Of(play.World, known!, Sim.Civilizations.Culture.PeopleOf(play.World).Row(Named())!) is var way && way.Work == int.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) && way.School == number,
            "practiced" => known?.School[Enum.Parse<Sim.History.Statistic>(parts[1])] >= number,
            "knows" => (known?.Knows(Named()) == true) == (number != 0),
            _ => null,
        };
    }

    // The plate on the left: `lesson:Build` (this lesson stands there), `lesson:0` (none does), `hand:Shrine` (the player holds this building) and `suggests:1` (a good place fits it).
    private bool? Plate(string[] parts, int number) => parts[0] switch
    {
        "lesson" => (play.Tutor.Current?.Name ?? "0") == parts[1],
        "hand" => $"{play.Held?.Type}" == parts[1],
        "suggests" => play.Suggested is { } place && play.Held is { } held && held.Type == place.Type
            && Placement.Check(play.World, place, Ownership.FirstCity) == Refusal.None == (number != 0),
        _ => null,
    };

    private Vector2 At(int person) => play.World.Get<Sim.Core.Position>(new(person)) is var at ? new(at.X / 1000f, at.Z / 1000f) : default;

    // `traveller`, `their-person`, `their-tree` (the nearest one to their houses), `messenger`, `theirs:0,20` in metres from the middle of their city, or `their-place:Hut:0,20` in cells: the nearest
    // place there where the building fits.
    private Vector2 Abroad(string[] parts)
    {
        if (parts[0] is "cart" or "wheels" or "team")
        {
            return CartPlace(parts);
        }
        var world = play.World;
        if (parts[0] is "messenger" or "traveller")
        {
            // Where the screen draws the person: a messenger who waits also walks about.
            var guest = parts[0] == "messenger" ? MessengerWords.Waiting(world) : GrowthWords.Speaker(world);
            return shown(guest ?? throw new InvalidOperationException($"No {parts[0]} waits.")) is { } drawn
                ? new(drawn.X, drawn.Z)
                : throw new InvalidOperationException($"The screen does not show the {parts[0]}.");
        }
        if (parts[0] == "their-person")
        {
            var place = world.Get<Sim.Core.Position>(world.All<Citizen>().Select(item => item.Entity).First(person => Ownership.Of(world, person) == play.Neighbor && CanClick(person)));
            return new(place.X / 1000f, place.Z / 1000f);
        }
        if (parts[0] == "their-house")
        {
            var house = world.All<Building>().First(item => item.Component.Type == BuildingType.Hut && Ownership.Of(world, item.Entity) == play.Neighbor).Component.Middle;
            return new(house.X / 1000f, house.Z / 1000f);
        }
        if (parts[0] == "own-home")
        {
            // The home of the selected person.
            var own = world.Get<Building>(new(world.Get<Sim.Homes.Resident>(new(play.Selection.Items[0])).Home)).Middle;
            return new(own.X / 1000f, own.Z / 1000f);
        }
        var middle = Ownership.Middle(world, play.Neighbor ?? throw new InvalidOperationException("No neighbor."));
        if (parts[0] == "their-tree")
        {
            return world.All<Sim.Terrain.Tree>().Select(item => world.Get<Sim.Core.Position>(item.Entity)).Select(at => new Vector2(at.X / 1000f, at.Z / 1000f))
                .MinBy(at => at.DistanceTo(new(middle.X / 1000f, middle.Z / 1000f)));
        }
        var wish = Pair(parts[^1]);
        if (parts[0] == "theirs")
        {
            return new Vector2(middle.X / 1000f, middle.Z / 1000f) + wish;
        }
        var (start, there) = (Cell.Of(world.All<SimLand>()[0].Component.Start), Cell.Of(middle));
        var draft = Demo.Near(world, Enum.Parse<BuildingType>(parts[1]), there.C - start.C + (int)wish.X, there.R - start.R + (int)wish.Y, 0)
            ?? throw new InvalidOperationException("Nothing fits.");
        return new(draft.Building.Middle.X / 1000f, draft.Building.Middle.Z / 1000f);
    }
}
