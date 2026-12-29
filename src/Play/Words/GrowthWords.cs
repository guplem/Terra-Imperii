using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Knowledge;
using Terra.Play.Panels;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>One condition of the growth, done or missing.</summary>
/// <param name="Part">Which one.</param>
/// <param name="IsMet">The city has it.</param>
/// <param name="Text">The condition with its numbers. A missing one also says how to repair it.</param>
/// <param name="Help">What a click on it does, as with a notice. A done one has nothing to repair, and a couple that rests has not either.</param>
/// <param name="People">The people who show the problem, for a click. It is empty when a place or a building helps.</param>
public sealed record GrowthLine(GrowthPart Part, bool IsMet, string Text, Notice? Help, IReadOnlyList<int> People)
{
    /// <summary>What the city has and what it needs. A mood has no number.</summary>
    public MeterState Meter { get; init; } = new(0, 1);
}

/// <summary>Why the city grows or stands still. The conditions come from the rules, so both always agree.</summary>
public static class GrowthWords
{
    /// <summary>The four conditions of a new family.</summary>
    public static IReadOnlyList<GrowthLine> Families(World world, Texts texts) => [.. Growth.Families(world).Select(need => Line(world, texts, need, "family"))];

    /// <summary>The conditions of a birth.</summary>
    public static IReadOnlyList<GrowthLine> Births(World world, Texts texts) => [.. Growth.Births(world).Select(need => Line(world, texts, need, "birth"))];

    /// <summary>How many adults and children live here.</summary>
    public static string Inhabitants(Texts texts, int adults, int children) =>
        texts["top.beds.help", texts["many.grown", adults], texts["many.Child", children]];

    /// <summary>What comes next, when it is none of the four conditions. It is null while the player can repair one of them.</summary>
    public static string? Outlook(World world, Texts texts, IReadOnlyList<GrowthLine> families) =>
        Relations.IsShunned(world, Ownership.FirstCity) ? texts["growth.doors", RelationWords.ClosedTo(world, texts)]
        : Clock.IsWinter(world.Now) ? texts["growth.winter"]
        : families.All(line => line.IsMet) ? texts["growth.soon"]
        : null;

    /// <summary>No new family can come, so no text may say that all is well.</summary>
    public static bool StandsStill(World world) =>
        Relations.IsShunned(world, Ownership.FirstCity) || Growth.Families(world).Any(need => !need.IsMet);

    /// <summary>Families can come and a child can be born, so a page may say that all is well.</summary>
    public static bool IsWell(World world) =>
        !Clock.IsWinter(world.Now) && !StandsStill(world) && Growth.Births(world).All(need => need.IsMet);

    /// <summary>The traveller who stands at the store now, or null.</summary>
    public static int? Speaker(World world) =>
        world.All<Traveller>().Where(item => item.Component.Speaks(world)).Select(item => (int?)item.Entity.Id).FirstOrDefault();

    /// <summary>The words of a traveller.</summary>
    public static string Says(World world, Texts texts, int person) => texts[$"traveller.{world.Get<Traveller>(new(person)).Reason}"];

    /// <summary>
    /// The panel of a traveller. Only at the store the person says the reason, with its repair below. On the way there
    /// nobody knows it yet, and after that the city can have repaired it: then the panel says what the person does.
    /// </summary>
    public static (string Words, string Help) Passer(World world, Texts texts, int person)
    {
        var traveller = world.Get<Traveller>(new(person));
        return traveller.Speaks(world)
            ? (MessengerWords.Quote(Says(world, texts, person)), Families(world, texts).First(line => line.Part == traveller.Reason).Text)
            : (PersonWords.Doing(world, texts, person), "");
    }

    private static GrowthLine Line(World world, Texts texts, GrowthNeed need, string who)
    {
        return Said(world, texts, need, who) with
        {
            Meter = need.Part switch
            {
                GrowthPart.Mood => new(need.IsMet ? 1 : 0, 1, IsShort: !need.IsMet, Words: ""),
                GrowthPart.Food => Counted(CityWords.Days(texts, need.Now), CityWords.Days(texts, need.Wanted)),
                _ => Counted($"{Math.Max(0, need.Now)}", $"{need.Wanted}"),
            },
        };

        // Who has enough needs no limit any more: "34 of 1 couples" would only confuse.
        MeterState Counted(string now, string wanted) => new(Math.Max(0, need.Now), need.Wanted, IsShort: !need.IsMet, Words: need.IsMet ? now : $"{now}/{wanted}");
    }

