using Terra.Sim.Borders;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>What a computer city wants to say to another one now.</summary>
internal static class Messages
{
    /// <summary>
    /// With absolute vision, the first messenger usually arrives between the fifth and the tenth minute: after the first
    /// hints, and before the player thinks that nobody lives there. With fog, the neighbor must find the player first.
    /// </summary>
    private const int FirstVisit = 3_200;
    private const int TicksForEachCell = 11;
    private const int Day = Calendar.TicksPerDay;

    /// <summary>In hundredths of a day. After a bad harvest, a city asks before its people starve.</summary>
    private const int HungryCity = 220;
    private const int ColdCity = 150;
    internal const int Helpers = 3;

    /// <summary>A hot city with such a bad opinion does not lose time with a complaint.</summary>
    private const int VeryHot = 75;
    private const int BadOpinion = -15;

    /// <summary>
    /// The messenger arrives and sees the store. The own city knew only old news, so the messenger chooses here what to
    /// ask for, and never talks about a lack that is not there.
    /// </summary>
    public static Journey AtTheDoor(World world, int city, Journey journey)
    {
        if (city == Ownership.FirstCity || Vision.Of(world).IsAbsolute)
        {
            return journey;
        }
        var stores = StoreNews.Look(world, city, journey.Host);
        var isWrong = journey.Topic == Topic.Winter && stores.FuelDays >= Topics.EnoughFuel;
        return WithPrice(world, city, journey, stores) with { Topic = isWrong ? Topic.Daily : journey.Topic };
    }

    private static Journey WithPrice(World world, int city, Journey journey, StoreNews? stores)
    {
        if (Journey.IsAboutLand(journey.Purpose) && world.TryGet<Grievance>(new(journey.Subject), out var wrong))
        {
            var (price, loads) = Market.Price(world, city, stores, wrong);
            return journey with { Gets = price, Loads = loads };
        }
        if (stores == null)
        {
            return journey;
        }
        (Load Load, int Loads)? ask = journey.Purpose switch
        {
            Purpose.Greet or Purpose.Visit => (Market.Present(stores), 1),
            Purpose.AskForFood => Market.Help(stores, [.. GoodKinds.Foods]),
            Purpose.AskForWood => Market.Help(stores, Good.Wood),
            Purpose.AskToDig or Purpose.AskToShare => Market.Help(stores, Digging.GoodOf(world, new(journey.Subject))),
            Purpose.OfferView => (Market.PriceOfView(world, city, stores), 1),
            _ => null,
        };
        return ask is { } goods ? journey with { Gets = goods.Load, Loads = goods.Loads } : journey;
    }

    // The most important word first. The land comes before food, and food before trade.
    public static Journey? Next(World world, int city, int other, Relation relation, KnownBorders borders)
    {
        var character = Character.Of(world, city);
        Journey Say(Purpose purpose, int subject = 0, Load? gives = null) => WithPrice(world, city, new(
            other, purpose, subject, gives == null ? Stage.Go : Stage.Load, world.Now, gives ?? Load.None, Load.None,
            Tone: character.Tone(purpose), IsClosed: relation.Stance == Stance.Closed && purpose is Purpose.Warn or Purpose.WarnOfTrees or Purpose.ComplainOfViolence or Purpose.ComplainOfDeal), Outlook.Stores(world, city, other));

        var isFirst = relation.LastMessage < 0;
        if (isFirst && world.Now + (Apart(world, city, other) * TicksForEachCell) < FirstVisit + character.Shyness)
        {
            return null;
        }
        // Behind closed doors, there is not much to say. A greedy city comes back sooner, for the payment.
        var isSilent = relation.Stance == Stance.Closed && world.Now - relation.LastMessage < character.Silence;
        if (!isSilent && Rhythm.CanInterrupt(world, city, other) && AboutLand(world, city, other, relation, character) is { } wrong)
        {
            // The first word about a wrong is never a threat, also behind closed doors.
            var isThreat = wrong.Grievance.Asked > 0 && Raids.CanThreaten(world, city, other);
            return Say(!isThreat ? wrong.Purpose : wrong.Grievance.Cause == GrievanceCause.Building ? Purpose.Threaten : Purpose.ThreatenForHarm, wrong.Subject);
        }
        if (!Rhythm.IsTurn(world, city, other))
        {
            return null;
        }
        if (relation.Stance == Stance.Closed)
        {
            var isOver = Grievances.Of(world, city, other).All(item => !Grievances.IsOpen(world, item.Grievance));
            return isOver && world.Now - Math.Max(relation.Since, relation.LastMessage) >= character.Delay(Day) ? Say(Purpose.OfferPeace) : null;
        }
        // An open city starts with an offer.
        if (isFirst && (character.Manner != Trait.Open || Offer() is null))
        {
            return Say(Purpose.Greet);
        }
        if (relation.Trust > -20 && relation.NextAsk <= world.Now && Help(world, city) is { } help)
        {
            return Say(help);
        }
        if (!isFirst && DigTalks.Choose(world, city, other, relation, borders) is { } wish)
        {
            return Say(wish.Purpose, wish.Subject);
        }
        // A trade feeds more people than a present, so a present comes only when no offer can.
        var offered = Offer();
        var isGrateful = relation.Reasons.Items.Any(reason => reason.Cause == RelationCause.Helped);
        if ((offered is null || relation.NextOffer > world.Now) && (relation.Trust >= Relation.Friend || isGrateful) && Outlook.IsHungry(world, city, other) && Pantry.FoodDays(world, 0, city) > 2 * HungryCity
            && world.Now - relation.LastMessage >= Day)
        {
            return Say(Purpose.BringGift, gives: Market.Meals(world, city));
        }
        var isWarm = relation.Trust >= Relation.Warm;
        if (isWarm && Clock.SeasonOf(world.Now) == Season.Autumn && world.Now - relation.LastMessage >= Day / 2 && relation.NextPresent <= world.Now
            && Market.Present(world, city, other, Helpers) is { } present)
        {
            return Say(Purpose.BringGift, gives: present);
        }
        if (offered is not { } offer)
        {
            // Something small, so that the neighbor is alive. Nobody walks each day to people who do not answer.
            var isQuiet = Grievances.Of(world, city, other).All(item => !Grievances.IsOpen(world, item.Grievance));
            if (relation.Trust >= Relation.Friend && relation.NextOffer <= world.Now && SharedViews.CanOffer(world, city, other))
            {
                return Say(Purpose.OfferView);
            }
            return isQuiet && relation.Trust > character.LeastTrust && world.Now - relation.LastMessage >= (Day - DiplomacySystem.LastStart) << Math.Min(relation.Ignored, 3)
                ? Proposals.Choose(world, city, other, relation) ?? Say(Purpose.Visit) with { Topic = Topics.Choose(world, city, other, relation), Tone = Trait.None }
                : null;
        }
        var entity = world.Create();
        world.Set(entity, offer);
        return Say(Purpose.OfferTrade, entity.Id) with { Tone = isFirst ? Trait.Open : character.Desire };

        Agreement? Offer() =>
            relation.Trust > character.LeastTrust && (relation.NextOffer <= world.Now || Outlook.IsHungry(world, city, other))
            && Market.HasRoom(world, city, other)
                ? Market.Offer(world, city, other, relation.Trust)
                : null;
    }

