using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Lives;
using Terra.Sim.Notices;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Play.Stories;

/// <summary>
/// Calm news of the favorites, and of their families. It comes from the lines of the lives, the graves and the wounds, so the
/// rules keep no list of it. Each event has one row: a notice of the rules that tells it already wins.
/// </summary>
public static class StoryNews
{
    public const string Key = "notice.remembered";

    /// <summary>What happened a short time ago.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="others">The other news of the screen.</param>
    public static IEnumerable<Notice> Of(World world, Texts texts, IReadOnlyList<Notice> others)
    {
        var favorites = new Favorites(world, texts);
        var told = others.Where(notice => notice.Source is not null).SelectMany(notice => FavoriteRows.Events(world, notice.Source!)).ToHashSet();
        foreach (var (entity, grave) in world.Ours<Grave>())
        {
            if (IsNew(world, grave.Died) && (grave.WasRemembered || favorites.Knows(grave.Name.Id)) && told.Add($"died:{grave.Name.Id}"))
            {
                yield return Make(world, entity.Id, grave.Died, "died", StoryWords.Death(world, texts, entity.Id, favorites.Subject(entity.Id)));
            }
        }
        if (favorites.People.Count == 0)
        {
            yield break;
        }

        // The favorites come first, so their own words win. One look at all families finds the living relatives of all.
        var family = world.All<Family>().Select(item => item.Entity.Id).Where(id => !favorites.Has(id) && world.Has<Citizen>(new(id)) && favorites.Knows(id));
        foreach (var person in favorites.People.Concat(family))
        {
            var name = favorites.Has(person) ? PersonWords.Name(world, texts, person) : favorites.Subject(person);
            foreach (var (text, at, what) in Lines(world, texts, person, favorites.Has(person), told))
            {
                yield return Make(world, person, at, what, texts["story.news", name, $"{char.ToLowerInvariant(text[0])}{text[1..]}"]);
            }
        }
    }

    private static IEnumerable<(string Text, long At, string What)> Lines(World world, Texts texts, int person, bool isFavorite, HashSet<string> told)
    {
        var citizen = world.Get<Citizen>(new(person));
        var grown = citizen.Born + Body.Adulthood;
        if (isFavorite && IsNew(world, grown))
        {
            yield return (texts["story.adult"], grown, "adult");
        }
        foreach (var line in Sim.Lives.Life.Of(world, new(person)).Lines.Where(line => IsNew(world, line.At)))
        {
            // Each of the two parents and of the two partners has the line, and the player reads it once.
            var isWanted = line.Event switch
            {
                LifeEvent.Born => isFavorite && told.Add($"born:{person}"),
                LifeEvent.HadChild => told.Add($"born:{line.Who!.Id}"),
                LifeEvent.Married => !told.Contains($"wed:{person}") && told.Add($"wed:{person}") && told.Add($"wed:{line.Who!.Id}"),
                LifeEvent.SavedForClothes or LifeEvent.MovedToChild => isFavorite,

                // The first day of each kind of work: the first work, and each call to another one.
                LifeEvent.Worked => isFavorite && line.Days == 1,
                _ => false,
            };
            if (isWanted)
            {
                var text = line.Event switch
                {
                    LifeEvent.Worked => texts[$"story.starts.{line.Skill}"],
                    LifeEvent.Born => texts["story.born.now"],
                    _ => StoryWords.Say(world, texts, person, line),
                };
                yield return (text, line.At, line.Event == LifeEvent.Worked ? $"{line.Event}{line.Skill}" : $"{line.Event}{line.Who?.Id}");
            }
        }

        // A new blow is the same row again.
        if (isFavorite && world.TryGet<Wound>(new(person), out var wound) && IsNew(world, wound.Since))
        {
            yield return (texts[$"story.hurt.{citizen.Sex}"], wound.Since, "hurt");
        }
    }

    private static bool IsNew(World world, long at) => at <= world.Now && world.Now - at < RuleNotices.Told;

    private static Notice Make(World world, int target, long at, string what, string text) =>
        new(text, target, null, Severity.Info,
            world.TryGet<Grave>(new(target), out var grave) ? grave.Place : world.TryGet<Position>(new(target), out var place) ? place : null, Key)
        {
            Line = text,
            Id = what == "hurt" ? $"story:{target}:{what}" : $"story:{target}:{what}:{at}",
            Since = at,
            Until = at + RuleNotices.Told,
            Length = Length.News,
            IsFavorite = true,
        };
}
