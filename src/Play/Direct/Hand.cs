using Terra.Sim.Actions;

namespace Terra.Play.Direct;

/// <summary>One thing that the action key can do now.</summary>
/// <param name="Act">For the rules.</param>
/// <param name="Text">For the player, such as "Take 2 logs".</param>
/// <param name="Pet">The number of a pet to stroke, or 0. The rules do not know it, so the act says nothing then.</param>
public sealed record Choice(Act Act, string Text, int Pet = 0);

/// <summary>What the hands of the body can do at this place.</summary>
/// <param name="Choices">The most sensible one is the first.</param>
/// <param name="Why">Why the thing in front gives no choice, or an empty text.</param>
/// <param name="IsSure">False when the first choice only lays the tool down. The player must choose it.</param>
/// <param name="Tip">Where the right tool is, or an empty text.</param>
public sealed record Hand(IReadOnlyList<Choice> Choices, string Why, bool IsSure, string Tip = "")
{
    /// <summary>The same hand with a pet in front of it. The work comes first, and then the pet before a load or a tool on the ground.</summary>
    public Hand With(Choice pet) => IsSure ? this with { Choices = [.. Choices, pet] } : new([pet, .. Choices], "", true, Tip);
}