    private static Purpose? Help(World world, int city) =>
        Pantry.FoodDays(world, 0, city) < HungryCity && world.Now > Day ? Purpose.AskForFood
        : Clock.SeasonOf(world.Now) == Season.Autumn && Pantry.FuelDays(world, city) < ColdCity
            ? Purpose.AskForWood
        : null;

    private static int Apart(World world, int city, int other)
    {
        var (from, to) = (Cell.Of(Ownership.Middle(world, city)), Cell.Of(Outlook.Middle(world, city, other)));
        return Math.Max(Math.Abs(from.C - to.C), Math.Abs(from.R - to.R));
    }

    // A complaint comes first in most cases. A warning comes after bad answers. Trade and fear make the city patient, but
    // each visit and each empty excuse takes some of that patience away.
    private static (Purpose Purpose, int Subject, Grievance Grievance)? AboutLand(
        World world, int city, int other, Relation relation, Character character)
    {
        var worst = Grievances.Of(world, city, other)
            .Where(item => Grievances.IsOpen(world, item.Grievance) && item.Grievance.Talks != Talks.Promised)
            .OrderByDescending(item => item.Grievance.Points).ThenBy(item => item.Entity.Id).ToArray();
        var resolve = Grievances.Total(world, city, other) + (Math.Max(0, -relation.Trust) / 2) + (Math.Max(0, relation.Excuses - 2) * 15)
            - (Math.Max(0, relation.Trust) / 5) - (relation.Fear / 2) - (relation.Trade * (50 + character.Greed) / 200);
        foreach (var (entity, wrong) in worst)
        {
            var waited = world.Now - wrong.Since;
            bool IsTime(int days) => waited >= character.Delay(days * Day);
            var isResolute = resolve + (wrong.Asked * 6) >= character.Resolute;
            bool? warns = wrong.Talks switch
            {
                Talks.None => !IsTime(1) ? null : character.Heat >= VeryHot && relation.Trust <= BadOpinion,
                Talks.Apologized => IsTime(3) ? isResolute && wrong.Asked > 1 : null,
                Talks.Refused when isResolute => IsTime(2) ? true : null,
                Talks.Refused => IsTime(5) ? false : null,
                _ => IsTime(6) ? true : null,
            };
            if (warns is { } isWarning)
            {
                // The next blow closes the doors, so a warning would only repeat the complaint.
                if (wrong.Cause is GrievanceCause.Violence or GrievanceCause.BrokenDeal)
                {
                    return (wrong.Cause == GrievanceCause.Violence ? Purpose.ComplainOfViolence : Purpose.ComplainOfDeal, entity.Id, wrong);
                }
                return wrong.Cause == GrievanceCause.Trees
                    ? (isWarning ? Purpose.WarnOfTrees : Purpose.ComplainOfTrees, entity.Id, wrong)
                    : (isWarning ? Purpose.Warn : Purpose.Complain, entity.Id, wrong);
            }
        }
        return null;
    }
}
