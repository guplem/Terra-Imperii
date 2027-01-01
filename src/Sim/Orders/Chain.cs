using System.Collections;
using Terra.Sim.Core;

namespace Terra.Sim.Orders;

/// <summary>One order of a chain.</summary>
/// <param name="Number">It stays the same while other steps come and go, so a click can name the step.</param>
/// <param name="Order">The order, as the player gives it alone.</param>
public sealed record ChainStep(int Number, Order Order);

/// <summary>How far the first step of a chain is.</summary>
public enum ChainState : byte
{
    /// <summary>It did not begin. The person ends something else first, such as a meal.</summary>
    Waits,

    /// <summary>It began. A need can stop it, and then it begins again.</summary>
    Goes,

    /// <summary>Its last action began, so nothing of it is left after that.</summary>
    Ends,
}

/// <summary>
/// What a person does one after another, because the player held Shift. Only the first step is an errand of the person, so only
/// this one keeps goods and room. A person with no chain has no such component.
/// </summary>
/// <param name="Steps">The step of now and the next ones. It is never empty.</param>
/// <param name="State">How far the first step is.</param>
/// <param name="City">The city that gave the orders. Somebody who moves to another city forgets them.</param>
/// <param name="Next">The number of the next step.</param>
/// <param name="Tool">The step that took the tool in the hand. The person keeps it until the chain is over, and then it goes back.</param>
public sealed record Chain(StepList Steps, ChainState State, int City, int Next, Perform? Tool = null)
{
    public const int MostSteps = 8;
}

/// <summary>A list that the state hash can read.</summary>
public sealed class StepList(IEnumerable<ChainStep> steps) : IReadOnlyList<ChainStep>, IEquatable<StepList>
{
    private readonly ChainStep[] _steps = [.. steps];

    public int Count => _steps.Length;

    public ChainStep this[int index] => _steps[index];

    public bool Equals(StepList? other) => other != null && _steps.AsSpan().SequenceEqual(other._steps);

    public override bool Equals(object? obj) => Equals(obj as StepList);

    public override int GetHashCode() => _steps.Length == 0 ? 0 : (_steps.Length * 4096) + _steps[0].Number;

    public override string ToString() => string.Join(' ', (object[])_steps);

    public IEnumerator<ChainStep> GetEnumerator() => ((IEnumerable<ChainStep>)_steps).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
