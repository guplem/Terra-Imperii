using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Notices;

namespace Terra.Sim.Knowledge;

/// <summary>The ways to learn. Each one adds to the same bar of a piece, and the last one gives the story.</summary>
internal static class Discovery
{
    /// <summary>The first people who know a piece from work or trade.</summary>
    private const int FirstHolders = 3;

    /// <summary>What an idea adds.</summary>
    private const int Idea = Learning.Full / 4;

    /// <summary>One chance in this many, at each turn of <see cref="KnowledgeSystem"/>.</summary>
    private const int IdeaOdds = 12;

    /// <summary>From 0 to 999. About a day of the same work.</summary>
    private const int SkilledLevel = 400;

    // The carriers come about once each day, but not at the same hour.
    private const int TradePause = Calendar.TicksPerDay * 3 / 4;

    /// <summary>Somebody worked. The practice of all workers of the city counts together.</summary>
    public static void Practice(World world, Entity person, Skill skill, int ticks)
    {
        var city = Ownership.Of(world, person);
        if (ticks <= 0 || KnowledgeRules.Of(world, city) is not { } known)
        {
            return;
        }
        foreach (var row in KnowledgeRules.Near(world, known).Where(row => row.Skill == skill && row.Practice > 0).ToArray())
        {
            Add(world, city, row.Piece, (int)Math.Min(Learning.Full, (long)Learning.Full * ticks / row.Practice), Way.Practice, person, () => Best(world, city, skill));
        }
    }

    /// <summary>Carriers exchanged goods. The city hears of the piece that the player wants, or of the nearest one that the other city knows, once each day.</summary>
    public static void Trade(World world, int city, int partner)
    {
        if (KnowledgeRules.Of(world, city) is not { } known || KnowledgeRules.Of(world, partner) is not { } theirs
            || world.Now - known.TradeAt < TradePause)
        {
            return;
        }
        var wish = KnowledgeRules.NextToWish(world, known);
        var people = Culture.Of(world, city);
        var next = theirs.Pieces.Items.Where(item => item.IsKnown).Select(item => Books.Row(people, item.Piece))
            .Where(row => row.TradeDays > 0 && KnowledgeRules.CanLearn(world, known, row) && Books.Helps(people, row.Piece))
            .OrderByDescending(row => row == wish).ThenByDescending(row => known.Find(row.Piece)?.Progress ?? 0).ThenBy(row => row.TradeDays).ThenBy(row => row.Piece).FirstOrDefault();
        if (next == null)
        {
            return;
        }
        KnowledgeRules.Change(world, city, knowledge => knowledge with { TradeAt = world.Now });
        // The young ones listen to the strangers, and they live longest.
        var listeners = Youngest(world, city);
        Add(world, city, next.Piece, Share(next.TradeDays), Way.Trade, new(listeners is [var first, ..] ? first : 0), () => listeners);
    }

    /// <summary>Now and then, a skilled person sees how the work goes better.</summary>
    public static void Think(World world, CityKnowledge known)
    {
        var skilled = Ownership.All<Needs>(world, known.City).Where(item => IsHere(world, known.City, item.Entity.Id))
            .Select(item => (item.Entity, Skills: world.Get<Skills>(item.Entity))).ToArray();
        var ideas = KnowledgeRules.Near(world, known).Where(row => row.Skill != Skill.None)
            .Select(row => (Row: row, Best: skilled.OrderByDescending(item => item.Skills.Practice(row.Skill)).FirstOrDefault()))
            .Where(item => item.Best.Skills?.Level(item.Row.Skill) >= SkilledLevel).ToArray();
        // The chance comes last, so a city with no skilled person takes nothing from the random numbers of the others.
        if (ideas.Length == 0 || world.Random.Next(IdeaOdds) != 0)
        {
            return;
        }
        var (idea, (person, _)) = ideas[world.Random.Next(ideas.Length)];
        Add(world, known.City, idea.Piece, Idea, Way.Idea, person, () => Best(world, known.City, idea.Skill));

        // The page of the knowledge shows each step. Only an idea of somebody whom the player remembers is news.
        if (!KnowledgeRules.Knows(world, idea.Piece, known.City) && world.Has<Remembered>(person))
        {
            News.Report(world, NoticeKind.NewIdea, Severity.Info, world.Get<Position>(person), person.Id, city: known.City, piece: idea.Piece);
        }
    }

    /// <summary>The part of a bar for one of so many steps. It is never too short at the end.</summary>
    public static int Share(int steps) => (Learning.Full + steps - 1) / steps;

    /// <summary>Fills the bar. Only a full one asks for the holders, because that question looks at everybody.</summary>
    public static void Add(World world, int city, Piece piece, int parts, Way by, Entity finder, Func<IReadOnlyList<int>> holders) =>
        KnowledgeRules.Change(world, city, known =>
        {
            var before = known.Find(piece) ?? new(piece, 0, by, -1, null, Holders.None);
            var next = before with { Progress = Math.Min(Learning.Full, before.Progress + parts), By = by };
            if (!next.IsKnown)
            {
                return known.With(next);
            }
            var who = world.TryGet<Citizen>(finder, out var citizen) ? new Finder(finder.Id, citizen.Sex, Family.Of(world, finder).Father) : null;
            var at = world.TryGet<Position>(finder, out var place) ? place : Ownership.Middle(world, city);
            if (!Sleepers.IsHidden(world, city, piece))
            {
                News.Report(world, NoticeKind.Learned, Severity.Info, at, who?.Person ?? 0, city: city, piece: piece);
            }
            var study = known.Study == piece ? Piece.None : known.Study;
            return known.With(next with { At = world.Now, Finder = who, Holders = new(holders().Append(who?.Person ?? 0).Where(id => id != 0).Distinct().Order()), LostAt = -1 }) with { Study = study };
        });

    /// <summary>The adults who will live longest.</summary>
    public static IReadOnlyList<int> Youngest(World world, int city) =>
        [.. Adults(world, city).OrderByDescending(item => item.Citizen.Born).ThenBy(item => item.Id).Take(FirstHolders).Select(item => item.Id)];

    /// <summary>The person still lives in the city.</summary>
    public static bool Lives(World world, int city, int person) =>
        world.Has<Citizen>(new(person)) && !world.Has<Leaving>(new(person)) && Ownership.Of(world, new(person)) == city;

    /// <summary>The adult still lives in the city.</summary>
    public static bool IsHere(World world, int city, int person) =>
        Lives(world, city, person) && Body.IsAdult(world.Get<Citizen>(new(person)), world.Now);

    public static IEnumerable<(int Id, Citizen Citizen)> Adults(World world, int city) =>
        Ownership.All<Citizen>(world, city).Where(item => IsHere(world, city, item.Entity.Id)).Select(item => (item.Entity.Id, item.Component));

    private static IReadOnlyList<int> Best(World world, int city, Skill skill) =>
        [.. Adults(world, city).OrderByDescending(item => world.Get<Skills>(new(item.Id)).Practice(skill)).ThenBy(item => item.Id).Take(FirstHolders).Select(item => item.Id)];
}
