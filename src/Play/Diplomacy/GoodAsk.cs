using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;

namespace Terra.Play.Diplomacy;

/// <summary>A reason to go to a neighbor: we lack a good, and they have some to spare.</summary>
public static class GoodAsk
{
    private const int Us = Ownership.FirstCity;

    /// <summary>So many loads are in the new deal. They bring a small place back to work, and the player can change them.</summary>
    private const int Loads = 3;

    /// <summary>
    /// The button for a good that we lack, or null. It counts only with what our people saw in their stores. It is also null when we
    /// asked them for it already, when they closed their doors, or when our square can take no order.
    /// </summary>
    internal static WayOut? For(World world, Texts texts, Good good)
    {
        if (!GoodKinds.Traded.Contains(good) || NeighborNews.Known(world) is not { Count: > 0 } known)
        {
            return null;
        }
        var closed = Relations.ClosedTo(world, Us);
        var best = known.Where(city => DealGuess.CanOrder(world, city) && !closed.Contains(city) && !Wars.IsOn(world, city, Us) && !IsAsked(world, city, good))
            .Select(city => (City: city, Stores: DealJudge.Known(world, city, Us)))
            .Where(item => item.Stores is { } stores && DealJudge.CanSpare(stores, good, Loads))
            .OrderByDescending(item => item.Stores!.Held[good]).ThenBy(item => item.City).Select(item => (int?)item.City).FirstOrDefault();
        return best is { } neighbor
            ? new(StepKind.Ask, texts["notice.help.ask", NeighborNews.Name(world, texts, neighbor), texts[$"good.{good}"]], Thing: neighbor) { Good = good }
            : null;
    }

    /// <summary>Puts the good into the draft, when it is not there yet. The rest of the deal stays as the player left it.</summary>
    public static void Fill(DealDraft draft, Good good)
    {
        var part = DealPart.Goods(good, 1);
        if (!draft.IsIn(part, false))
        {
            draft.Change(false, part, Loads);
        }
    }

    // Also after a no: the same question again so soon would only be a second no.
    private static bool IsAsked(World world, int city, Good good) => DealRules.Between(world, Us, city).Any(item =>
        (item.Deal.From == Us ? item.Deal.Gets : item.Deal.Gives).Items.Any(part => part.Kind == DealKind.Goods && part.Load.Good == good));
}
