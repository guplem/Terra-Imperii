using System.Runtime.CompilerServices;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Play.Words;

/// <summary>One goal: a number of ready buildings, or the wood for the winter.</summary>
/// <param name="Name">The key of the texts is <c>goal.</c> and this name.</param>
/// <param name="Count">How many ready buildings of these roles.</param>
/// <param name="Roles">Any of them counts. It is empty for the goal of the wood.</param>
public sealed record Goal(string Name, int Count, params Role[] Roles)
{
    /// <summary>The roles that its own text names.</summary>
    public IReadOnlyList<Role> Names { get; init; } = Roles;

    /// <summary>The buildings of this city for these roles, the simplest first. Each one counts.</summary>
    public IReadOnlyList<BuildingType> Types { get; init; } = [];

    /// <summary>Only buildings of this stage or a later one count. A shrine is no answer to a wish for a rich life.</summary>
    public int LeastStage { get; init; }

    /// <summary>Its own text names a role that these people lack, so a general one takes its place.</summary>
    public bool IsGeneral { get; init; }

    /// <summary>Only buildings with this good in their price count, such as a house of brick.</summary>
    public Good MadeOf { get; init; }

    /// <summary>The goal is the first piece of this good, and not a building.</summary>
    public Good Makes { get; init; }
}

/// <summary>
/// Calm goals after the first hints, from water to a good life. They read the world, so a player can do them in
/// another order, and a loaded game goes on in the right place. Nothing bad happens without them.
/// </summary>
public static class Goals
{
    private const string Winter = "Winter";
    private const string School = "School";
    private const string Coins = "Coins";
    private const int LastCall = 60 * World.TicksPerSecond;

    // The goals of the food chain. Another workplace in the chain of a people gets the general text.
    private static readonly Goal[] OfFood =
    [
        new("Mill", 1, Role.Mill) { Names = [Role.Farm, Role.Mill] },
        new("Bakery", 1, Role.Kitchen) { Names = [Role.Mill, Role.Water, Role.Kitchen] },
    ];

    // The first half hour of people who begin with mud and straw. Each one is a good that the next ones need, or a joy.
    private static readonly Goal[] OfHands =
    [
        new("Straw", 1, Role.Gather),
        new("Tools", 1, Role.Tools),
        new("NewHome", 4, Role.Home),
        new("Well", 1, Role.Water),
        new("Shrine", 1, Role.Temple),
    ];

    private static readonly Goal Well = new("Well", 1, Role.Water);
    private static readonly Goal ClayPit = new("ClayPit", 1, Role.Clay);
    private static readonly Goal FirstBread = new("FirstBread", 1) { Makes = Good.Bread };
    private static readonly Goal Quarry = new("Quarry", 1, Role.Stone);

    private static readonly Goal Kiln = new("Kiln", 1, Role.Kiln);

    private static readonly Goal[] OfLife =
    [
        // A hut needs no stone, so it comes before the store.
        new("Homes", 5, Role.Home),
        new("Store", 2, Role.Store), new(Winter, 0),

        // The coins come with it, so it is a goal of its own.
        new(Coins, 1, Role.Market),
        new(School, 1, Role.School),
        Kiln, new("BrickHouse", 1, Role.Home) { MadeOf = Good.Bricks },
        new("GoodLife", 1, Role.Temple) { LeastStage = 3 },
    ];

    // One list for each of the two questions of `Make`.
    private static readonly ConditionalWeakTable<PeopleKind, IReadOnlyList<Goal>[]> Lists = [];

    /// <summary>The goals of the people of this city. They never name a building that these people lack.</summary>
    /// <remarks>
    /// The quarry comes before the food, because the few stones of the start are nearly gone after the food. A quarry
    /// needs no stone. On a land to explore, somebody must find the rock first, so there the food comes before it.
    /// </remarks>
    public static IReadOnlyList<Goal> Steps(World world) =>
        Lists.GetValue(Culture.PeopleOf(world), people => [Make(people, false, false), Make(people, true, false), Make(people, false, true), Make(people, true, true)])
            [(Vision.Of(world).IsMapKnown ? 1 : 0) + (Digging.Exists(world, Good.Clay) ? 2 : 0)];

