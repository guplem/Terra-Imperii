using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Diplomacy;

/// <summary>What the answers of the player change in the mind of the neighbor, and in the world.</summary>
internal static class Outcomes
{
    /// <summary>After a no, the city waits this long before it offers something again.</summary>
    internal const int OfferPause = 3 * Calendar.TicksPerDay;

    /// <summary>After a question for help, the city waits this long before the next one.</summary>
    internal const int HelpPause = 4 * Calendar.TicksPerDay;
    private const int MostMissed = 3;

    /// <summary>What a load of a deal adds to the patience of a city. A deal of ten loads is worth as much as a trade of a year was.</summary>
    private const int PointsForLoad = 2;

    /// <summary>The host answers. The messenger knows it at once, and the own city hears it later.</summary>
    public static Refusal Answer(World world, int host, Entity messenger, Choice choice)
    {
        if (!world.TryGet<Journey>(messenger, out var journey) || journey.Host != host)
        {
            return Refusal.Gone;
        }
        if (journey.Stage != Stage.Wait || journey.Answer != Choice.None)
        {
            return Refusal.NotReady;
        }
        if (!journey.Choices.Contains(choice))
        {
            return Refusal.WrongPlace;
        }
        if (Journey.TakesGoods(choice) && JourneySteps.InStores(world, host, journey.Gets.Good) < journey.Price.Amount)
        {
            return Refusal.NothingThere;
        }
        if (choice == Choice.Accept && world.TryGet<Deal>(new(journey.Subject), out var deal) && DealTalks.Check(world, host, deal.From, deal.Gets) is not Refusal.None and var refusal)
        {
            return refusal;
        }
        // Our own people must fetch what they give, and only a square has such people.
        if (choice == Choice.Accept && world.TryGet<Deal>(new(journey.Subject), out var offer) && Squares.IsMissing(world, host, offer))
        {
            return Refusal.NeedsSquare;
        }
        if (choice == Choice.TakeAway && world.TryGet<Grievance>(new(journey.Subject), out var wrong) && Grievances.BuildingOf(world, wrong) is { } building)
        {
            Demolishing.Clear(world, building);
        }
        if (choice == Choice.TakeAway && journey.Purpose == Purpose.AskToShare && world.Has<Building>(new(journey.Subject)))
        {
            Demolishing.Clear(world, new(journey.Subject));
        }
        world.Set(messenger, journey with { Answer = choice });
        return Refusal.None;
    }

    /// <summary>The goods are in the store of the host.</summary>
    public static void Delivered(World world, int from, Journey journey, Entity person = default)
    {
        if (journey.Purpose is Purpose.Teach or Purpose.Settle)
        {
            Movers.Arrive(world, person, journey);
            return;
        }
        if (journey.Purpose != Purpose.BringGift)
        {
            return;
        }
        if (journey.Host == Ownership.FirstCity)
        {
            News.Report(world, NoticeKind.GiftCame, Severity.Info, Ownership.Middle(world, journey.Host), person.Id, journey.Gives.Amount, neighbor: from);
        }
        else
        {
            Present(world, journey.Host, from, journey.Gives);
        }
        Promises.Carried(world, new(journey.Subject), journey.Gives.Amount);
    }

    // A present brings trust, and pays for the wrongs on the land.
    private static void Present(World world, int city, int from, Load goods)
    {
        Relations.Thank(world, city, from, goods);
        Amends.Give(world, city, from, goods);
    }

    /// <summary>
    /// The first person of a city is at the door with a present or an offer. That is the greeting, so nobody comes back only to say
    /// hello, and who begins has a good start.
    /// </summary>
    public static void Met(World world, int from, Journey journey)
    {
        var city = journey.Host;
        if (city == Ownership.FirstCity || journey.Purpose is not (Purpose.BringGift or Purpose.Propose) || Relations.Of(world, city, from) is not { LastMessage: < 0, Stance: Stance.Open })
        {
            return;
        }
        Relations.Change(world, city, from, relation => relation with { LastMessage = world.Now });
        Relations.Remember(world, city, from, RelationPart.Trust, RelationCause.Welcome, Character.Of(world, city).Good(8));
    }

