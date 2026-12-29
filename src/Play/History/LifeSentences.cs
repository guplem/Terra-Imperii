using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Play.History;

/// <summary>The sentence above each chart: how it is now, how it changed, and why.</summary>
internal sealed class LifeSentences(World world, Texts texts, Past past)
{
    /// <summary>A smaller change of the days of food is only one meal, in hundredths of a day.</summary>
    private const int SmallChange = 20;
    private const int SmallMood = 2;

    private readonly CityState _state = CityState.Of(world);

    public static int Deaths(CityLog log) => log.DiedOfAge + log.DiedOfHunger + log.DiedOfThirst + log.DiedOfCold + log.DiedInCombat;

    public (string Text, Level Level) People()
    {
        var change = past.Change(now => now.People);
        return (Join(texts["life.people", past.Now.People], Compared("life.more", change, Math.Abs(change))), Level.Good);
    }

    public (string Text, Level Level) Moves()
    {
        (NoticeKind Kind, int Count)[] all =
        [
            (NoticeKind.Birth, past.Change(now => now.Log.Born)), (NoticeKind.FamilyCame, past.Change(now => now.Log.Arrived)),
            (NoticeKind.FamilyLeft, past.Change(now => now.Log.Left)), (NoticeKind.DiedOfAge, past.Change(now => now.Log.DiedOfAge)),
            (NoticeKind.DiedOfHunger, past.Change(now => now.Log.DiedOfHunger)), (NoticeKind.DiedOfThirst, past.Change(now => now.Log.DiedOfThirst)),
            (NoticeKind.DiedOfCold, past.Change(now => now.Log.DiedOfCold)), (NoticeKind.DiedInCombat, past.Change(now => now.Log.DiedInCombat)),
        ];
        var happened = all.Where(item => item.Count > 0).ToArray();
        var level = happened.Any(item => item.Kind >= NoticeKind.DiedOfHunger) ? Level.Bad : happened.Any(item => item.Kind == NoticeKind.FamilyLeft) ? Level.Low : Level.Good;
        return ($"{texts[$"life.since.{past.Before}"]}: {(happened.Length == 0 ? texts["life.no-moves"]
            : string.Join(", ", happened.Select(item => Inside(texts[item is { Kind: NoticeKind.Birth, Count: 1 } ? "life.birth" : $"notice.{item.Kind}", item.Count]))))}", level);
    }

    public (string Text, Level Level) Food()
    {
        var change = past.Change(now => now.FoodDays);
        var text = Join(texts["life.food", CityWords.Days(texts, past.Now.FoodDays)], ComparedDays(change));
        return (WhyFood(change) is { } why ? $"{text}. {texts[$"life.why.{why}"]}" : text, _state.Food);
    }

    public (string Text, Level Level) Stock(Good good)
    {
        int Total(Func<GoodsLog, Amounts> of) => past.Change(now => of(now.Goods)[good]);
        var (got, given) = (Total(log => log.Got), Total(log => log.Given));
        var text = $"{texts["life.stock", texts[$"units.{good}", past.Now.Stock[good]]]}. {texts[$"life.since.{past.Before}"]}: {texts["life.goods", Total(log => log.Made), Total(log => log.Used)]}"
            + (got > 0 ? $", {texts["life.goods.got", got]}" : "") + (given > 0 ? $", {texts["life.goods.given", given]}" : "");
        return good == Good.Wood
            ? ($"{texts["top.fuel", CityWords.Days(texts, past.Now.FuelDays)]}. {text}", _state.Fuel)
            : (text, Level.Good);
    }

    public (string Text, Level Level) Work()
    {
        var places = world.Ours<Building>().Where(item => Sim.Money.Shops.Jobs(world, item.Entity) > 0 && Storage.IsReady(world, item.Entity)).ToArray();
        var open = places.Sum(item => ImportanceWords.OpenJobs(world, item.Entity));
        var text = $"{texts["life.workers", past.Now.Workers]}, {texts["life.free", past.Now.Free]}. {(past.Now.Idle == 0 ? texts["idle.none"] : texts["life.idle", past.Now.Idle])}. {texts[open == 0 ? "life.no-places" : "life.places", open]}";
        return (text, places.Any(item => ImportanceWords.LacksPeople(world, item.Entity)) ? Level.Low : Level.Good);
    }

    public (string Text, Level Level) Mood()
    {
        var change = past.Change(now => now.Mood);
        var text = Join(texts["life.mood", MoodWords.Name(texts, past.Now.Mood)], Compared("life.better", Math.Abs(change) < SmallMood ? 0 : change, Math.Abs(change)));
        if (Math.Abs(change) >= SmallMood && Strongest(change) is { } cause)
        {
            // A good thing hurts only when fewer people have it, such as "Eats bread".
            var points = Points(past.Now, cause) is not 0 and var now ? now : Points(past.First, cause);
            var word = points > 0 != change > 0 ? "fewer" : change > 0 ? "better" : "worse";
            text += $". {texts[$"life.mood.{word}", texts[new MoodReason(cause, 0).Key]]}";
        }
        return (text, _state.Face);
    }

    /// <summary>The days of food, and how many more or fewer. Two numbers that look the same are the same for the player.</summary>
    public ChartHead FoodHead()
    {
        var change = past.Change(now => now.FoodDays);
        var (now, before) = (CityWords.Days(texts, past.Now.FoodDays), CityWords.Days(texts, past.First.FoodDays));
        return new(now, now == before ? 0 : change, CityWords.Days(texts, Math.Max(10, Math.Abs(change))), _state.Food);
    }

    /// <summary>The mood is a word and no number, so its change has no number either.</summary>
    public ChartHead MoodHead()
    {
        var change = past.Change(now => now.Mood);
        return new(MoodWords.Name(texts, past.Now.Mood), Math.Abs(change) < SmallMood ? 0 : change, "", _state.Face);
    }

    /// <summary>The points that a cause gives to the mood of the city, in tenths.</summary>
    public static int Points(Sample sample, MoodCause cause) =>
        sample.People == 0 ? 0 : (sample.Reasons.Items.FirstOrDefault(reason => reason.Cause == cause)?.Value ?? 0) * 10 / sample.People;

    // The cause that pulled the mood the most in the direction of the change.
    private MoodCause? Strongest(int change)
    {
        var causes = Enum.GetValues<MoodCause>()
            .Select(cause => (Cause: cause, Change: (Points(past.Now, cause) - Points(past.First, cause)) * Math.Sign(change))).MaxBy(item => item.Change);
        return causes.Change > 0 ? causes.Cause : null;
    }

    private string? WhyFood(int change)
    {
        if (change >= SmallChange)
        {
            return IsMost(goods => goods.Got) ? "got" : IsPeople() ? "fewer-people" : "more-food";
        }
        if (change > -SmallChange && _state.Food == Level.Good)
        {
            return null;
        }
        var farms = world.Ours<Building>().Where(item => item.Component.Role == Role.Farm && Storage.IsReady(world, item.Entity)).ToArray();
        return farms.Length == 0 ? "no-farm"
            : farms.All(item => HireSystem.Workers(world, item.Entity).Count == 0) && farms.Any(item => Supply.HasFieldWork(world, item.Entity)) ? "no-farmers"
            : IsMost(goods => goods.Given) ? "given"
            : change <= -SmallChange && IsPeople() ? "more-people"
            : Clock.IsWinter(world.Now) && past.Before == $"{LifeTime.Day}" ? "winter"

            // Between two harvests the stock always becomes smaller, also in a healthy city. It needs no new farm.
            : _state.Food == Level.Good && past.Before != $"{LifeTime.Year}" ? "harvest"
            : change > -SmallChange ? "little"
            : "eats-more";

        // With the same food for another number of people, at least a half of the change would be there too.
        bool IsPeople() => past.Now.People > 0
            && (long)past.First.FoodDays * (past.First.People - past.Now.People) / past.Now.People * Math.Sign(change) * 2 >= Math.Abs(change);

        // The neighbor explains at least a half of the change.
        bool IsMost(Func<GoodsLog, Amounts> of) =>
            Needs.FoodIn(of(past.Now.Goods)) - Needs.FoodIn(of(past.First.Goods)) is > 0 and var moved && moved * 2 >= Math.Abs((long)change) * past.Now.People * Needs.FoodPerDay / 100;
    }

    private string ComparedDays(int change)
    {
        // Two numbers that look the same are the same for the player.
        var (now, before) = (CityWords.Days(texts, past.Now.FoodDays), CityWords.Days(texts, past.First.FoodDays));
        return Compared("life.longer", now == before ? 0 : change, CityWords.Days(texts, Math.Max(10, Math.Abs(change))));
    }

    // Such as "2 more than yesterday". There is nothing to say in the first moment of a city.
    private string Compared(string key, int change, object amount) => past.Samples.Count < 2 ? ""
        : change == 0 ? texts["life.same", texts[$"life.as.{past.Before}"]]
        : texts[change > 0 ? key : $"{key}.not", amount, texts[$"life.than.{past.Before}"]];

    // A notice begins with a large letter, but here it stands after a colon.
    private static string Inside(string notice) => $"{char.ToLowerInvariant(notice[0])}{notice[1..]}";

    private static string Join(string text, string rest) => rest.Length == 0 ? text : $"{text}, {rest}";
}
