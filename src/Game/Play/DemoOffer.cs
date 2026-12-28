using Terra.Game.Shell;
using Terra.Sim.Cities;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>A neighbor that begins a deal. In a normal game it comes only after a long friendship.</summary>
internal static partial class Demo
{
    private const int Asked = 1;

    // The messenger who waits here now brings a lesson, and asks a little stone for it.
    private static void Offer(SimWorld rules)
    {
        if (Arguments.Value("offer") is not { } piece)
        {
            return;
        }
        var (person, journey) = rules.All<Journey>().First(item => item.Component is { Host: Ownership.FirstCity, Stage: Stage.Wait });
        var deal = rules.Create();
        rules.Set(deal, new Deal(Ownership.Of(rules, person), journey.Host, new([DealPart.Teach(Enum.Parse<Piece>(piece))]), new([DealPart.Goods(Good.Stone, Asked)]), DealState.Offered, rules.Now));
        rules.Set(person, journey with { Purpose = Purpose.Propose, Subject = deal.Id, Gives = Load.None, Gets = Load.None, Tone = Trait.None });
    }
}
