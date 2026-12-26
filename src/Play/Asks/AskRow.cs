using Terra.Play.Panels;
using Terra.Sim.Asks;
using Terra.Sim.Goods;

namespace Terra.Play.Asks;

/// <summary>One line of what the player asked a place for, as a meter.</summary>
/// <param name="Good">The good.</param>
/// <param name="Name">Its name, such as "Spears".</param>
/// <param name="Form">How long it counts.</param>
/// <param name="Amount">The number that the player chose. For "always", it is what fits.</param>
/// <param name="Meter">What is done.</param>
public sealed record AskRow(Good Good, string Name, AskForm Form, int Amount, MeterState Meter)
{
    public bool IsBring => Form == AskForm.Bring;

    /// <summary>The whole wish in words, for a tip and for who cannot see the picture: "Make 8 spears: 3 are ready".</summary>
    public string Sentence { get; init; } = "";

    /// <summary>What it waits for, or nothing.</summary>
    public string Wait { get; init; } = "";

    /// <summary>The largest number that makes sense here.</summary>
    public int Room { get; init; }

    /// <summary>What still fits now. A number that only counts new goods cannot be larger.</summary>
    public int Free { get; init; }

    /// <summary>People work or walk for this line now.</summary>
    public bool IsNow { get; init; }
}
