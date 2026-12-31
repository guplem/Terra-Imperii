using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.History;
using Terra.Sim.Notices;

namespace Terra.Sim.Knowledge;

/// <summary>
/// When a city learns. A piece comes when its number is reached and the city knows the pieces before it. A deal brings a piece whole.
/// There is no other way, and nothing comes by chance.
/// </summary>
internal static class Discovery
{
    /// <summary>Somebody did one deed that these statistics count, or a lesson practiced them. The person who did the last step is the finder.</summary>
    public static void Count(World world, int city, Way by, Entity person, params ReadOnlySpan<Statistic> statistics)
    {
        // Many things end in each tick, so most of the time this is only a look at a short list.
        if ((statistics.Length == 1 && Practice.OfLesson(statistics[0]) == 0) || KnowledgeRules.Of(world, city) is not { } known)
        {
            return;
        }
        foreach (var row in Culture.PeopleOf(world, city).Book)
        {
            if (statistics.Contains(row.Statistic) && !known.Knows(row.Piece) && Headway.Of(world, known, row).IsReached)
            {
                Settle(world, city, by, person);
                return;
            }
        }
    }

    /// <summary>
    /// The city learns each piece that is ready. One piece can open the way to the next one, and all of them are one piece of news.
    /// Without a person, nobody did the last step: a stage opened, or a neighbor taught what came before.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city.</param>
    /// <param name="by">How.</param>
    /// <param name="person">Who did the last step.</param>
    /// <param name="also">What the same news must tell too, when its stage is open.</param>
    public static void Settle(World world, int city, Way by = Way.Practice, Entity person = default, params Piece[] also)
    {
        if (KnowledgeRules.Of(world, city) is null)
        {
            return;
        }
        List<Piece> news = [.. also.Where(piece => !Sleepers.IsHidden(world, city, piece))];
        var finder = FinderOf(world, person);
        while (Ready(world, KnowledgeRules.Of(world, city)!) is { } row)
        {
            KnowledgeRules.Change(world, city, known => known.With(new(row.Piece, by, world.Now, finder)));
            news.Add(row.Piece);
        }
        // The choice of the player goes back when it leads to nothing more.
        if (KnowledgeRules.Of(world, city) is { Study: { } study } now && Practice.Next(world, now, study) is null)
        {
            KnowledgeRules.Change(world, city, known => known with { Study = null });
        }
        if (news.Count > 0)
        {
            // Who brought the first one stands for all.
            var who = new Entity(KnowledgeRules.Of(world, city)!.Find(news[0])?.Finder?.Person ?? 0);
            var at = world.TryGet<Position>(who, out var place) ? place : Ownership.Middle(world, city);
            News.Report(world, NoticeKind.Learned, Severity.Info, at, who.Id, city: city, pieces: new(news));
        }
    }

    /// <summary>Somebody of a neighbor taught the whole piece. It can sleep until its stage opens, and then nobody hears of it yet.</summary>
    public static void Learn(World world, int city, Piece piece, Way by, Entity person)
    {
        KnowledgeRules.Change(world, city, known => known.With(new(piece, by, world.Now, FinderOf(world, person))));
        Settle(world, city, also: piece);
    }

    private static BookRow? Ready(World world, CityKnowledge known) => Culture.PeopleOf(world, known.City).Book
        .FirstOrDefault(row => !known.Knows(row.Piece) && Headway.Of(world, known, row).IsReached && KnowledgeRules.CanLearn(world, known, row));

    private static Finder? FinderOf(World world, Entity person) =>
        world.TryGet<Citizen>(person, out var citizen) ? new(person.Id, citizen.Sex, Family.Of(world, person).Father) : null;
}