    /// <param name="people">Who lives in the city.</param>
    /// <param name="isStoneFirst">The player knows the map, so the quarry can come before the food.</param>
    /// <param name="hasClay">The land has clay. A land from an old save has none, and its first kitchen is the one of stone.</param>
    private static List<Goal> Make(PeopleKind people, bool isStoneFirst, bool hasClay)
    {
        // The village starts with a farm.
        var food = people.FoodChain.Where(role => role != Role.Farm)
            .Select(role => OfFood.FirstOrDefault(goal => goal.Roles.Contains(role)) ?? new($"{people.First(role)}", 1, role) { IsGeneral = true });

        // An oven of clay needs no stone, and loose stones are enough for the mill. So its bread comes before the quarry.
        var hasOven = hasClay && HasOne(Role.Clay) && people.Of(people.First(Role.Kitchen)).Cost[Good.Clay] > 0;
        Goal[] middle = hasOven ? [ClayPit, .. food.Select(goal => goal.Roles.Contains(Role.Kitchen) ? goal with { Name = "Oven" } : goal), FirstBread, Quarry]
            : isStoneFirst ? [Quarry, .. food] : [.. food, Quarry];
        List<Goal> steps = [];
        foreach (var goal in (Goal[])[.. people.All(Role.Gather).Count > 0 ? OfHands : [Well], .. middle, .. OfLife.Where(goal => (hasClay && HasOne(Role.Kiln)) || goal.MadeOf == Good.None)])
        {
            Role[] roles = [.. goal.Roles.Where(role => HasOne(role) && (role != Role.Kiln || hasClay))];

            // A place that cooks and also makes the life good is one goal and not two.
            if (goal.Name == Winter || goal.Makes != Good.None || (roles.Length > 0 && !steps.Any(step => step.MadeOf == goal.MadeOf && roles.All(step.Roles.Contains) && step.Count >= goal.Count && step.Types.All(type => people.Of(type).Stage >= goal.LeastStage))))
            {
                steps.Add(goal with { Roles = roles, Types = [.. roles.SelectMany(role => people.All(role).Where(type => people.Of(type).Stage >= goal.LeastStage && IsMadeOf(goal, people.Of(type)) && (hasClay || people.Of(type).Cost[Good.Clay] == 0)))], IsGeneral = goal.IsGeneral || !goal.Names.All(HasOne) });
            }
        }
        return steps;

        bool HasOne(Role role) => people.All(role).Count > 0;
    }

    /// <summary>The goal of the wood is the next one from the first summer until the first winter. Then it is too late.</summary>
    public static bool IsTimeForWood(World world) => world.Now is >= Calendar.TicksPerDay and < 3 * Calendar.TicksPerDay;

    /// <summary>The last minute of the autumn. Before it, a new site can still take the wood.</summary>
    public static bool IsLastCallForWood(World world) => IsTimeForWood(world) && world.Now >= (3 * Calendar.TicksPerDay) - LastCall;

    public static bool IsWood(World world, int step) => Steps(world)[step].Name == Winter;

    /// <summary>The second half of the first autumn. Nobody begins something new then, because each log is for the winter.</summary>
    public static bool IsLateAutumn(World world) => world.Now is >= 5 * Calendar.TicksPerDay / 2 and < 3 * Calendar.TicksPerDay;

    /// <summary>It is too late for the goal of the wood, but the homes still need their logs more than a school.</summary>
    internal static bool IsFirstWinter(World world) => world.Now is >= 3 * Calendar.TicksPerDay and < Calendar.TicksPerYear;

    internal static bool IsSchool(World world, int step) => Steps(world)[step].Name == School;

    /// <summary>
    /// The goal waits, so the wishes of the people have their time. The city must learn something or grow first, and that can take
    /// an hour. Or it is a school in the first spring: nobody speaks of the winter then, and a school takes wood.
    /// </summary>
    internal static bool IsLater(World world, int step) => Steps(world)[step] is { Makes: not Good.None } first
        ? IsLateAutumn(world) && !world.Ours<Building>().Any(item => item.Component.Kind.Recipe?.Out == first.Makes)
        : Steps(world)[step] is { Types.Count: > 0 } goal
        && ((goal.Name == School && world.Now < Calendar.TicksPerDay)
            || (IsLateAutumn(world) && Sites(world, goal).Length == 0)
            || (goal.Types.All(type => !IsPossible(world, type)) && ToLearn(world, goal) is null));

