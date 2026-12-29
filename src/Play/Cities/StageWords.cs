using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Cities;

/// <summary>What a closed stage still needs.</summary>
/// <param name="People">How many people live in the city now.</param>
/// <param name="Wanted">With so many people, the stage opens.</param>
public sealed record StageNeed(int People, int Wanted);

/// <summary>Says when a stage of the city opens, and what its first day brings.</summary>
public static class StageWords
{
    /// <summary>What the stage still needs, or null when it is open.</summary>
    public static StageNeed? Need(World world, int stage) =>
        StageRules.IsOpen(world, stage) ? null : new(StageRules.People(world), Culture.PeopleOf(world).Stages[stage].People);

    public static string Name(World world, Texts texts, int stage) => texts[$"stage.{Culture.PeopleOf(world).Stages[stage].Name}"];

    /// <summary>Why the city cannot build this yet, or null when its stage is open.</summary>
    public static string? Missing(World world, Texts texts, Design design) =>
        StageRules.Of(world, design) is var stage && Need(world, stage) is { } need ? texts["stage.missing", Name(world, texts, stage), need.People, need.Wanted] : null;

    /// <summary>The words of the day of a new stage. They say when the feast is, while it is still to come.</summary>
    public static string Say(World world, Texts texts, RuleNotice notice)
    {
        var stage = Culture.PeopleOf(world).Stages[notice.Count];
        var news = texts[$"notice.NewStage.{stage.Name}"];
        if (KnowledgeWords.WorksFor(world, texts, stage.Buildings) is { } works)
        {
            news = $"{news}. {texts["notice.NewStage.learn", works]}";
        }
        if (StageRules.Reached(world) is not { Feast: not null, FeastAt: var feast } || feast < world.Now)
        {
            return news;
        }
        var days = (feast / Calendar.TicksPerDay) - (world.Now / Calendar.TicksPerDay);
        return $"{news}. {texts[days == 0 ? "notice.NewStage.tonight" : days == 1 && !Clock.IsWinter(world.Now) ? "notice.NewStage.tomorrow" : "notice.NewStage.spring"]}";
    }
}
