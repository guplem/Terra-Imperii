using Terra.Play.Civilizations;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Work;

namespace Terra.Play.Stories;

/// <summary>Says a life in words. Each sentence repeats one line of the rules, so it is never false.</summary>
public static class StoryWords
{
    /// <summary>A panel shows so many lines, and the rest is in the tip.</summary>
    public const int MostShown = 5;

    /// <summary>The whole life, the oldest line first. The thing is a person or a grave.</summary>
    public static IReadOnlyList<string> All(World world, Texts texts, int thing) =>
        [.. Sim.Lives.Life.Of(world, new(thing)).Lines.Select(line => Say(world, texts, thing, line))];

    /// <summary>The start, the main work and the newest lines, in the order in which they happened.</summary>
    public static IReadOnlyList<string> InBrief(World world, Texts texts, int thing)
    {
        var life = Sim.Lives.Life.Of(world, new(thing));
        var chosen = life.Lines.Take(1).Append(life.MainWork).Concat(life.Lines.Reverse()).OfType<LifeLine>().Distinct().Take(MostShown).ToArray();
        return [.. life.Lines.Where(chosen.Contains).Select(line => Say(world, texts, thing, line))];
    }

    /// <summary>The same with the year before each line, for the tip.</summary>
    public static IReadOnlyList<string> WithYears(World world, Texts texts, int thing) =>
        [.. Sim.Lives.Life.Of(world, new(thing)).Lines.Select(line => texts["story.year", (line.At / Calendar.TicksPerYear) + 1, Say(world, texts, thing, line)])];

    /// <summary>One line, such as "Has baked bread for 6 years, and learned it beside Livia".</summary>
    public static string Say(World world, Texts texts, int thing, LifeLine line)
    {
        var names = CivilizationKinds.Of(Culture.OfThing(world, new(thing))).Names;
        string Of(Named? person) => person is null ? "" : names.First(person.Id, person.Sex == Sex.Female);
        var own = SexOf(world, thing);
        return line.Event switch
        {
            LifeEvent.Born when line is { Who: not null, Other: not null } => texts[$"story.Born.{own}", When(texts, line.At), Of(line.Who), Of(line.Other)],
            LifeEvent.Born => texts["story.Born", When(texts, line.At)],
            LifeEvent.Came => line.At == 0 ? texts["story.first"] : texts["story.Came", When(texts, line.At)],
            LifeEvent.Worked when line.Who is not null => texts["story.taught", Work(world, texts, thing, line), Of(line.Who)],
            LifeEvent.Worked => Work(world, texts, thing, line),
            LifeEvent.Married => texts["story.Married", Of(line.Who)],
            LifeEvent.SavedForClothes => texts["story.SavedForClothes", When(texts, line.At)],
            LifeEvent.HadChild or LifeEvent.LostPartner => texts[$"story.{line.Event}.{line.Who?.Sex}", Of(line.Who)],
            _ => texts[$"story.{line.Event}.{line.Who?.Sex}.{own}", Of(line.Who)],
        };
    }

    // A living person can still do this work, so "Has baked bread" is true in both cases. A grave says "Baked bread".
    private static string Work(World world, Texts texts, int thing, LifeLine line) =>
        texts[$"story.{(world.Has<Grave>(new(thing)) ? "" : "has.")}{line.Skill}", Long(texts, line.Days)];

    /// <summary>The full name on a grave.</summary>
    public static string NameOn(World world, Texts texts, int grave)
    {
        var name = world.Get<Grave>(new(grave)).Name;
        return CivilizationKinds.Of(Culture.OfThing(world, new(grave))).Names.Of(texts, name.Id, name.Sex == Sex.Female, name.Father);
    }

    /// <summary>The time of a life, such as "Lived 62 years. Died of old age in the winter of year 3".</summary>
    public static string Years(Texts texts, Grave grave) => texts["story.lived", Age(texts, grave), texts[$"story.of.{grave.Cause}"], When(texts, grave.Died)];

    /// <summary>The cause and the year, such as "Died of cold, year 3", for the line below the name.</summary>
    public static string Died(Texts texts, Grave grave) => texts["story.died", texts[$"story.of.{grave.Cause}"], (grave.Died / Calendar.TicksPerYear) + 1];

    /// <summary>The name, the cause, the age and what the person did, such as for a notice.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="thing">The grave.</param>
    /// <param name="name">Other words for who it was, or null for the name.</param>
    public static string Death(World world, Texts texts, int thing, string? name = null)
    {
        var end = EndOf(world, texts, thing, name);
        return Sim.Lives.Life.Of(world, new(thing)).MainWork is { } work ? $"{end}. {Say(world, texts, thing, work with { Who = null })}" : end;
    }

    /// <summary>The name, the cause and the age, such as "Livia Fabia died of thirst after 31 years of life".</summary>
    public static string EndOf(World world, Texts texts, int thing, string? name = null)
    {
        var grave = world.Get<Grave>(new(thing));
        return texts[$"story.death.{grave.Cause}", name ?? NameOn(world, texts, thing), Age(texts, grave)];
    }

    private static string Age(Texts texts, Grave grave) => grave.Age == 0 ? texts["story.baby"] : texts["story.years", grave.Age];

    private static Sex SexOf(World world, int thing) =>
        world.TryGet<Grave>(new(thing), out var grave) ? grave.Name.Sex : world.Get<Citizen>(new(thing)).Sex;

    // Such as "in the first winter" or "in the spring of year 3".
    private static string When(Texts texts, long at) =>
        texts[$"story.in.{CityWords.Seasons[(int)Clock.SeasonOf(at)]}", (int)(at / Calendar.TicksPerYear) + 1];

    // A number of whole years is never too high.
    private static string Long(Texts texts, int days) =>
        days < Calendar.DaysPerYear ? texts["story.days", days] : texts["story.years", days / Calendar.DaysPerYear];
}
