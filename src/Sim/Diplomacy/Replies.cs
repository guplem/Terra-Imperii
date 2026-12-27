using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// How a city of the computer answers the messengers of the others. It has the same answers as the player and pays with
/// its own goods. The answer follows what it feels and its character, so each two cities get a story of their own.
/// </summary>
internal static class Replies
{
    /// <summary>In hundredths of a day. With less food, a city gives nothing away.</summary>
    private const int FoodToGive = 400;

    public static void Give(World world, int city)
    {
        foreach (var (person, journey) in world.All<Journey>())
        {
            if (journey.Host != city || journey is not { Stage: Stage.Wait, Answer: Choice.None })
            {
                continue;
            }
            foreach (var choice in Wishes(world, city, Ownership.Of(world, person), journey))
            {
                if (Outcomes.Answer(world, city, person, choice) == Refusal.None)
                {
                    break;
                }
            }
        }
    }

    /// <summary>The best answer first, out of those that the city can afford. The next one counts when the first one is not possible.</summary>
    internal static IReadOnlyList<Choice> Wishes(World world, int city, int guest, Journey journey) =>
        [.. Feelings(world, city, guest, journey).Where(choice => MayorAnswers.CanAfford(world, city, journey, choice))];

    // The last answer of each list never costs anything.
    private static IReadOnlyList<Choice> Feelings(World world, int city, int guest, Journey journey)
    {
        var relation = Relations.Of(world, city, guest);
        var character = Character.Of(world, city);
        var isFriend = relation.Trust >= Relation.Friend;
        var isAngry = relation.Stance == Stance.Closed || relation.Trust <= character.LeastTrust;
        var canGive = Pantry.FoodDays(world, 0, city) >= FoodToGive;
        return journey.Purpose switch
        {
            Purpose.Greet or Purpose.Visit => isAngry ? [Choice.SendAway] : isFriend && canGive ? [Choice.GiveGift, Choice.Welcome] : [Choice.Welcome],
            Purpose.AskForFood => canGive && !isAngry ? [Choice.GiveGift, Choice.Refuse] : [Choice.Refuse],
            Purpose.AskForWood => canGive && !isAngry && Pantry.FuelDays(world, city) >= Topics.EnoughFuel ? [Choice.GiveGift, Choice.Refuse] : [Choice.Refuse],
            Purpose.OfferTrade => !isAngry && Market.HasRoom(world, city, guest, journey.Subject) ? [Choice.Accept] : [Choice.Refuse],
            // Two cities that watch the land together. It costs goods, so only a friend says yes.
            Purpose.OfferView => isFriend && !isAngry ? [Choice.Pay, Choice.Refuse] : [Choice.Refuse],
            Purpose.OfferPeace => [Choice.Accept],

            // Who has a place to dig lets the others dig too. Who shares a zone gives some of what lies there.
            Purpose.AskToDig => isAngry ? [Choice.Refuse] : DigRights.HasPlace(world, city, Digging.GoodOf(world, new(journey.Subject))) ? [Choice.Accept] : [Choice.GiveGift, Choice.Refuse],
            Purpose.AskToShare => isAngry ? [Choice.Refuse] : [Choice.GiveGift, Choice.Refuse],

            // A hot city that does not like them gives a hard answer once. Before the doors close, everybody is careful.
            Purpose.Complain => isAngry && character.Temper == Trait.Hot ? [Choice.Refuse] : [Choice.TakeAway, Choice.Apologize],
            Purpose.Warn => [Choice.TakeAway, Choice.Pay, Choice.Refuse],
            Purpose.ComplainOfTrees or Purpose.ComplainOfViolence or Purpose.ComplainOfDeal => isAngry && character.Temper == Trait.Hot
                ? [Choice.Refuse] : [Choice.Pay, Choice.Apologize],
            Purpose.WarnOfTrees => [Choice.Pay, Choice.Refuse],
            _ => [],
        };
    }
}
