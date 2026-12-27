using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Play.Orders;

/// <summary>What the player sees on the ground after a click.</summary>
public enum Answer : byte
{
    Go,
    Work,
    Build,
    Chop,
    Carry,

    /// <summary>Soldiers go to a place or stay near somebody.</summary>
    Guard,
    Fight,
    No,
}

/// <summary>What a click means: the orders for the rules, and the answer for the player.</summary>
/// <param name="Answer">The mark on the ground.</param>
/// <param name="Text">The key of the words beside the mark.</param>
/// <param name="Orders">The orders. A refusal has none.</param>
public sealed record Response(Answer Answer, string Text, IReadOnlyList<Order> Orders)
{
    public static Response No(string text) => new(Answer.No, text, []);

    public static Response No(Refusal reason) => No(KeyOf(reason));

    public static string KeyOf(Refusal reason) => $"refusal.{reason}";
}