    /// <summary>The messenger or the carrier is home and tells what happened.</summary>
    public static void Home(World world, int city, Entity person, Journey journey)
    {
        if (journey.Purpose == Purpose.Propose)
        {
            DealTalks.Home(world, person, journey);
        }
        if (journey.Purpose == Purpose.Fetch && world.Get<Hands>(person).Holds(journey.Gets.Good) is > 0 and var units && world.Has<Promise>(new(journey.Subject)))
        {
            Exchanged(world, city, journey.Host);
            Promises.Carried(world, new(journey.Subject), units);
        }
        StoreNews.Tell(world, person);
        if (city == Ownership.FirstCity)
        {
            return; // The player already knows, and decides what to feel.
        }
        Incidents.Tell(world, person);
        if (journey.Purpose == Purpose.Look)
        {
            return; // The own eyes saw it, and nobody spoke.
        }
        if (journey is { Answer: Choice.None, Until: 0, Choices.Count: > 0 })
        {
            return; // Nobody there saw the messenger, so nobody was silent.
        }
        var host = journey.Host;
        var character = Character.Of(world, city);
        void Trust(RelationCause cause, int points) =>
            Relations.Remember(world, city, host, RelationPart.Trust, cause, points > 0 ? character.Good(points) : character.Bad(-points));

        if (journey.Choices.Count > 0 && journey.Answer != Choice.None)
        {
            Relations.Change(world, city, host, relation => relation with { Talks = relation.Talks + 1, Ignored = 0 });
        }
        // The time was short, and nobody blames us for it. Next time they only wait longer.
        else if (journey.Choices.Count > 0 && !Journey.IsWarning(journey.Purpose))
        {
            Relations.Change(world, city, host, relation => relation with { Ignored = relation.Ignored + 1 });
        }
        // Silence after a warning is a no.
        else if (journey.Choices.Count > 0)
        {
            Relations.Remember(world, city, host, RelationPart.Trust, RelationCause.IgnoredMessenger, -2, 8);
        }
        switch (journey.Purpose, journey.Answer)
        {
            case (Purpose.Greet, Choice.Welcome):
                Trust(RelationCause.Welcome, 8);
                break;
            case (Purpose.Greet, Choice.SendAway):
                Trust(RelationCause.SentAway, -8);
                break;
            case (Purpose.Visit, Choice.Welcome):
                Relations.Remember(world, city, host, RelationPart.Trust, RelationCause.Visits, character.Good(4), 25);
                break;
            case (Purpose.Visit, Choice.SendAway):
                Trust(RelationCause.SentAway, -8);
                break;
            case (Purpose.AskForFood or Purpose.AskForWood, Choice.GiveGift) when world.Get<Hands>(person).Amount > 0:
                Relations.Change(world, city, host, relation => relation with { NextAsk = world.Now + HelpPause });
                Owe(world, city, journey, 0);
                Trust(RelationCause.Helped, 20);
                break;
            case (Purpose.AskForFood or Purpose.AskForWood, Choice.Refuse):
                Relations.Change(world, city, host, relation => relation with { NextAsk = world.Now + HelpPause });
                // The messenger saw the store. Nobody can give what is not there.
                if (Outlook.Stores(world, city, host)?.Held[journey.Gets.Good] >= 2 * journey.Price.Amount)
                {
                    Trust(RelationCause.RefusedHelp, -10);
                }
                break;
            case (Purpose.AskToDig or Purpose.AskToShare, _):
                var hasGoods = world.Get<Hands>(person).Amount > 0;
                if (journey.Answer == Choice.GiveGift && hasGoods)
                {
                    Owe(world, city, journey, 0);
                }
                DigTalks.Home(world, city, journey, hasGoods, Trust);
                break;
            case var (purpose, _) when Journey.IsAboutLand(purpose):
                Land(world, city, person, journey, Trust);
                break;
            case (Purpose.Propose, _) when NeedOffers.IsNeed(journey):
                Rest(world, city, journey, Choice.Accept);
                break;
            case (Purpose.OfferView, _):
                View(world, city, person, journey);
                break;
            case (Purpose.OfferPeace, Choice.Accept):
                Relations.Change(world, city, host, relation => relation with { Stance = Stance.Open, Since = world.Now, NextOffer = 0 });
                break;
            case (Purpose.OfferPeace, Choice.Refuse):
                Trust(RelationCause.RefusedPeace, -5);
                break;
            case (Purpose.Trade, _):
                Exchange(world, city, journey, Trust);
                break;
        }
    }