    // What the school must teach for the market or the kiln. The player chooses it, so the goal does not wait for the first pay in silence.
    private static Piece? ToLearn(World world, Goal goal) =>
        (goal.Name == Coins || goal.Name == Kiln.Name) && goal.Types is [var type, ..] && StageRules.IsOpen(world, type) && HasReadySchool(world) ? KnowledgeRules.Lacks(world, type)?.Piece : null;

    private static bool HasReadySchool(World world) => world.Ours<Building>().Any(item => item.Component.Role == Role.School && Storage.IsReady(world, item.Entity));

    // The city knows how, and its stage has it. No goal asks for something else.
    private static bool IsPossible(World world, BuildingType type) => KnowledgeRules.Check(world, type, Ownership.FirstCity) is not (Refusal.NotKnown or Refusal.LaterStage);

    public static bool IsDone(World world, int step) => Steps(world)[step] is var goal && goal.Name == Winter
        ? Spare(world) >= Logs(world)
        : Ready(world, goal) >= goal.Count || (goal.Name == ClayPit.Name && world.Ours<Building>().Any(item => item.Component.Role == Role.Kitchen && Storage.IsReady(world, item.Entity)))
            || (IsOfVillage(goal) && (HasReadySchool(world) || world.Ours<Building>().Any(item => item.Component.Role == Role.Home && item.Component.Kind.Cost[Good.Bricks] > 0 && Storage.IsReady(world, item.Entity))));

    // A town with a school or a house of brick grew without this step, so the plate does not go back to the days of the first huts.
    private static bool IsOfVillage(Goal goal) => goal.Name is "Straw" or "Tools" or "NewHome" || goal.Name == FirstBread.Name;

    /// <summary>
    /// The player did their part, and only time helps: people walk to a far quarry, or the sites wait until the quarry
    /// gives its stone. Until then, the player can do the next goal.
    /// </summary>
    internal static bool IsWaiting(World world, int step)
    {
        var chain = Culture.PeopleOf(world).FoodChain;
        if (Steps(world)[step].Makes != Good.None)
        {
            // The oven is ready, but the mill waits for stone. Then the player can do the goal of the quarry.
            return Steps(world).Any(other => other.Roles.Any(chain.Contains) && Ready(world, other) < other.Count && IsWaitingForStone(world, other));
        }
        if (Steps(world)[step].Name != Quarry.Name)
        {
            return IsWaitingForStone(world, Steps(world)[step]);
        }

        // The stone of the start pays for the food only. More homes would take the logs and the hands of the quarry.
        return Sites(world, Steps(world)[step]).Length > 0 && Steps(world).Any(other =>
            other.Roles.Any(chain.Contains) && Ready(world, other) < other.Count && !IsWaitingForStone(world, other));
    }

    private static bool IsWaitingForStone(World world, Goal goal)
    {
        var sites = Sites(world, goal);
        if (sites.Length == 0 || Ready(world, goal) + sites.Length < goal.Count)
        {
            return false;
        }
        var there = SiteWords.There(world);

        // A site that also lacks logs does not only wait: the player can get more wood.
        return sites.All(item => SiteWords.Lacks(world, item.Entity, there) is { Total: > 0 } lacks && lacks.Total == lacks[Good.Stone]);
    }

    private static (Entity Entity, Building Component)[] Sites(World world, Goal goal) =>
        [.. world.Ours<Building>().Where(item => Counts(goal, item.Component) && world.Has<Site>(item.Entity))];

