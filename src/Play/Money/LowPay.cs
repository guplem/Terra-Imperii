using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Money;
using Terra.Sim.Work;

namespace Terra.Play.Money;

/// <summary>Why somebody earns little.</summary>
public enum LowPayCause : byte
{
    /// <summary>The chest is nearly empty, so all get less.</summary>
    Chest,

    /// <summary>The number of the player is low.</summary>
    Number,

    /// <summary>Most of the trees are far from the camp.</summary>
    Forest,

    /// <summary>The place is far from the homes.</summary>
    Way,

    /// <summary>All else: little to do, a slow or ill worker, or a tool that is missing.</summary>
    Idle,
}

/// <summary>
/// Finds who earned little on the last whole day, and says why. It names a cause with a way out, and it is quiet
/// when a family with little work has enough for its food.
/// </summary>
public static class LowPay
{
    /// <summary>In coins: three fifths of a usual day.</summary>
    private const int Little = CoinRules.DayPay * 3 / 5;

    /// <summary>A number below this part of the usual one is low, in percent.</summary>
    private const int LowNumber = 80;

    /// <summary>The way takes more than this part of the day, in percent.</summary>
    private const int LongWay = 20;

    /// <summary>The cause, or null when the person earns enough or is no worker.</summary>
    public static LowPayCause? Of(World world, Entity person, WoodAnswers wood)
    {
        // The first days are short, and they would say something false.
        if (CoinRules.Of(world) is not { PaySince: >= 0 } chest || world.Now - chest.PaySince < 2 * Calendar.TicksPerDay
            || !world.TryGet<Citizen>(person, out var citizen) || !Body.IsAdult(citizen, world.Now) || Ownership.Of(world, person) != Ownership.FirstCity
            || !world.TryGet<Job>(person, out var job) || !world.Has<Building>(new(job.Workplace))
            || Income.Yesterday(world, person) >= (long)Little * CoinRules.Hundred)
        {
            return null;
        }
        return chest.Percent < LowNumber ? LowPayCause.Chest
            : OfPlace(world, person, new(job.Workplace), wood) ?? (Purses.Of(world, person) is { EarnsTooLittle: true } ? LowPayCause.Idle : null);
    }

    /// <summary>All people who earn little, with the cause.</summary>
    public static IReadOnlyList<(Entity Person, LowPayCause Cause)> All(World world, WoodAnswers wood) =>
        [.. world.Ours<Job>().Select(item => (item.Entity, Of(world, item.Entity, wood))).Where(item => item.Item2 is not null).Select(item => (item.Entity, item.Item2!.Value))];

    /// <summary>Few words, such as "Earns little".</summary>
    public static string Brief(Texts texts) => texts["low-pay"];

    /// <summary>The whole sentence with the way out, such as "Marco earns little: the forest is far. ...".</summary>
    public static string Say(Texts texts, string name, LowPayCause cause) => $"{texts["low-pay.who", name, texts[$"low-pay.{cause}"]]} {texts[$"low-pay.{cause}.help"]}";

    /// <summary>One line for each cause, the most common one first, such as "3 people: home and work are far apart. ...".</summary>
    public static string Causes(Texts texts, IEnumerable<LowPayCause> causes) => string.Join('\n', causes.CountBy(cause => cause)
        .OrderByDescending(item => item.Value).ThenBy(item => item.Key)
        .Select(item => $"{texts["low-pay.cause", item.Value, texts[$"low-pay.{item.Key}"]]} {texts[$"low-pay.{item.Key}.help"]}"));

    private static LowPayCause? OfPlace(World world, Entity person, Entity place, WoodAnswers wood)
    {
        var building = world.Get<Building>(place);
        var rate = PayRules.Of(world, place, Ownership.FirstCity);
        var kind = PayRules.KindOf(world, place);
        var usual = kind.UsualFor(rate.Way);
        if (Shops.Sells(world, place) && Shops.SellerOf(world, place) == person)
        {
            // Who sells gets pay for the day, and not the number of the place.
            return null;
        }

        // A farmer earns little on many days of a good year. Who earned nothing did not work there, so the way is no reason.
        var hasWay = Income.Yesterday(world, person) > 0 && (kind.ForSeed == 0 || Purses.Of(world, person) is { EarnsTooLittle: true });
        return (rate.Coins + rate.Bring) * 100 < (usual.Coins + usual.Bring) * LowNumber ? LowPayCause.Number
            : rate.Way == PayWay.Day || !hasWay ? null
            : building.Role == Role.Wood && !Crews.IsSite(world, place) && wood.Of(world, building, place) is { IsGood: false } near && near.Close * 2 < near.Logs ? LowPayCause.Forest
            : PayRules.WayPart(world, person, place) > LongWay ? LowPayCause.Way : null;
    }
}