    /// <summary>The city sends no goods any more. Its people come back only with words.</summary>
    public static void Close(World world, int city, int host)
    {
        DealRules.DropAll(world, city, host);
        foreach (var (entity, agreement) in world.All<Agreement>())
        {
            // Its carriers stay at home. But the city still pays what it owes.
            if (agreement.IsBetween(city, host) && agreement.Carrier == city)
            {
                world.Destroy(entity);
            }
        }
        SharedViews.EndAll(world, city, host);
        Relations.Change(world, city, host, relation => relation with { Stance = Stance.Closed, Since = world.Now });
        News.Report(world, NoticeKind.DoorsClosed, Severity.Warning, Ownership.Middle(world, city), city: host, neighbor: city);
    }

    private static void Land(World world, int city, Entity person, Journey journey, Action<RelationCause, int> trust)
    {
        var entity = new Entity(journey.Subject);
        if (journey.Answer == Choice.Accept)
        {
            Outlook.HearWhatIsGone(world, city, journey.Host); // The messenger was there and saw the free land.
        }
        if (!world.TryGet<Grievance>(entity, out var wrong) || Grievances.IsSolved(world, journey, true))
        {
            return; // The building is already gone, so no answer matters.
        }
        var isWarning = Journey.IsWarning(journey.Purpose);
        var excuses = Relations.Of(world, city, journey.Host).Excuses + 1;
        var (talks, points) = journey.Answer switch
        {
            Choice.TakeAway => (Talks.Promised, wrong.Points),
            Choice.Pay when world.Get<Hands>(person).Amount > 0 => (Talks.Settled, Math.Max(1, wrong.Points / 4)),
            Choice.Apologize when excuses == 1 => (Talks.Apologized, wrong.Points * 2 / 3),
            Choice.Apologize when excuses == 2 => (Talks.Apologized, wrong.Points * 5 / 6),
            _ => (isWarning ? Talks.Failed : Talks.Refused, wrong.Points),
        };
        world.Set(entity, wrong with { Talks = talks, Points = points, Since = world.Now, Asked = wrong.Asked + 1 });
        switch (journey.Answer)
        {
            case Choice.Pay when talks == Talks.Settled:
                Owe(world, city, journey, entity.Id);
                Relations.Reconcile(world, city, journey.Host);
                trust(RelationCause.Paid, 10);
                break;
            case Choice.Apologize:
                Relations.Change(world, city, journey.Host, relation => relation with { Excuses = excuses });
                // The first excuse helps a little, the second one is only words, and the third one is an insult.
                trust(
                    excuses == 1 ? RelationCause.Apology : excuses == 2 ? RelationCause.EmptyApology : RelationCause.Insult,
                    excuses == 1 ? 4 : excuses == 2 ? -3 : -12);
                break;
            case Choice.Refuse:
                trust(RelationCause.RefusedToTalk, -8);
                Relations.Remember(world, city, journey.Host, RelationPart.Fear, RelationCause.Defiance, 4, 20);
                break;
        }
        if (talks == Talks.Failed && Relations.Of(world, city, journey.Host).Stance == Stance.Open)
        {
            Close(world, city, journey.Host);
        }
        if (talks == Talks.Failed && Journey.IsThreat(journey.Purpose))
        {
            Raids.Plan(world, city, journey.Host, entity.Id);
        }
    }

