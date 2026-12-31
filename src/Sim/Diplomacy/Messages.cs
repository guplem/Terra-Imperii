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
        return WithPrice(world, city, journey, stores) with
        {
            Topic = journey.Topic switch
            {
                Topic.Winter when stores.FuelDays >= Topics.EnoughFuel => Topic.Daily,
                Topic.YourHunger when !Market.IsHungry(stores) => Topic.FoodToSpare,
                var topic => topic,
            },
        };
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

    // The most important word first. The land comes before food, and food before the other goods.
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
        // Its people still bring the goods for an offer together. That offer is the next word. Only hunger and cold do not wait longer than a day for it.
        if (DealRules.Between(world, city, other).Where(item => item.Deal.From == city && item.Deal.State == DealState.Waiting).Select(item => item.Deal).FirstOrDefault() is { } order)
        {
            return world.Now - order.Since > Day && relation.Trust > -20 && relation.NextAsk <= world.Now && Help(world, city) is { } plea ? Say(plea) : null;
        }
        // Who builds a square wants to hear others. Before that, only a wrong or a real need is a reason to come.
        var isWelcome = Outlook.HasSquare(world, city, other);

        // An open city that needs something starts with an offer.
        if (isFirst)
        {
            return (character.Manner == Trait.Open || !isWelcome ? Offer(true) ?? Offer(false) : null) ?? (isWelcome ? Say(Purpose.Greet) : Help(world, city) is { } first ? Say(first) : null);
        }
        // Who can pay does not beg, and who can pay for our food gets much more of it than a present.
        if (Offer(true) is { } urgent)
        {
            return urgent;
        }
        if (relation.Trust > -20 && relation.NextAsk <= world.Now && Help(world, city) is { } help)
        {
            return Say(help);
        }
        if (DigTalks.Choose(world, city, other, relation, borders) is { } wish)
        {
            return Say(wish.Purpose, wish.Subject);
        }
        var isGrateful = relation.Reasons.Items.Any(reason => reason.Cause == RelationCause.Helped);
        if ((relation.Trust >= Relation.Friend || isGrateful) && Outlook.IsHungry(world, city, other) && Pantry.FoodDays(world, 0, city) > 2 * NeedOffers.HungryCity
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
        // Nobody walks each day to people who do not answer.
        var canTalk = relation.Trust > character.LeastTrust && world.Now - relation.LastMessage >= (Day - DiplomacySystem.LastStart) << Math.Min(relation.Ignored, 3)
            && Grievances.Of(world, city, other).All(item => !Grievances.IsOpen(world, item.Grievance));
        // It comes one time in four days, and the peace of a frightened city must not wait for a load of stone.
        if (canTalk && isWelcome && Proposals.Choose(world, city, other, relation) is { } proposal)
        {
            return proposal;
        }
        if (Offer(false) is { } offer)
        {
            return offer;
        }
        if (isWelcome && relation.Trust >= Relation.Friend && relation.NextOffer <= world.Now && SharedViews.CanOffer(world, city, other))
        {
            return Say(Purpose.OfferView);
        }
        // Something small, so that the neighbor is alive.
        return canTalk && isWelcome ? Say(Purpose.Visit) with { Topic = Topics.Choose(world, city, other, relation), Tone = Trait.None } : null;

        Journey? Offer(bool isUrgent) => NeedOffers.Choose(world, city, other, relation, isUrgent);
    }

    private static Purpose? Help(World world, int city) =>
        Pantry.FoodDays(world, 0, city) < NeedOffers.HungryCity && world.Now > Day && !NeedOffers.IsFoodComing(world, city) ? Purpose.AskForFood
        : Clock.SeasonOf(world.Now) == Season.Autumn && Pantry.FuelDays(world, city) < NeedOffers.ColdCity && !NeedOffers.IsWoodComing(world, city)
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
