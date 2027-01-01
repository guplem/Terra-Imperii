using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>For how long an order counts.</summary>
public enum Lasts : byte
{
    Once,

    /// <summary>Until the player changes it.</summary>
    FromNowOn,

    /// <summary>A walk, and then a short wait.</summary>
    Go,
}

/// <summary>
/// One action before it happens: what it is, and what follows from it. The pointer, the list of a long click and later the
/// direct control show the same row, so it knows nothing about a mouse.
/// </summary>
/// <param name="Sign">The sign of the action, or No.</param>
/// <param name="Title">The deed.</param>
/// <param name="Result">The consequence. It is empty when a refusal says all.</param>
/// <param name="Lasts">For how long it counts.</param>
/// <param name="Orders">What the rules get. A refusal has none.</param>
/// <param name="IsQuiet">A walk over bare ground, which needs no words.</param>
public sealed record Foretold(Answer Sign, string Title, string Result, Lasts Lasts, IReadOnlyList<Order> Orders, bool IsQuiet = false)
{
    public bool IsRefused => Sign == Answer.No;

    /// <summary>The people stay there until the player releases them, or until the site is ready.</summary>
    public bool HasPin => Orders.Any(order => order is AssignJob { IsForADay: false } or ChooseKeeper or MoveHome);

    /// <summary>The things of the world that the orders touch, for the marks on the ground.</summary>
    public IReadOnlyList<int> Touched { get; } =
    [
        .. Orders.SelectMany(order => order switch
        {
            Send send => (int[])[send.Errand.To, send.Errand.From],
            AssignJob job => [job.Workplace],
            ChooseKeeper keeper => [keeper.Home],
            MoveHome move => [move.Home],
            GoOut visit => [visit.Building],
            _ => [],
        }).Where(id => id != 0).Distinct(),
    ];

    /// <summary>Two rows that say the same are equal, so the screen draws them again only after a change.</summary>
    public bool Says(Foretold? other) => other is not null && (Sign, Title, Result, IsQuiet) == (other.Sign, other.Title, other.Result, other.IsQuiet);
}

/// <summary>
/// Says in words what an answer to a click will do. The words come from the orders and the rules, so they cannot promise
/// another thing.
/// </summary>
public sealed class DeedWords(World world, Texts texts, Ways ways, Territory borders)
{
    /// <summary>The player holds Shift: all of it comes after the orders before.</summary>
    public bool IsLater { get; init; }

    /// <summary>This person has an order already, so the next one with Shift comes after it.</summary>
    public Func<int, bool> HasSteps { get; init; } = _ => false;

    private delegate (string Title, string Result) Row(DeedWords words, Response response, int target);

    // Each answer that sends somebody has its words here. A test names an `order.*` key that is in no list.
    private static readonly Dictionary<string, (Lasts Lasts, Row Row)> Rows = new(
        GatherClick.Answers.Select(key => KeyValuePair.Create(key, (Lasts.Once, (Row)((words, response, target) => words.Gather(response, target)))))
            .Concat(HuntClick.Answers.Select(key => KeyValuePair.Create(key, (Lasts.Once, (Row)((words, response, target) => words.Hunt(response, target)))))))
    {
        ["order.go"] = (Lasts.Go, (words, response, target) => (words.Walk(target), words.Wait(response))),
        ["order.chop"] = (Lasts.Once, (words, response, _) => words.Chop(response)),
        ["order.build"] = (Lasts.Once, (words, response, target) => (words.Named(IsDay(response) ? "deed.help-day" : "deed.build", target), words.Build(response, target))),
        ["order.demolish"] = (Lasts.Once, (words, response, target) => (words.Named(IsDay(response) ? "deed.help-day" : "deed.demolish", target), words.TakeDown(response, target))),
        ["order.work"] = (Lasts.FromNowOn, (words, response, target) => words.Work(response, target)),
        ["order.work-some"] = (Lasts.FromNowOn, (words, response, target) => words.Work(response, target)),
        ["order.live-here"] = (Lasts.FromNowOn, (words, response, target) => (words.Say("deed.live-here"), words.MoveIn(response, target))),
        ["order.keep-home"] = (Lasts.FromNowOn, (words, _, _) => (words.Say("deed.keep-home"), words.Say("deed.keep-home.then"))),
        ["order.carry"] = (Lasts.Once, (words, response, _) => words.Carry(response)),
        ["order.bring-logs"] = (Lasts.Once, (words, response, _) => (words.Say("deed.bring-logs"), words.Say("deed.bring-logs.then"))),
        ["order.hold"] = (Lasts.Once, (words, response, _) => (words.Say("deed.keep-tool"), words.Say("deed.keep-tool.then"))),
        ["order.cart-home"] = (Lasts.Once, (words, _, _) => (words.Say("deed.cart-home"), words.Say("deed.cart-home.then"))),
        ["order.mourn"] = (Lasts.Once, (words, response, _) => (words.Say("deed.mourn"), words.Say("deed.mourn.then", response))),
        ["order.out.Browse"] = (Lasts.Once, (words, response, target) => (words.Walk(target), words.Say("deed.out.Browse.then", response))),
        ["order.out.Pray"] = (Lasts.Once, (words, response, target) => (words.Walk(target), words.Say("deed.out.Pray.then", response))),
        ["order.attack"] = (Lasts.FromNowOn, (words, response, _) => (words.Say("deed.attack"), words.Enlist("deed.attack.then", response))),
        ["order.attack-in-peace"] = (Lasts.FromNowOn, (words, response, target) => (words.About("deed.attack.person", target), Sentences(words.Say("order.attack-in-peace"), words.Enlist("deed.attack.then", response)))),
        ["order.advance"] = (Lasts.FromNowOn, (words, response, _) => (words.Say("deed.advance"), words.Enlist("deed.advance.then", response))),
        ["order.escort"] = (Lasts.FromNowOn, (words, response, target) => (words.About("deed.escort", target), words.Say("deed.advance.then", response))),
    };