    /// <summary>What the player should do now for this goal: place it, wait for it, or bring people to it.</summary>
    public static string Words(World world, Texts texts, int step)
    {
        var goal = Steps(world)[step];
        if (goal.Name == Winter)
        {
            // A ready camp only needs people. Without it, the player must build one first.
            var camps = world.Ours<Building>().Where(item => item.Component.Role == Role.Wood).ToArray();
            var hasTrees = RuleNotices.Find(world, NoticeKind.NoTrees) is not { Severity: Severity.Warning };
            var key = hasTrees && camps.Any(item => !world.Has<Site>(item.Entity)) ? "goal.Winter" : camps.Any(item => world.Has<Site>(item.Entity)) ? "goal.Winter.site" : "goal.Winter.camp";
            return texts[key, Logs(world), Pantry.LogsPerWinterDay, Spare(world), texts.PathTo(world, Culture.PeopleOf(world).First(Role.Wood))];
        }
        var sites = Sites(world, goal);
        if (sites.Length == 0 && ToLearn(world, goal) is { } piece)
        {
            return texts[$"goal.{goal.Name}.{(KnowledgeRules.Of(world)?.Study == piece ? "study" : "learn")}", KnowledgeWords.Name(texts, piece)];
        }
        if (sites.Length == 0)
        {
            // With only the market learned, the text must not send the player to a temple that is closed.
            var people = Culture.PeopleOf(world);
            BuildingType First(Role role) => goal.Types.FirstOrDefault(type => BuildingKinds.RoleOf(type) == role, people.First(role));
            BuildingType[] open = [.. goal.Names.Select(First).Where(type => IsPossible(world, type))];
            return goal.Makes != Good.None ? FirstOf(world, texts, goal)
                : goal.IsGeneral ? General(world, texts, [.. goal.Roles.Select(First)])
                : open.Length > 0 && open.Length < goal.Names.Count ? General(world, texts, open)
                : texts[$"goal.{goal.Name}", [goal.Count, Ready(world, goal), .. goal.Roles.Select(role => texts.PathTo(world, First(role)))]];
        }
        var (site, building) = sites[0];
        var needs = sites.Any(item => Construction.CanBuild(world, item.Entity)) ? "" : BuildingWords.StillNeeds(world, texts, site);
        var name = BuildingWords.Name(world, texts, building);
        if (needs.Length == 0)
        {
            return texts["goal.building", name];
        }
        var (wait, goods) = SiteWords.Waits(world, texts, site);
        return wait == "site-waits" && IsWaitingForStone(world, goal) && StoneAdvice(world) is { } advice
            ? texts[advice, name, goods]
            : texts[$"notice.{wait}", name, goods];
    }

    // The workplace is ready, so the words say what it waits for.
    private static string FirstOf(World world, Texts texts, Goal goal)
    {
        var places = world.Ours<Building>().Where(item => item.Component.Kind.Recipe?.Out == goal.Makes && Storage.IsReady(world, item.Entity)).ToArray();
        return places.Length == 0 ? texts[$"goal.{goal.Name}.none"] : texts[$"goal.{goal.Name}", BuildingWords.State(world, texts, places[0].Entity.Id)];
    }

    // What brings the stone. A quarry that goes away gives none, and its own goal is done and does not come back.
    private static string? StoneAdvice(World world)
    {
        var quarries = world.Ours<Building>().Where(item => item.Component.Role == Role.Stone).ToArray();
        return quarries.Any(item => Storage.IsReady(world, item.Entity)) ? "goal.waits.quarry"
            : quarries.Any(item => world.Has<Site>(item.Entity)) ? "goal.waits.quarry-site"
            : Culture.PeopleOf(world).All(Role.Stone).Count > 0 ? "notice.needs.Quarry"
            : null;
    }

    /// <summary>The short name, for the moment when it is done.</summary>
    public static string Name(World world, Texts texts, int step) => Steps(world)[step] is var goal && texts.Has($"goal.{goal.Name}.name")
        ? texts[$"goal.{goal.Name}.name"]
        : texts[$"building.{goal.Types[0]}"];

    // Any of these buildings, with the page of the menu and the key of the first one.
    private static string General(World world, Texts texts, BuildingType[] types)
    {
        return texts["goal.general", string.Join(", ", types.Select(type => texts[$"building.{type}"])), texts.PathTo(world, types[0])];
    }

    /// <summary>How much of the goal is done, from 0 to 1.</summary>
    public static float Share(World world, int step) => Math.Min(1, Steps(world)[step] is { Count: > 0 } goal
        ? Ready(world, goal) / (float)goal.Count
        : Spare(world) / (float)Math.Max(1, Logs(world)));