    private static GrowthLine Said(World world, Texts texts, GrowthNeed need, string who)
    {
        var isFood = need.Part == GrowthPart.Food;
        var (now, wanted) = isFood ? (CityWords.Days(texts, need.Now), CityWords.Days(texts, need.Wanted)) : ($"{Math.Max(0, need.Now)}", $"{need.Wanted}");
        var key = $"growth.{who}.{need.Part}";
        if (need.IsMet)
        {
            return new(need.Part, true, texts[$"{key}.done", now, wanted], null, []);
        }
        if (need is { Part: GrowthPart.Couple, Person: not 0 })
        {
            // Every young couple had a child in this year. That is good news, and only time helps.
            return new(need.Part, false, texts[$"{key}.rests"], null, []);
        }
        // A person who suffers shows more than a place: the panel has the reasons.
        var (advice, build, target, people) = Repair(world, texts, need, who == "birth");
        if (build is { } type && !Culture.PeopleOf(world).Builds(type))
        {
            // These people never make it. The advice would send the player to look for nothing.
            (advice, build) = ("", null);
        }
        else if (build is { } wish && KnowledgeRules.Lacks(world, wish) is { } lack)
        {
            // A click then opens the page of the knowledge at this piece.
            advice = $"{advice}. {texts["growth.advice.learn", KnowledgeWords.Name(texts, lack.Piece)]}";
        }
        var text = $"{texts[key, now, wanted]}{(advice.Length > 0 ? $". {advice}" : "")}";
        return new(need.Part, false, text, new(text, target, build, Severity.Warning, Key: key), people);
    }

    private static (string Advice, BuildingType? Build, int Target, IReadOnlyList<int> People) Repair(World world, Texts texts, GrowthNeed need, bool isBirth)
    {
        var people = Culture.PeopleOf(world);
        switch (need.Part)
        {
            case GrowthPart.Couple:
                return (texts["growth.advice.Couple"], null, 0, []);
            case GrowthPart.Food:
                return Food(world, texts);
            case GrowthPart.Wood:
                return Wood(world, texts);
            case GrowthPart.Mood:
                return Mood(world, texts, isBirth ? need.Person : 0);
            default:
                if (SiteOf(world, Role.Home) is { } site)
                {
                    return (texts["growth.advice.home-site"], null, site, []);
                }
                // A family that fills a hut alone needs a larger home, and not one more hut.
                var isLarge = isBirth && world.TryGet<Resident>(new(need.Person), out var home) && IsAlone(world, need.Person, home.Home);
                return isLarge ? Larger(world, world.Get<Building>(new(world.Get<Resident>(new(need.Person)).Home))) is { } larger
                        ? (texts[$"growth.advice.large-home.{larger}"], larger, need.Person, []) : ("", null, need.Person, [])
                    : (texts["notice.help.Hut"], people.First(Role.Home), need.Person, []);
        }
    }

    // The simplest home with more beds. One that the city can build now comes before one that it must learn.
    private static BuildingType? Larger(World world, Building home)
    {
        var people = Culture.PeopleOf(world);
        return people.All(Role.Home).Where(type => people.Of(type).Home!.Beds > home.Kind.Home!.Beds && StageRules.IsOpen(world, type))
            .OrderBy(type => KnowledgeRules.Check(world, type, Ownership.FirstCity) == Refusal.NotKnown).Select(type => (BuildingType?)type).FirstOrDefault();
    }

    private static bool IsAlone(World world, int person, int home) =>
        FamilyUnits.All(world, Ownership.FirstCity).First(unit => unit.Any(member => member.Id == person)).Count
            >= world.Ours<Resident>().Count(item => item.Component.Home == home);

    private static (string, BuildingType?, int, IReadOnlyList<int>) Wood(World world, Texts texts) =>
        RuleNotices.Find(world, NoticeKind.NoTrees) is { Severity: Severity.Warning } empty
            ? (texts["growth.advice.trees"], Culture.PeopleOf(world).First(Role.Wood), empty.Place, [])
            : Workplace(world, texts, Culture.PeopleOf(world).First(Role.Wood));

    // The strongest bad reason of everybody, or of one couple, and what helps against it.
    private static (string, BuildingType?, int, IReadOnlyList<int>) Mood(World world, Texts texts, int mother)
    {
        var couple = mother == 0 ? [] : new[] { mother, Family.Of(world, new(mother)).Partner };
        var asked = HistorySystem.Moods(world).Where(item => mother == 0 || couple.Contains(item.Entity.Id)).ToArray();
        var worst = asked.SelectMany(item => item.Component.Reasons.Items.Where(reason => reason.Value < 0).Select(reason => (item.Entity.Id, Reason: reason)))
            .GroupBy(item => item.Reason.Cause).MinBy(group => group.Sum(item => item.Reason.Value));
        if (worst is null)
        {
            return ("", null, mother, []);
        }
        var (advice, build, target, _) = Comfort(world, texts, worst.Key);
        var words = texts["growth.advice.Mood", texts[$"growth.hurts.{worst.Key}"], advice];

        // The people show the problem only when no place shows the repair.
        return build is null && target == 0 ? (words, null, 0, [.. worst.Select(item => item.Id)]) : (words, build, target, []);
    }

    // Homes are far from water, and no well near one of them would find some.
    private static bool HasDryHomes(World world)
    {
        var far = world.Ours<Household>().Where(item => item.Component.WaterMetres > MoodSystem.NearWater).ToArray();
        return far.Length > 0 && !far.Any(item => GroundWater.IsAround(world, world.Get<Building>(item.Entity).Middle, RuleNotices.WellReach));
    }