    /// <summary>The answers that have words here.</summary>
    public static IEnumerable<string> Known => Rows.Keys;

    /// <summary>The answers that send nobody. Their words are the reason itself, before the click and after it.</summary>
    public static readonly IReadOnlyList<string> Refusals =
    [
        "order.no-way", "order.no-store", "order.stone-needs-quarry", "order.cart-led", "order.out-full", "order.out-young",
        "order.no-child", "order.no-traveller", "order.no-enemy", "order.no-friend", "order.family-shelf", "order.bring-where", "order.no-need", "order.home-full",
        .. GatherClick.Refusals, .. HuntClick.Refusals,
    ];

    /// <summary>A walk to a place that nobody saw yet. The pointer must not tell what is there.</summary>
    public Foretold IntoTheUnknown() => new(Answer.Go, texts["deed.go"], "", Lasts.Go, [], true);

    /// <summary>The row for goods that look for a place.</summary>
    public Foretold Of(Portion portion, Response? response, int target) => response is { Answer: not Answer.No }
        ? Of(response, target)
        : new(Answer.Carry, texts["deed.bring-to", texts[$"units.{portion.Good}", portion.Each]], target <= 0 || response is null ? "" : texts[response.Text], Lasts.Once, []);

    /// <summary>The row for an answer to a click on this target.</summary>
    /// <param name="response">The answer.</param>
    /// <param name="target">The thing below the pointer, or 0.</param>
    /// <param name="selected">The people who asked. Some of them can have no part in it.</param>
    public Foretold Of(Response response, int target, int selected = 0)
    {
        if (response.Answer == Answer.No)
        {
            return new(Answer.No, texts[response.Text], "", Lasts.Once, []);
        }
        target = SmartClick.Under(world, target);
        var (lasts, row) = Rows[response.Text];
        var (title, result) = row(this, response, target);
        var some = response.Orders.Count < selected && response.Orders.Count > 0 && Doers(response).First() is AssignJob or GoOut ? texts["deed.some", response.Orders.Count, selected] : "";
        title = SmartClick.TakesTime(response) && Doers(response).Any(order => HasSteps(PersonOf(order))) ? texts["then", $"{char.ToLowerInvariant(title[0])}{title[1..]}"] : title;
        return new(response.Answer, title, Sentences(Before(response), result, some), lasts, response.Orders, !IsLater && target == 0 && response.Text == "order.go" && !EndsDuty(response) && Swimmers(response) == 0);
    }

