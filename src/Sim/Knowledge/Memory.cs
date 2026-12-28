using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Sim.Knowledge;

/// <summary>People hold the knowledge. It goes from the parents to the children and from master to pupil, or it gets lost.</summary>
public static class Memory
{
    /// <summary>After the last person is gone, the city still remembers for a year. A new school saves the piece.</summary>
    public const int Lasts = Calendar.TicksPerYear;

    /// <summary>With so many holders, nobody needs to tell it to more people.</summary>
    private const int Enough = 8;

    /// <summary>Who worked so long in the trade knows its secrets: ten minutes. It is time of work, so no calendar changes it.</summary>
    private const int Apprentice = 600 * World.TicksPerSecond;

    /// <summary>
    /// The pieces that one more death can take away, each with the last person who knows it, or 0. A school keeps
    /// everything, and so does a building that stands: people can look at it. A piece that sleeps is safe too.
    /// </summary>
    public static IReadOnlyList<(Learning Piece, int Last)> AtRisk(World world, int city = Ownership.FirstCity)
    {
        if (!KnowledgeRules.CanForget || KnowledgeRules.Of(world, city) is not { } known || Schools.Ready(world, city).Any())
        {
            return [];
        }

        // First the ones that nobody knows any more: their time runs.
        return
        [
            .. known.Pieces.Items.Where(item => item.IsKnown && !Stands(world, city, item.Piece) && !Sleepers.IsHidden(world, city, item.Piece))
                .Select(item => (item, Living: Living(world, city, item)))
                .Where(item => item.Living.Count <= 1).Select(item => (item.item, item.Living is [var last] ? last : 0))
                .OrderBy(item => item.Item2 == 0 ? 0 : 1),
        ];
    }

    /// <summary>The people of the city who know it now. A child who learned it in the school counts too.</summary>
    public static IReadOnlyList<int> Living(World world, int city, Learning piece) =>
        [.. piece.Holders.People.Where(person => Discovery.Lives(world, city, person))];

    /// <summary>Starts the time to forget, stops it, or ends it.</summary>
    internal static void Keep(World world, int city)
    {
        var lost = AtRisk(world, city).Where(item => item.Last == 0).Select(item => item.Piece.Piece).ToArray();
        foreach (var item in KnowledgeRules.Of(world, city)!.Pieces.Items.Where(item => item.IsKnown))
        {
            var isLost = lost.Contains(item.Piece);
            if (isLost && item.LostAt >= 0 && world.Now - item.LostAt >= Lasts)
            {
                // Half of the way stays: old people remember that it was possible.
                KnowledgeRules.Change(world, city, known =>
                    known.With(item with { Progress = Learning.Full / 2, Holders = Holders.None, Finder = null, LostAt = -1, At = -1 }));
                News.Report(world, NoticeKind.Forgotten, Severity.Warning, Ownership.Middle(world, city), city: city, piece: item.Piece);
            }
            else if (isLost != item.LostAt >= 0)
            {
                KnowledgeRules.Change(world, city, known => known.With(item with { LostAt = isLost ? world.Now : -1 }));
            }
        }
    }

    /// <summary>In an empty city the time to forget does not run. Who comes back has the whole year again.</summary>
    internal static void Wait(World world, CityKnowledge known)
    {
        foreach (var item in known.Pieces.Items.Where(item => item.LostAt >= 0).ToArray())
        {
            KnowledgeRules.Change(world, known.City, now => now.With(item with { LostAt = world.Now }));
        }
    }

    /// <summary>Once each day: grown children know what their parents know, and workers what their trade knows.</summary>
    internal static void PassOn(World world, int city)
    {
        var adults = Discovery.Adults(world, city).Select(item => new Entity(item.Id)).ToArray();
        var teachers = Schools.Ready(world, city).SelectMany(school => HireSystem.Workers(world, school)).Select(person => person.Id).ToArray();
        foreach (var item in KnowledgeRules.Of(world, city)!.Pieces.Items.Where(item => item.IsKnown))
        {
            // Who works long in a trade knows its secrets, also one that came from others.
            var skill = Books.Row(Culture.Of(world, city), item.Piece).Skill;
            var living = Living(world, city, item);
            var pupils = living.Count >= Enough ? [] : adults.Where(person => !living.Contains(person.Id)
                && (Family.Of(world, person) is var family && (item.Holders.People.Contains(family.Mother) || item.Holders.People.Contains(family.Father))
                    || (skill != Skill.None && living.Count > 0 && world.Get<Skills>(person).Practice(skill) >= Apprentice)))
                .Select(person => person.Id);
            Holders next = new(living.Concat(teachers).Concat(pupils).Distinct().Take(Math.Max(Enough, living.Count)).Order());
            if (next.ToString() != item.Holders.ToString())
            {
                KnowledgeRules.Change(world, city, known => known.With(item with { Holders = next }));
            }
        }
    }

    private static bool Stands(World world, int city, Piece piece) => Books.Opens(Culture.Of(world, city), PieceKinds.Of(piece)).Any(design =>
        Ownership.All<Building>(world, city).Any(item => item.Component.Type == design.Type && item.Component.Builders == (design.People ?? Culture.Of(world, city)) && !world.Has<Site>(item.Entity)));
}
