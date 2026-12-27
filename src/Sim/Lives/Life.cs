using System.Collections;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;

namespace Terra.Sim.Lives;

/// <summary>What happened to a person. Each one comes from a rule that did it.</summary>
public enum LifeEvent : byte
{
    /// <summary>Born in this city. The first other person is the father, and the second one is the mother.</summary>
    Born,

    /// <summary>Came to the city, or was there when it began.</summary>
    Came,

    /// <summary>A kind of work. It is one line for each skill, and it counts the days with this work.</summary>
    Worked,
    Married,

    /// <summary>Had a child.</summary>
    HadChild,
    LostPartner,
    LostParent,
    LostChild,

    /// <summary>Left the job that the player gave, because something urgent was short. The place is the new workplace.</summary>
    Called,
}

/// <summary>
/// All that the screen needs for the name of a person. A line keeps it, because the other person can be dead or far away
/// when the player reads.
/// </summary>
/// <param name="Id">The number of the person.</param>
/// <param name="Sex">The sex.</param>
/// <param name="Father">The number of the father, or 0.</param>
public sealed record Named(int Id, Sex Sex, int Father)
{
    /// <summary>The name of somebody who lives here now, or null.</summary>
    public static Named? Of(World world, int person) => world.TryGet<Citizen>(new(person), out var citizen)
        ? new(person, citizen.Sex, Family.Of(world, new(person)).Father)
        : null;
}

/// <summary>One line of a life.</summary>
/// <param name="Event">What happened.</param>
/// <param name="At">The tick. For work: the first time.</param>
/// <param name="Who">The other person, or null. For work: the one who worked beside a beginner.</param>
/// <param name="Other">For a birth: the mother.</param>
/// <param name="Skill">For work: its kind.</param>
/// <param name="Days">For work: the number of different days with this work. A day is also a season.</param>
/// <param name="Last">For work: the last day that counts, from the start of the game.</param>
/// <param name="Place">For a call: the kind of the new workplace.</param>
public sealed record LifeLine(
    LifeEvent Event, long At, Named? Who = null, Named? Other = null, Skill Skill = Skill.None, int Days = 0, int Last = 0, BuildingType? Place = null);

/// <summary>Lines that never change. The text shows each one, because the hash of the state needs it.</summary>
public sealed class LifeLines(IEnumerable<LifeLine> lines) : IReadOnlyList<LifeLine>, IEquatable<LifeLines>
{
    private readonly LifeLine[] _lines = [.. lines];

    public int Count => _lines.Length;

    public LifeLine this[int index] => _lines[index];

    public bool Equals(LifeLines? other) => other != null && _lines.AsSpan().SequenceEqual(other._lines);

    public override bool Equals(object? obj) => Equals(obj as LifeLines);

    public override int GetHashCode() => _lines.Length;

    public override string ToString() => string.Join(' ', (object[])_lines);

    public IEnumerator<LifeLine> GetEnumerator() => ((IEnumerable<LifeLine>)_lines).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The story of a person, the oldest line first. A person of an old save has none until something happens.</summary>
/// <param name="Lines">What the player reads.</param>
/// <param name="Rest">
/// Work for which the story has no room, or null. It still counts its days. Else the same work would begin again at one
/// day later, and the story would say too little.
/// </param>
public sealed record Life(LifeLines Lines, LifeLines? Rest = null)
{
    /// <summary>The save of a large city must stay small, and a player reads no long list.</summary>
    public const int MostLines = 10;

    public static Life None { get; } = new(new LifeLines([]));

    public static Life Of(World world, Entity person) => world.TryGet<Life>(person, out var life) ? life : None;

    /// <summary>The work that the person did on the most days, or null.</summary>
    public LifeLine? MainWork => Lines.Where(line => line.Event == LifeEvent.Worked).MaxBy(line => line.Days);
}

/// <summary>The player wants news of this person and of the family.</summary>
public sealed record Remembered;