    private static int Logs(World world) => world.Ours<Household>().Count * Pantry.LogsPerWinterDay;

    // The wood that stays when each site has what it needs.
    private static int Spare(World world) =>
        Math.Max(0, Pantry.Wood(world) - world.Ours<Site>().Sum(item => Storage.Room(world, item.Entity, Good.Wood)));

    private static int Ready(World world, Goal goal) => goal.Makes != Good.None ? Math.Min(goal.Count, GoodsLog.Of(world).Made[goal.Makes])
        : world.Ours<Building>().Count(item => Counts(goal, item.Component) && Storage.IsReady(world, item.Entity));

    // What the city learned from others counts too, so this asks for the role and not for a building of the own people.
    private static bool Counts(Goal goal, Building building) => goal.Roles.Contains(building.Role) && building.Kind.Stage >= goal.LeastStage && IsMadeOf(goal, building.Kind);

    private static bool IsMadeOf(Goal goal, BuildingKind kind) => goal.MadeOf == Good.None || kind.Cost[goal.MadeOf] > 0;
}

/// <summary>
/// The goals of one game. It remembers the ones that are done: the winter burns the wood of a goal, and the goal must
/// not come back.
/// </summary>
public sealed class GoalList
{
    private readonly HashSet<int> _done = [];
    private readonly HashSet<int> _waiting = [];
    private bool _hasSaidWood;
    private bool _hasLooked;

    /// <summary>The number of the goal to show, or -1 when all are done.</summary>
    public int Current { get; private set; } = -1;

    /// <summary>The number of goals that are done.</summary>
    public int Done => _done.Count;

    /// <summary>Nothing is left. A goal that waits for knowledge is not over, so nobody says yet that the life is good.</summary>
    public bool IsOver { get; private set; }

    /// <summary>Looks at the world. It gives the goal that the player reached now, or -1.</summary>
    public int Update(World world)
    {
        var reached = Current >= 0 && !Goals.IsWood(world, Current) && Goals.IsDone(world, Current) ? Current : -1;
        _waiting.Remove(reached);
        var next = -1;
        var late = -1;

        // What is done at the first look is old: a loaded game must not give its good news again.
        var isOld = !_hasLooked;
        _hasLooked = true;
        for (var i = 0; i < Goals.Steps(world).Count; i++)
        {
            if (Goals.IsWood(world, i))
            {
                if (!Goals.IsTimeForWood(world))
                {
                    if (Goals.IsFirstWinter(world) && Goals.IsDone(world, i))
                    {
                        // The homes burn this wood, and the goal of the school must not go away again.
                        _done.Add(i);
                    }
                    continue;
                }
                if (!Goals.IsDone(world, i))
                {
                    // The cold does not wait for a mill. The goal comes back when a site takes the wood.
                    _done.Remove(i);
                    next = i;
                    break;
                }

                if (!Goals.IsLastCallForWood(world))
                {
                    continue;
                }

                // The wood goes up and down, so the good news comes once.
                _done.Add(i);
                reached = _hasSaidWood || isOld || reached >= 0 ? reached : i;
                _hasSaidWood = true;
            }
            else if (Goals.IsDone(world, i))
            {
                _done.Add(i);

                // The plate showed another goal while this one waited, but it is still good news.
                reached = reached < 0 && _waiting.Remove(i) ? i : reached;
            }
            else if (next < 0 && !_done.Contains(i) && !IsLater(world, i))
            {
                if (Goals.IsWaiting(world, i))
                {
                    _waiting.Add(i);
                    late = late < 0 ? i : late;
                }
                else
                {
                    next = i;
                }
            }
        }
        Current = next < 0 ? late : next;
        IsOver = Current < 0 && !Enumerable.Range(0, Goals.Steps(world).Count).Any(step => !_done.Contains(step) && IsLater(world, step));
        return reached;
    }

    private bool IsLater(World world, int step) => Goals.IsLater(world, step)
        || (Goals.IsSchool(world, step) && Goals.IsFirstWinter(world) && !_done.Any(done => Goals.IsWood(world, done)));
}