    private static (string, BuildingType?, int, IReadOnlyList<int>) Comfort(World world, Texts texts, MoodCause cause)
    {
        var people = Culture.PeopleOf(world);
        bool Has(GrowthPart part) => Growth.Families(world).First(need => need.Part == part).IsMet;
        switch (cause)
        {
            case MoodCause.Hungry when Has(GrowthPart.Food):
            case MoodCause.Cold when Has(GrowthPart.Wood):
                return (texts["growth.advice.Mood.carry"], null, 0, []);
            case MoodCause.Hungry or MoodCause.Porridge:
                return Food(world, texts);
            case MoodCause.Cold:
                return Wood(world, texts);
            case MoodCause.Thirsty or MoodCause.WaterFar:
                return SiteOf(world, Role.Water) is { } well
                    ? (texts["growth.advice.Mood.well-site"], null, well, [])
                    : HasDryHomes(world) ? (texts["notice.help.no-water"], null, 0, [])
                    : (texts["growth.advice.Mood.well"], people.First(Role.Water), 0, []);
            case MoodCause.Homeless:
                return SiteOf(world, Role.Home) is { } site
                    ? (texts["growth.advice.home-site"], null, site, [])
                    : (texts["notice.help.Hut"], people.First(Role.Home), 0, []);
            case MoodCause.LongWalk or MoodCause.Tired:
                return (texts["growth.advice.Mood.near"], people.First(Role.Home), 0, []);
            default:
                return (texts[$"growth.advice.Mood.{cause}"], null, 0, []);
        }
    }

    // The weakest workplace between the field and the meal. One more farm is the answer only when all the others work.
    private static (string, BuildingType?, int, IReadOnlyList<int>) Food(World world, Texts texts)
    {
        var people = Culture.PeopleOf(world);
        var eaters = world.Ours<Needs>().Count;

        // Flour for a day of everybody waits, so the next workplace is too slow, or nobody has it.
        var slow = people.FoodChain.Select(role => BuildMenu.First(world, role)).Reverse().Where(type => GoodKinds.All.Any(good =>
            good != Good.Water && Needs.FoodIn(good) == 0 && people.Of(type).In[good] > 0 && CityGoods.Count(world)[(int)good].Total >= eaters));

        // A place that has nobody because its field sleeps in winter is not weak.
        var idle = people.FoodChain.Select(role => BuildMenu.First(world, role)).Where(type => !world.Ours<Building>().Any(item => item.Component.Role == BuildingKinds.RoleOf(type)
            && Storage.IsReady(world, item.Entity) && !ImportanceWords.LacksPeople(world, item.Entity)));
        foreach (var type in slow.Concat(idle))
        {
            return Workplace(world, texts, type);
        }
        var isFirst = GoodsLog.Of(world).Made[people.Of(people.First(Role.Farm)).Gathers] == 0;
        return isFirst || Clock.IsWinter(world.Now)
            ? (texts[isFirst ? "growth.advice.harvest" : "growth.advice.spring"], null, world.Ours<Building>().First(item => item.Component.Role == Role.Farm).Entity.Id, [])
            : Workplace(world, texts, people.First(Role.Farm));
    }

    // A workplace that has nobody, that has free places, that is not ready, that nobody built, or that is too small. The
    // free places come before a new building, because the free people already have work there and more of them are not free.
    private static (string, BuildingType?, int, IReadOnlyList<int>) Workplace(World world, Texts texts, BuildingType type)
    {
        var ready = world.Ours<Building>().Where(item => item.Component.Role == BuildingKinds.RoleOf(type) && Storage.IsReady(world, item.Entity)).ToArray();
        var empty = ready.FirstOrDefault(item => ImportanceWords.LacksPeople(world, item.Entity));
        var few = ready.FirstOrDefault(item => HireSystem.Workers(world, item.Entity).Count < item.Component.Kind.Jobs && ImportanceWords.IsNeeded(world, item.Entity));

        // The words name the place that stands there. It can be a better one than the simplest.
        return empty.Component is not null ? (texts[$"growth.advice.{empty.Component.Type}.empty"], null, empty.Entity.Id, [])
            : few.Component is not null ? (texts[$"growth.advice.{few.Component.Type}.few"], null, few.Entity.Id, [])
            : SiteOf(world, BuildingKinds.RoleOf(type)) is { } site ? (texts[$"growth.advice.{world.Get<Building>(new(site)).Type}.site"], null, site, [])
            : (texts[ready.Length == 0 ? $"growth.advice.{type}.none" : $"growth.advice.{type}.more"], type, 0, []);
    }

    private static int? SiteOf(World world, Role role) =>
        world.Ours<Building>().Where(item => item.Component.Role == role && world.Has<Site>(item.Entity))
            .Select(item => (int?)item.Entity.Id).FirstOrDefault();
}
