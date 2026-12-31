using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Play.Tutorial;

/// <summary>One lesson: one small action, when it comes, and what ends it. Its texts are <c>tutorial.</c> and this name.</summary>
/// <param name="Name">It stays for ever, because the disk of the player has it.</param>
public sealed record LessonRow(string Name)
{
    /// <summary>The moment to begin. A lesson about a building has <see cref="Place"/>, and both must be true.</summary>
    public Func<LessonMoment, bool> Begins { get; init; } = _ => true;

    /// <summary>A shown lesson leaves when this is not true any more, and it can come back. With none, it stays until it is done.</summary>
    public Func<LessonMoment, bool>? Stays { get; init; }

    /// <summary>The ready buildings that the lesson is about. A new one begins it, and an old one when the player selects it.</summary>
    public Func<World, Entity, bool>? Place { get; init; }

    /// <summary>The ticks for which <see cref="Place"/> must stay true before it begins.</summary>
    public long Steady { get; init; }

    /// <summary>Only a selected building begins it.</summary>
    public bool NeedsSelection { get; init; }

    /// <summary>The order that ends it, also before it came.</summary>
    public Func<World, Order, bool>? Order { get; init; }

    /// <summary>The state of the screen that ends it, also before it came.</summary>
    public Func<LessonMoment, bool>? Done { get; init; }

    /// <summary>It comes with no quiet minute before it.</summary>
    public bool Follows { get; init; }

    /// <summary>It comes also when somebody starves or freezes.</summary>
    public bool IsForNeed { get; init; }

    /// <summary>It comes also during an attack.</summary>
    public bool IsForFight { get; init; }

    /// <summary>It is for the time inside a person. The others are for the view from above.</summary>
    public bool IsInside { get; init; }

    /// <summary>The lesson that must be known before, and how many quiet times lie between both.</summary>
    public (string Name, int Times)? After { get; init; }

    /// <summary>The end of the key of its words, for a lesson with other words at another moment.</summary>
    public IReadOnlyList<string> Forms { get; init; } = [];

    public Func<LessonMoment, string?>? Form { get; init; }
}