    // Whom the player sent to a far work still goes there, and a home far from each store has long walks for the food.
    private string MoveIn(Response response, int home)
    {
        var person = response.Orders.OfType<MoveHome>().First().Person;
        var family = Moves.Family(world, new(person));
        var place = world.Get<Building>(new(home));
        var walkers = family.Count(one => world.TryGet<Job>(one, out var job) && HireSystem.Stays(world, one)
            && world.TryGet<Building>(new(job.Workplace), out var work) && HomeSystem.Metres(place, work) > NearStore.LongWalk);
        // The same number as in the notice, because a river can lie before a near store.
        var isFar = world.TryGet<NearStore>(new(home), out var near) && near.Metres > NearStore.LongWalk;
        return Sentences(
            texts[family.Count == 1 ? "deed.live-here.then.one" : "deed.live-here.then", family.Count, PersonWords.Name(world, texts, person)],
            walkers > 0 ? texts["deed.live-here.far-work"] : "",
            isFar ? texts["deed.live-here.no-store"] : "");
    }

    // The old load and the old weapons, which the rules take away without a question.
    private string Before(Response response)
    {
        var duty = EndsDuty(response) ? texts["deed.ends-duty"] : "";
        if (IsLater || response.Orders is not [Send { Errand: var errand, Person: var person }] || world.Get<Hands>(new(person)) is not { Load: not Good.None } hands
            || (errand.Kind == ErrandKind.Haul && errand.By == 0 && (hands.Load == errand.Good || errand.From == 0)))
        {
            return duty;
        }
        return Sentences(duty, texts["deed.put-down", texts[$"units.{hands.Load}", hands.Amount]]);
    }

    private bool EndsDuty(Response response) => Doers(response).Any(order => order is not StartDuty && PersonOf(order) is var person && world.Has<Duty>(new(person)));

    // Who has no way on foot. A swim makes them wet, and in winter cold.
    private int Swimmers(Response response) => response.Orders.Count(order => order switch
    {
        Perform { Act: { Deed: Sim.Actions.Deed.Walk, Place: { } goal } } walk => Swims(walk.Person, Cell.Of(goal)),
        _ => false,
    });

    private bool Swims(int person, Cell goal) => !ways.CanReach(world, Cell.Of(world.Get<Position>(new(person))), goal);

    private string Wait(Response response) => Swimmers(response) is > 0 and var wet ? texts["deed.go.swim", wet] : Say("deed.go.then", response);

    // A soldier has no other work, and does not get the old one back after the duty.
    private string Enlist(string key, Response response)
    {
        var left = Left(response.Orders.OfType<StartDuty>().Select(duty => duty.Person));
        return Sentences(Say(key, response), left.Length > 0 ? Leaves(left) : "");
    }

    private Building[] Left(IEnumerable<int> people, int next = 0) =>
        [.. people.Select(person => world.TryGet<Job>(new(person), out var job) ? job.Workplace : 0).Where(place => place != next && world.Has<Building>(new(place))).Select(place => world.Get<Building>(new(place)))];

    private string Leaves(Building[] left) => texts["deed.work.leaves", left.Length, BuildingWords.Name(world, texts, left[0])];

    private static IEnumerable<Order> Doers(Response response) => response.Orders.DistinctBy(PersonOf);

    private static int PersonOf(Order order) => order switch
    {
        Send send => send.Person,
        Perform perform => perform.Person,
        AssignJob assign => assign.Person,
        ChooseKeeper keeper => keeper.Person,
        MoveHome move => move.Person,
        GoOut visit => visit.Person,
        StartDuty duty => duty.Person,
        AddStep add => PersonOf(add.Order),
        _ => 0,
    };

    private string Say(string key) => texts[key];

    private string Say(string key, Response response) => texts[key, response.Orders.Count];

    private string About(string key, int person) => texts[key, PersonWords.Name(world, texts, person)];

    private string Named(string key, int building) => texts[key, BuildingWords.Name(world, texts, world.Get<Building>(new(building)))];

    private string Walk(int target)
    {
        var kind = Kind.Of(world, target);
        return kind.IsPerson ? About("deed.go.person", target)
            : world.Has<Site>(new(target)) ? texts["deed.go.to", texts["deed.to-this-site"]]
            : world.TryGet<Building>(new(target), out var building) ? texts["deed.go.to", To(building)]
            : texts["deed.go"];
    }

    private string To(Building building) => texts.In(building.Builders)[$"to.{building.Type}"];

