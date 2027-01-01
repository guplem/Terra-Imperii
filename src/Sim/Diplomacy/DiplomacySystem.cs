using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// The mind of each neighbor. It looks at the land, feels, and sends people, to the city of the player and to each other
/// one. It has no other power over them: everything that it does is a person with words or goods.
/// </summary>
public sealed class DiplomacySystem(Ways ways) : ISystem
{
    private const int Interval = 200;
    private const int Day = Calendar.TicksPerDay;

    /// <summary>So often somebody looks if a person on the way must turn round.</summary>
    private const int LooksAtTheSun = 100;

    private const int Close = 60;

    private readonly LandWatch _land = new();

    public void Tick(World world)
    {
        SharedViews.EndOld(world);
        if (world.Now % LooksAtTheSun == 0)
        {
            TurnRound(world);
        }
        foreach (var (entity, _) in world.All<City>())
        {
            var city = entity.Id;
            if ((world.Now + (city * 13L)) % Interval != 0 || !Ownership.HasPeople(world, city))
            {
                continue;
            }
            Replies.Give(world, city);
            DropLostDebts(world, city);

            foreach (var other in Rhythm.Listeners(world, city))
            {
                Think(world, city, other);
            }
        }
    }

    // The walk is one long action, and nobody plans before its end.
    private void TurnRound(World world)
    {
        foreach (var (person, journey) in world.All<Journey>())
        {
            if (DayTrip.IsTooLong(world, ways, person, journey))
            {
                world.Remove<Actions.Doing>(person);
            }
        }
    }

    // Nobody lives in the other city any more.
    private static void DropLostDebts(World world, int city)
    {
        foreach (var (entity, debt) in world.All<Agreement>())
        {
            var other = debt.Carrier == city ? debt.Partner : debt.Carrier;
            if (debt.IsBetween(city, other) && other != Ownership.FirstCity && !Ownership.HasPeople(world, other))
            {
                world.Destroy(entity);
            }
        }
    }

    private void Think(World world, int city, int other)
    {
        var isNewDay = Clock.TimeOfDay(world.Now) < Interval;
        _land.Look(world, city, other, isNewDay);
        Feel(world, city, other, isNewDay);
        // Nobody travels in the snow.
        if (Clock.IsWinter(world.Now))
        {
            foreach (var (entity, agreement) in world.All<Agreement>())
            {
                if (agreement.Pause != Pause.Winter && agreement.Carrier == city)
                {
                    world.Set(entity, agreement with { Pause = Pause.Winter });
                }
            }
            return;
        }
        Scouts.Send(world, ways, city, other);
        if (!Outlook.Knows(world, city, other))
        {
            return;
        }
        if (DayTrip.When(world, city, other, Purpose.Trade) == Departure.Now)
        {
            SendCarriers(world, city, other);
        }
        // Soldiers are the answer now, and nobody talks. In the other case, the messenger leaves on another morning.
        if (Raids.Of(world, city, other) != null || DayTrip.When(world, city, other, Purpose.Greet) != Departure.Now)
        {
            return;
        }
        var isOnTheWay = Ownership.All<Journey>(world, city).Any(item => item.Component.Choices.Count > 0);
        var relation = Relations.Of(world, city, other);
        if (!isOnTheWay && (relation.LastMessage < 0 || world.Now - relation.LastMessage >= Day / 2)
            && Messages.Next(world, city, other, relation, _land.Borders) is { } journey)
        {
            if (!(journey.Purpose == Purpose.Propose ? DealTalks.Send(world, city, journey) : Envoys.Send(world, city, journey)))
            {
                return;
            }
            for (var i = 1; i < Messages.Helpers && journey.Purpose == Purpose.BringGift; i++)
            {
                Envoys.Send(world, city, journey);
            }
            var isNeed = NeedOffers.IsNeed(journey);
            if (journey.Purpose == Purpose.Propose && !isNeed)
            {
                Proposals.Remember(world, city, other);
            }
            Relations.Change(world, city, other, known => known with
            {
                LastMessage = world.Now,
                Topic = journey.Purpose == Purpose.Visit ? journey.Topic : known.Topic,
                NextOffer = isNeed ? world.Now + NeedOffers.Pause : known.NextOffer,
                // Silence is an answer too. Nobody begs again on the next morning.
                NextAsk = journey.Purpose is Purpose.AskForFood or Purpose.AskForWood ? world.Now + Outcomes.HelpPause : known.NextAsk,
                NextPresent = journey.Purpose == Purpose.BringGift ? world.Now + (Calendar.TicksPerYear / 2) : known.NextPresent,
            });
        }
    }