    // The messenger has only two hands. Carriers come for the rest.
    private static void Owe(World world, int city, Journey journey, int reason)
    {
        if (journey.Loads > 1)
        {
            world.Set(world.Create(), new Agreement(
                city, journey.Host, Load.None, journey.Gets, journey.Loads - 1, world.Now, Promises.Deadline(world.Now), reason));
        }
    }

    private static void View(World world, int city, Entity person, Journey journey)
    {
        if (journey.Answer == Choice.Pay && world.Get<Hands>(person).Amount > 0)
        {
            // The doors can close while the messenger walks home. Then the goods are a present, because nobody pays for nothing.
            if (Relations.Of(world, city, journey.Host).Stance == Stance.Closed)
            {
                Present(world, city, journey.Host, journey.Gets);
            }
            else
            {
                SharedViews.Begin(world, city, journey.Host);
            }
        }
        Rest(world, city, journey, Choice.Pay);
    }

    // After an offer, the city waits for some time before the next one.
    private static void Rest(World world, int city, Journey journey, Choice yes) =>
        Relations.Change(world, city, journey.Host, relation =>
        {
            // Nobody walks each day to a city that does not answer.
            var unanswered = journey.Answer == Choice.None ? relation.Unanswered + 1 : 0;
            var pause = journey.Answer == yes ? NeedOffers.Pause : OfferPause << Math.Clamp(unanswered - 1, 0, 3);
            return relation with { NextOffer = world.Now + pause, Unanswered = unanswered };
        });

    // A carrier is home. One load less is missing, or the goods were not there.
    private static void Exchange(World world, int city, Journey journey, Action<RelationCause, int> trust)
    {
        var entity = new Entity(journey.Subject);
        if (!world.TryGet<Agreement>(entity, out var debt))
        {
            return; // It ended while the carrier was on the way.
        }
        if (journey.Answer == Choice.Accept)
        {
            if (debt.Owed <= 1)
            {
                world.Destroy(entity);
            }
            else
            {
                // While the goods come, nobody counts the days.
                world.Set(entity, debt with { Owed = debt.Owed - 1, Missed = 0, Until = Math.Max(debt.Until, Promises.Deadline(world.Now)) });
            }
            return;
        }
        if (debt.Pause == Pause.WeNeedOurs && !Vision.Of(world).IsAbsolute)
        {
            return; // The carrier went only to see if there are goods again.
        }
        var missed = debt.Missed + 1;
        if (missed < MostMissed * debt.Carriers)
        {
            world.Set(entity, debt with { Missed = missed });
            News.Report(world, NoticeKind.TradeMissed, Severity.Warning, Ownership.Middle(world, journey.Host), city: journey.Host, neighbor: city);
            return;
        }
        world.Destroy(entity);
        // Half a payment settles nothing.
        if (world.TryGet<Grievance>(new(debt.Reason), out var wrong))
        {
            world.Set(new(debt.Reason), wrong with { Talks = Talks.Refused, Since = world.Now });
            trust(RelationCause.BrokenPromise, -10);
        }
    }

    // The load of a deal is there. The people of both cities talk, and each city wants to keep such a neighbor.
    private static void Exchanged(World world, int city, int host)
    {
        foreach (var (one, other) in ((int, int)[])[(city, host), (host, city)])
        {
            // The player decides alone what to feel.
            if (one != Ownership.FirstCity)
            {
                Relations.Remember(world, one, other, RelationPart.Trade, RelationCause.Exchanges, PointsForLoad);
            }
        }
    }
}
