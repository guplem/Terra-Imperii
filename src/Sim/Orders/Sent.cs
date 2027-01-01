using Terra.Sim.Core;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>
/// The player gave this person the errand of now. Without it, nobody could say later if the person chose the work. It ends
/// with the errand.
/// </summary>
/// <param name="Kind">The kind of the errand.</param>
/// <param name="To">Its goal. The other parts of an errand change on the way.</param>
public sealed record Sent(ErrandKind Kind, int To)
{
    /// <summary>The person does this because of the player.</summary>
    public static bool Is(World world, Entity person) => world.TryGet<Sent>(person, out var sent) && sent.IsFor(world, person);

    /// <summary>The errand of the player goes on as another one: the logs of the tree, or the next bush.</summary>
    internal static void Follow(World world, Entity person, Errand errand)
    {
        world.Set(person, new Sent(errand.Kind, errand.To));
        Chains.Follow(world, person, errand);
    }

    /// <summary>Forgets the orders that are over.</summary>
    internal static void Tidy(World world)
    {
        foreach (var (person, sent) in world.All<Sent>())
        {
            if (!sent.IsFor(world, person))
            {
                world.Remove<Sent>(person);
            }
        }
    }

    private bool IsFor(World world, Entity person) => world.TryGet<Errand>(person, out var errand) && errand.Kind == Kind && errand.To == To;
}