    private (string Title, string Result) Chop(Response response)
    {
        Send[] sends = [.. response.Orders.Cast<Send>()];
        int[] trees = [.. sends.Select(send => send.Errand.To).Distinct()];
        var title = trees.Length > 1 ? texts["deed.chop.many", trees.Length] : texts[$"deed.chop.{world.Get<Tree>(new(trees[0])).Kind}"];

        // The rules ask the same rule when the tree lies there.
        var rule = new FirstLoad(world, ways, [.. sends.Select(send => send.Person)]);
        var left = trees.ToDictionary(tree => tree, tree => Timber.Logs(world.Get<Tree>(new(tree))));
        List<(int Person, Errand Load)> loads = [];
        foreach (var send in sends)
        {
            var tree = send.Errand.To;
            if (rule.Of(new(send.Person), new(tree), Cell.Of(world.Get<Position>(new(tree))), left[tree]) is { } load)
            {
                left[tree] -= load.Amount;
                loads.Add((send.Person, load));
            }
        }
        if (loads.Count == 0)
        {
            return (title, Sentences(texts["deed.chop.stay"], Foreign(trees)));
        }
        var logs = texts[$"units.{Good.Wood}", loads.Sum(item => item.Load.Amount)];
        string[] places = [.. loads.Select(item => Into(item.Person, item.Load.To)).Distinct()];
        return (title, Sentences(
            places is [var place] ? texts["deed.chop.bring", loads.Count, logs, place] : texts["deed.chop.apart", loads.Count, logs],
            Rest(rule, sends[0].Person, left),
            Foreign(trees)));
    }

    // The first load goes where the answer says, and the led person does the same deed with the same words.
    private (string Title, string Result) Gather(Response response, int source) => (Say($"hand.Gather.{world.Get<Wild>(new(source)).Type}"), Say(response.Text));

    // The first hunter tells the chance. A better spear is the reason to make one.
    private (string Title, string Result) Hunt(Response response, int herd)
    {
        var first = (Send)response.Orders[0];
        var spear = first.Errand.From != 0 ? first.Errand.Good : world.Get<Hands>(new(first.Person)).Tool;
        return (Say($"hand.Throw.{world.Get<WildHerd>(new(herd)).Type}"), Sentences(Say(response.Text), HuntWords.Chance(world, texts, first.Person, spear)));
    }

    private string Rest(FirstLoad rule, int person, Dictionary<int, int> left)
    {
        int[] trees = [.. left.Where(item => item.Value > 0).Select(item => item.Key)];
        return trees.Length == 0 ? "" : texts[trees.Any(tree => rule.HasPlace(new(person), Cell.Of(world.Get<Position>(new(tree))))) ? "deed.chop.rest" : "deed.chop.rest.stays"];
    }

    // One tree is nothing for a neighbor. The rules say when it is too much.
    private string Foreign(int[] trees)
    {
        Position[] places = [.. trees.Select(tree => world.Get<Position>(new(tree)))];
        if (places.Select(HostOf).FirstOrDefault(city => city is not (null or Ownership.FirstCity)) is not { } host)
        {
            return "";
        }
        var isTooMany = Grievances.IsTooMany(world, host, Ownership.FirstCity, places.Where(place => HostOf(place) == host));
        return texts[isTooMany ? "deed.chop.foreign.many" : "deed.chop.foreign.few", RelationWords.Name(world, host)];

        int? HostOf(Position place) => borders.At(world, Cell.Of(place));
    }

    // "Home", "to the store" or "to a building site".
    private string Into(int person, int place, string site = "deed.to-site") =>
        world.TryGet<Resident>(new(person), out var resident) && resident.Home == place ? texts["deed.home"]
        : world.Has<Site>(new(place)) ? texts[site]
        : To(world.Get<Building>(new(place)));

    // The people of a site do all of its work, one step after another, until it is ready.
    private string Build(Response response, int target)
    {
        var site = new Entity(target);
        var lacks = SiteWords.Lacks(world, site, SiteWords.There(world));
        return Sentences(
            texts[IsDay(response) ? "deed.work.day.then" : Construction.IsClear(world, site) ? "deed.build.then" : "deed.build.trees", response.Orders.Count],
            lacks.Total == 0 ? "" : texts["deed.build.waits", BuildingWords.Price(texts, lacks), response.Orders.Count],
            Changes(response, target));
    }

    private string TakeDown(Response response, int target) => Sentences(IsDay(response) ? texts["deed.work.day.then", response.Orders.Count] : "", texts["deed.demolish.then"], Changes(response, target));

