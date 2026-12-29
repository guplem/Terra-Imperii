using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Notices;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Play.Stories;

/// <summary>
/// Calm news of the people whom the player remembers, and of their families. It comes from the lines of the lives, so the
/// rules keep no list of it.
/// </summary>
public static class StoryNews
{
    public const string Key = "notice.remembered";

    /// <summary>The start of the name of each of these rows.</summary>
    internal const string IdStart = "story:";

    /// <summary>What happened a short time ago. It leaves out what another notice already says.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="others">The other news of the screen.</param>
    public static IEnumerable<Notice> Of(World world, Texts texts, IReadOnlyList<Notice> others) =>
        Of(world, texts, others, at => at <= world.Now && world.Now - at < RuleNotices.Told);

    /// <summary>The same row again, also when it is old, or null when nothing says it any more.</summary>
    internal static Notice? Find(World world, Texts texts, string id) =>
        long.TryParse(id.AsSpan(id.LastIndexOf(':') + 1), out var at) ? Of(world, texts, [], when => when == at).FirstOrDefault(notice => notice.Id == id) : null;

    private static IEnumerable<Notice> Of(World world, Texts texts, IReadOnlyList<Notice> others, Func<long, bool> isNew)
    {
        var told = others.SelectMany(notice => Said(world, texts, notice)).ToHashSet();
        foreach (var (entity, grave) in world.Ours<Grave>())
        {
            if (grave.WasRemembered && isNew(grave.Died) && told.Add(grave.Name.Id))
            {
                yield return Make(world, entity.Id, grave.Died, "died", StoryWords.Death(world, texts, entity.Id));
            }
        }
        foreach (var (remembered, _) in world.Ours<Remembered>())
        {
            foreach (var person in FamilyWords.Of(world, remembered.Id).Select(relative => relative.Id).Prepend(remembered.Id))
            {
                foreach (var (text, at, what) in Lines(world, texts, person, person == remembered.Id, told, isNew))
                {
                    yield return Make(world, person, at, what, texts["story.news", PersonWords.Name(world, texts, person), $"{char.ToLowerInvariant(text[0])}{text[1..]}"]);
                }
            }
        }
    }

    private static IEnumerable<(string Text, long At, string What)> Lines(World world, Texts texts, int person, bool isRemembered, HashSet<int> told, Func<long, bool> isNew)
    {
        var grown = world.Get<Citizen>(new(person)).Born + Body.Adulthood;
        if (isNew(grown) && told.Add(-person))
        {
            yield return (texts["story.adult"], grown, "adult");
        }
        var life = Sim.Lives.Life.Of(world, new(person));
        foreach (var line in life.Lines.Where(line => isNew(line.At)))
        {
            // Each of the two parents and of the two partners has the line, and the player reads it once. The death of a
            // relative is news of the remembered person only, else the whole family says it.
            var isWanted = line.Event switch
            {
                LifeEvent.Married or LifeEvent.HadChild => !told.Contains(line.Who!.Id),
                LifeEvent.LostPartner or LifeEvent.LostParent or LifeEvent.LostChild => isRemembered && !told.Contains(line.Who!.Id),
                LifeEvent.Worked => line.Days == 1 && life is { Rest: null } && life.Lines.Count(other => other.Event == LifeEvent.Worked) == 1,
                _ => false,
            };
            if (!isWanted)
            {
                continue;
            }
            if (line.Event != LifeEvent.Worked)
            {
                told.Add(line.Who!.Id);
                if (line.Event == LifeEvent.Married)
                {
                    told.Add(person);
                }
            }
            yield return (line.Event == LifeEvent.Worked ? texts[$"story.starts.{line.Skill}"] : StoryWords.Say(world, texts, person, line), line.At, $"{line.Event}{line.Who?.Id}");
        }
    }

    // The people whom another notice names. A notice about three births names nobody.
    private static IEnumerable<int> Said(World world, Texts texts, Notice notice)
    {
        if (world.TryGet<Grave>(new(notice.Target), out var grave))
        {
            return [grave.Name.Id];
        }
        int[] couple = [notice.Target, Sim.Families.Family.Of(world, new(notice.Target)).Partner];
        return couple.Where(id => world.Has<Citizen>(new(id)) && notice.Text.Contains(PersonWords.Name(world, texts, id), StringComparison.Ordinal));
    }

    private static Notice Make(World world, int target, long at, string what, string text) =>
        new(text, target, null, Severity.Info,
            world.TryGet<Grave>(new(target), out var grave) ? grave.Place : world.TryGet<Position>(new(target), out var place) ? place : null, Key)
        {
            Line = text,
            Id = $"{IdStart}{target}:{what}:{at}",
            Since = at,
            Until = at + RuleNotices.Told,
            Length = Length.News,
            IsFavorite = true,
        };
}
