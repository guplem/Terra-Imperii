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

    /// <summary>A messenger who starts later comes home at night.</summary>
    internal const int LastStart = Day * 3 / 10;

    private const int Close = 60;

    /// <summary>An agreement without a trip for this time ends.</summary>
    private const int Idle = 4 * Day;

    private readonly LandWatch _land = new();

    public void Tick(World world)
    {
        SharedViews.EndOld(world);
        foreach (var (entity, _) in world.All<City>())
        {
            var city = entity.Id;
            if ((world.Now + (city * 13L)) % Interval != 0 || !Ownership.HasPeople(world, city))
            {
                continue;
            }
            Replies.Give(world, city);
            DropLostDeals(world, city);

            foreach (var other in Rhythm.Listeners(world, city))
            {
                Think(world, city, other);
            }
        }
    }

    // An offer whose messenger never came home, and each deal with a neighbor that nobody lives in any more.
    private static void DropLostDeals(World world, int city)
    {
        foreach (var (entity, offer) in world.All<Agreement>())
        {
            var other = offer.Carrier == city ? offer.Partner : offer.Carrier;
            if ((!offer.IsAgreed && offer.Carrier == city && world.All<Journey>().All(item => item.Component.Subject != entity.Id))
                || (offer.IsBetween(city, other) && other != Ownership.FirstCity && !Ownership.HasPeople(world, other)))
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
        var isFirst = Relations.Of(world, city, other).LastMessage < 0;
        // Nobody travels in the snow, or far in the evening. The first messenger is in no hurry and takes the time.
        if (Clock.IsWinter(world.Now) || (Clock.TimeOfDay(world.Now) > LastStart && !isFirst))
        {
            foreach (var (entity, agreement) in world.All<Agreement>())
            {
                if (Clock.IsWinter(world.Now) && agreement is { IsAgreed: true, Pause: not Pause.Winter } && agreement.Carrier == city)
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
        SendCarriers(world, city, other);
        // Soldiers are the answer now, and nobody talks.
        if (Raids.Of(world, city, other) != null)
        {
            return;
        }
        var isOnTheWay = Ownership.All<Journey>(world, city).Any(item => item.Component.Choices.Count > 0);
        var relation = Relations.Of(world, city, other);
        if (!isOnTheWay && (relation.LastMessage < 0 || world.Now - relation.LastMessage >= Day / 2)
            && Messages.Next(world, city, other, relation, _land.Borders) is { } journey && Envoys.Send(world, city, journey))
        {
            for (var i = 1; i < Messages.Helpers && journey.Purpose == Purpose.BringGift; i++)
            {
                Envoys.Send(world, city, journey);
            }
            if (journey.Purpose == Purpose.Propose)
            {
                Proposals.Remember(world, city, other);
            }
            Relations.Change(world, city, other, known => known with
            {
                LastMessage = world.Now,
                Topic = journey.Topic != Topic.None ? journey.Topic : known.Topic,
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
        var agreements = world.All<Agreement>().Count(item => item.Component is { IsAgreed: true, Owed: 0 } && item.Component.IsBetween(city, other));
        RelationReason[] facts =
        [
            new(RelationPart.Fear, RelationCause.Larger, 10 * Math.Clamp(((theirs * 100 / own) - 100) / 3, 0, 50)),
            new(RelationPart.Fear, RelationCause.BuildsClose, 10 * Math.Min(24, near * 3)),
            new(RelationPart.Trade, RelationCause.Agreements, 150 * agreements),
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
        foreach (var (entity, agreement) in world.All<Agreement>())
        {
            if (!agreement.IsAgreed || agreement.Carrier != city || agreement.Partner != other || agreement.Next > world.Now)
            {
                continue;
            }
            var (party, pause) = Market.Party(world, agreement);
            var sent = 0;
            while (sent < party
                && Envoys.Send(world, city, new(other, Purpose.Trade, entity.Id, Stage.Load, world.Now, agreement.Brings, agreement.Takes)))
            {
                sent++;
            }
            if (sent > 0)
            {
                world.Set(entity, agreement with { Next = world.Now + Day - LastStart, Carriers = sent, Pause = Pause.None });
            }
            // Hungry people need another trade now.
            else if (world.Now - agreement.Next > Idle || (Market.IsFood(agreement.Takes.Good) && Outlook.IsHungry(world, city, other)))
            {
                // They have nothing more to bring. It is nobody's fault.
                world.Destroy(entity);
                News.Report(world, NoticeKind.TradeStopped, Severity.Info, Ownership.Middle(world, city), city: other, neighbor: city);
            }
            else
            {
                pause = party > 0 ? Pause.NobodyCanGo : pause;
                if (pause != agreement.Pause)
                {
                    world.Set(entity, agreement with { Pause = pause });
                    News.Report(world, NoticeKind.TradeWaits, Severity.Info, Ownership.Middle(world, city), city: other, neighbor: city);
                }
                // The other city can have goods again, and only somebody who goes there knows it.
                if (pause == Pause.WeNeedOurs && Market.IsOld(world, city, other) && world.All<Journey>().All(item => item.Component.Subject != entity.Id))
                {
                    Envoys.Send(world, city, new(other, Purpose.Trade, entity.Id, Stage.Load, world.Now, agreement.Brings, agreement.Takes));
                }
            }
        }
    }
}