    private static bool IsDay(Response response) => response.Orders.All(order => order is AssignJob { IsForADay: true });

    // Who leaves another work for this one, and who loses the place here.
    private string Changes(Response response, int workplace)
    {
        int[] people = [.. response.Orders.OfType<AssignJob>().Select(order => order.Person)];
        var left = Left(people, workplace);
        var leavers = HireSystem.Leavers(world, new(workplace), people);
        return Sentences(
            left is [var old] && old.Type == world.Get<Building>(new(workplace)).Type ? texts["deed.work.leaves.same"] : left.Length > 0 ? Leaves(left) : "",
            leavers.Count > 0 ? texts["deed.work.goes", leavers.Count, PersonWords.Name(world, texts, leavers[0].Id)] : "");
    }

    private string ByCart(Response response) => response.Orders.Any(order => order is Send { Errand.By: not 0 }) ? texts["deed.carry.cart"] : "";

    // Nobody divides a load before the way. The rest in the hands goes on to a place with room, and a cart keeps it.
    private string TooMuch(Response response)
    {
        foreach (var group in response.Orders.OfType<Send>().Where(send => send.Errand.Kind == ErrandKind.Haul).GroupBy(send => (send.Errand.To, send.Errand.Good)))
        {
            var room = Storage.Room(world, new(group.Key.To), group.Key.Good);
            if (group.Sum(Brings) > room)
            {
                return texts[group.Any(send => send.Errand.By != 0) ? "deed.carry.room.cart" : "deed.carry.room", texts[$"units.{group.Key.Good}", room]];
            }
        }
        return "";
    }

    // A cart with goods goes there with all of them.
    private int Brings(Send send) => send.Errand is { By: not 0, From: 0 } cart ? Storage.Held(world, new(cart.By), cart.Good)
        : HasIt(send) ? world.Get<Hands>(new(send.Person)).Holds(send.Errand.Good) : send.Errand.Amount;

    private (string Title, string Result) Work(Response response, int workplace)
    {
        AssignJob[] orders = [.. response.Orders.Cast<AssignJob>()];
        int[] people = [.. orders.Select(order => order.Person)];
        var isDay = IsDay(response);
        var title = Named(isDay ? "deed.work.day" : "deed.work", workplace);
        var stays = texts[isDay ? "deed.work.day.then" : "deed.work.stays", people.Length];
        Job?[] jobs = [.. people.Select(person => world.TryGet<Job>(new(person), out var job) ? job : null)];
        if (jobs.All(job => job?.Workplace == workplace))
        {
            return (title, isDay ? stays
                : jobs.All(job => job is { IsFixed: true, Until: 0 }) ? texts["deed.work.already.fixed", people.Length]
                : Sentences(texts["deed.work.already", people.Length], stays));
        }
        return (title, Sentences(stays, Changes(response, workplace)));
    }

    private (string Title, string Result) Carry(Response response)
    {
        Send[] sends = [.. response.Orders.Cast<Send>()];
        var from = sends.Select(send => send.Errand.From).FirstOrDefault(place => place != 0);
        var good = sends[0].Errand.Good;
        var left = from == 0 || !world.Has<Pile>(new(from)) ? 0 : Storage.Held(world, new(from), good) - sends.Where(send => !HasIt(send)).Sum(send => send.Errand.Amount);
        return (texts["deed.carry", Units(response), Into(sends[0].Person, sends[0].Errand.To, "deed.to-this-site")], Sentences(
            ByCart(response),
            TooMuch(response),
            left > 0 ? texts["deed.carry.left", texts[$"units.{good}", left]] : texts["deed.then", sends.Length]));
    }

    // Who already holds the good goes straight to the place with this load, and fetches no more.
    private bool HasIt(Send send) => send.Errand is { By: 0, From: not 0 } && world.Get<Hands>(new(send.Person)).Holds(send.Errand.Good) > 0;

    private string Units(Response response) => string.Join(texts["and"], response.Orders.OfType<Send>().Where(send => send.Errand.Kind == ErrandKind.Haul)
        .GroupBy(send => send.Errand.Good)
        .Select(group => texts[$"units.{group.Key}", group.Sum(Brings)]));

    private static string Sentences(params string[] parts) => string.Join(". ", parts.Where(part => part.Length > 0));
}
