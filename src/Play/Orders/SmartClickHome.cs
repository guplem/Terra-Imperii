using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Orders;

namespace Terra.Play.Orders;

/// <summary>A click on a home gives it to the family of the selected people.</summary>
public sealed partial class SmartClick
{
    public const string LiveKey = "live";
    private const string FullKey = "order.home-full";

    // The first answer to a click. A full home says so at once, because a walk there helps nobody.
    private Response? Move(int[] people, Entity home) =>
        LiveIn(people, home) is { } move && (move.Answer != Answer.No || move.Text == FullKey) ? move : null;

    // It is null for a place that is no home of ours, for the home where they live already, and for people of several families: one
    // home is for one family, so all of them only walk there.
    private Response? LiveIn(int[] people, Entity home)
    {
        if (people.Length == 0 || world.IsForeign(home.Id) || !HomeWords.IsHome(world, home.Id) || FamilyWords.HomeOf(world, people[0]) == home.Id)
        {
            return null;
        }
        var family = Moves.Family(world, new(people[0]));
        if (people.Any(id => id != people[0] && !family.Contains(new(id))))
        {
            return null;
        }
        var refusal = Moves.Check(world, new(people[0]), home);
        return refusal == Refusal.None ? new(Answer.Work, "order.live-here", [new MoveHome(people[0], home.Id)]) : Response.No(refusal == Refusal.NoRoom ? FullKey : Response.KeyOf(refusal));
    }
}