    /// <summary>The building makes the city afraid, because it stands so near.</summary>
    internal static bool IsClose(KnownBuilding item, Cell middle) => !item.Building.Kind.Open
        && Math.Max(Math.Abs(item.Building.Column - middle.C), Math.Abs(item.Building.Row - middle.R)) < Close;

    private static void Feel(World world, int city, int other, bool isNewDay)
    {
        var (own, theirs) = (Ownership.All<Needs>(world, city).Count, Outlook.People(world, city, other));
        var middle = Cell.Of(Ownership.Middle(world, city));
        var near = Outlook.Buildings(world, city, other).Count(item => IsClose(item, middle));
        RelationReason[] facts =
        [
            new(RelationPart.Fear, RelationCause.Larger, 10 * Math.Clamp(((theirs * 100 / own) - 100) / 3, 0, 50)),
            new(RelationPart.Fear, RelationCause.BuildsClose, 10 * Math.Min(24, near * 3)),
        ];
        var before = Relations.Of(world, city, other);
        var after = facts.Aggregate(isNewDay ? Relations.Fade(before) : before, Relations.With);
        if (after.Reasons.ToString() != before.Reasons.ToString())
        {
            Relations.Change(world, city, other, _ => after);
        }
    }

    private static void SendCarriers(World world, int city, int other)
    {
        // Few people can go on one day. Food and firewood go first, because hungry and cold people cannot wait for the rest.
        var debts = world.All<Agreement>().Where(item => item.Component.Carrier == city && item.Component.Partner == other && item.Component.Next <= world.Now);
        foreach (var (entity, debt) in debts.OrderBy(item => Rank(item.Component)).ToArray())
        {
            // Nothing stays open for ever, also when each carrier gets lost on the way.
            if (world.Now > debt.Until)
            {
                world.Destroy(entity);
                News.Report(world, NoticeKind.TradeStopped, Severity.Info, Ownership.Middle(world, city), city: other, neighbor: city);
                continue;
            }
            var (party, pause) = Market.Party(world, debt);
            var sent = 0;
            while (sent < party
                && Envoys.Send(world, city, new(other, Purpose.Trade, entity.Id, Stage.Load, world.Now, debt.Brings, debt.Takes)))
            {
                sent++;
            }
            if (sent > 0)
            {
                world.Set(entity, debt with { Next = world.Now + (Day / 2), Carriers = sent, Pause = Pause.None });
                if (debt.Pause != Pause.None && !world.All<Agreement>().Any(item => item.Component.Carrier == city && item.Component.Partner == other && item.Component.Pause != Pause.None))
                {
                    News.TakeBack(world, NoticeKind.TradeWaits, other, city); // They come today after all.
                }
                continue;
            }
            pause = party > 0 ? Pause.NobodyCanGo : pause;
            if (pause != debt.Pause)
            {
                world.Set(entity, debt with { Pause = pause });
                News.Report(world, NoticeKind.TradeWaits, Severity.Info, Ownership.Middle(world, city), city: other, neighbor: city);
            }
            // The other city can have goods again, and only somebody who goes there knows it.
            if (pause == Pause.WeNeedOurs && Market.IsOld(world, city, other) && world.All<Journey>().All(item => item.Component.Subject != entity.Id))
            {
                Envoys.Send(world, city, new(other, Purpose.Trade, entity.Id, Stage.Load, world.Now, debt.Brings, debt.Takes));
            }
        }
    }

    private static int Rank(Agreement debt) => (debt.Brings.Amount > 0 ? debt.Brings : debt.Takes).Good switch
    {
        var good when Market.IsFood(good) => 0,
        Good.Wood => 1,
        _ => 2,
    };
}
