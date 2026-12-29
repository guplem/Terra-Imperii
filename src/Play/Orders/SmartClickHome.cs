using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Orders;

namespace Terra.Play.Orders;

/// <summary>A click on a home gives it to the family of the first person.</summary>
public sealed partial class SmartClick
{
    public const string LiveKey = "live";

    // It is null for a place that is no home of ours, and for the home where they live already.
    private Response? LiveIn(int[] people, Entity home)
    {
        if (people.Length == 0 || world.IsForeign(home.Id) || !HomeWords.IsHome(world, home.Id) || FamilyWords.HomeOf(world, people[0]) == home.Id)
        {
            return null;
        }
        var refusal = Moves.Check(world, new(people[0]), home);
        return refusal == Refusal.None ? new(Answer.Work, "order.live-here", [new MoveHome(people[0], home.Id)]) : Response.No(refusal == Refusal.NoRoom ? "order.home-full" : Response.KeyOf(refusal));
    }
}
