namespace Terra.Sim.Cities;

/// <summary>
/// How well a computer city plans. It changes only the plan: never the goods, never what the city knows, and never its
/// wish to fight.
/// </summary>
public enum RivalSkill : byte
{
    /// <summary>It thinks late, forgets things and sees only today, as a new player does.</summary>
    Easy,
    Normal,
    Hard,

    /// <summary>It sees the whole year and wastes nothing.</summary>
    VeryHard,
}

/// <summary>Who leads a computer city. It is a component of the city. A city without it is from an old save, and normal.</summary>
public sealed record Leadership(RivalSkill Skill);
