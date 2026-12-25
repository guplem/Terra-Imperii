using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Swimming;

namespace Terra.Play.Words;

/// <summary>How good a value is. The screen has one color for each.</summary>
public enum Level : byte
{
    Good,

    /// <summary>It needs care soon.</summary>
    Low,

    /// <summary>It hurts now.</summary>
    Bad,
}

/// <summary>One need of the body, for a bar.</summary>
/// <param name="Name">Such as "Food". The keys of the texts start with <c>need.</c></param>
/// <param name="Share">From 0 to 1.</param>
/// <param name="Level">Bad starts where the mood falls, so the bar and the reasons say the same.</param>
public sealed record NeedBar(string Name, float Share, Level Level)
{
    public string Title => $"need.{Name}";

    public string Help => $"need.{Name}.{Level}";
}

/// <summary>The needs of a person in bars and words.</summary>
public static class NeedWords
{
    // The rules use the same value for their warnings.
    private const int Ill = 950;

    /// <summary>Food, water, sleep and warmth. It is empty for a person with no needs.</summary>
    public static IReadOnlyList<NeedBar> Bars(World world, int person) =>
        !world.TryGet<Needs>(new(person), out var needs) ? [] :
        [
            Bar("Food", needs.Food, MoodSystem.Hungry),
            Bar("Water", needs.Water, MoodSystem.Thirsty),
            Bar("Sleep", needs.Sleep, MoodSystem.Tired),
            Bar("Warmth", needs.Warmth, MoodSystem.Cold),
        ];

    /// <summary>The needs that hurt now, for a body that the player leads.</summary>
    public static IReadOnlyList<NeedBar> Urgent(World world, int person) =>
        [.. Bars(world, person).Where(bar => bar.Level == Level.Bad)];

    /// <summary>A sentence about the health when it is not good, else an empty text.</summary>
    public static string Health(World world, Texts texts, int person) =>
        world.TryGet<Needs>(new(person), out var needs) && needs.Health < Ill ? texts["need.ill", needs.Health / 10] : "";

    /// <summary>
    /// A sentence about the warm clothes of the person. It is empty for a baby, and in the first year of a
    /// city with no sheep: nobody needs such clothes in the first winter.
    /// </summary>
    public static string Clothes(World world, Texts texts, int person)
    {
        if (Garment.IsWarm(world, new(person)))
        {
            var left = world.Get<Garment>(new(person)).Until - world.Now;
            return texts[left < Calendar.TicksPerYear ? "need.Warmth.clothes-old" : "need.Warmth.clothes"];
        }
        var isTime = world.Now >= Calendar.TicksPerYear || world.Ours<Building>().Any(item => item.Component.Type is BuildingType.Sheepfold or BuildingType.Weaver);
        return isTime && Garment.Wears(world, new(person)) ? texts["need.Warmth.clothes-none"] : "";
    }

    /// <summary>A sentence about wet clothes, or an empty text for a dry person.</summary>
    public static string Wetness(World world, Texts texts, int person) => !world.TryGet<Wet>(new(person), out var wet) ? ""
        : texts[!wet.IsWhole ? "need.wet.legs" : Clock.IsWinter(world.Now) ? "need.wet.cold" : "need.wet.whole"];

    private static NeedBar Bar(string name, int value, int bad) =>
        new(name, value / (float)Needs.Full, value < bad ? Level.Bad : value < Needs.Low ? Level.Low : Level.Good);
}
