using Terra.Sim.Saves;

namespace Terra.Sim.Citizens;

public enum Skill : byte
{
    None,
    Woodcutting,
    Quarrying,
    Farming,
    Milling,
    Baking,
    Building,
    Fighting,
    Herding,
    Weaving,
    Pottery,
    Hunting,
}

/// <summary>The practice of a person in each kind of work, in ticks of work. A new trade is only a new <see cref="Skill"/>.</summary>
public sealed record Skills
{
    // Ten minutes of work, which is more than one day of it, give half of the best level.
    private const int HalfWay = 6_000;

    private static readonly Skill[] Trades = [.. Enum.GetValues<Skill>().Where(skill => skill != Skill.None)];

    [ByName(typeof(Skill))]
    private readonly int[] _practice;

    private Skills(int[] practice) => _practice = practice;

    public static Skills None { get; } = new(new int[Trades.Length + 1]);

    /// <summary>From 0 to 999. It grows fast at first and then slowly. A master works twice as fast.</summary>
    public int Level(Skill skill)
    {
        long practice = Practice(skill);
        return (int)(practice * 1000 / (practice + HalfWay));
    }

    public int Practice(Skill skill) => _practice[(int)skill];

    public Skills After(Skill skill, int ticks)
    {
        if (skill == Skill.None)
        {
            return this;
        }
        var next = (int[])_practice.Clone();
        next[(int)skill] += ticks;
        return new(next);
    }

    public bool Equals(Skills? other) => other is not null && _practice.AsSpan().SequenceEqual(other._practice);

    public override int GetHashCode() => _practice.Aggregate(17, (all, ticks) => (all * 31) + ticks);

    // The text of the state hash, and it is the same as before the list. A trade after the first seven is there only when
    // this person knows it, so a city without the new work keeps its hash. The two trades of wool came together.
    private bool IsInText(Skill skill) => skill <= Skill.Fighting || Practice(skill) > 0
        || (skill <= Skill.Weaving && Practice(Skill.Herding) + Practice(Skill.Weaving) > 0);

    public override string ToString() =>
        $"Skills {{ {string.Join(", ", Trades.Where(IsInText).Select(skill => $"{skill} = {Practice(skill)}"))} }}";
}
