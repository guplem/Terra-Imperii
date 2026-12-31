using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Knowledge;

/// <summary>
/// A teacher gives lessons, and children and free adults sit there. A lesson is the batch of this workshop. More pupils
/// make it faster and not cheaper.
/// </summary>
public static class Schools
{
    /// <summary>The seats of the model, without the one of the teacher.</summary>
    public const int Seats = 8;

    public const int SchoolAge = 6;

    /// <summary>A pupil sits for this time and then does something else.</summary>
    internal const int SitTicks = 600;

    // With the next family counted. It is just over the warning of little food. A lesson takes one loaf, so a school hardly
    // slows the growth of the city.
    private const int EnoughFood = 300;
    private const int LargestFamily = 4;

    // Else one lesson brings the warning, and the same logs travel to the store and back.
    private const int SpareLogs = 10;
    private const int ChildRange = 80_000;

    // More lessons than any piece takes.
    private const int LaterPiece = 100_000;

    public static IEnumerable<Entity> Ready(World world, int city) => Ownership.All<Building>(world, city)
        .Where(item => item.Component.Role == Role.School && Storage.IsReady(world, item.Entity)).Select(item => item.Entity);

    /// <summary>
    /// What the pupils of the city practice, or null when lessons bring nothing more. The choice of the player comes first, and then what
    /// brings the next piece with the fewest lessons. When only the number of the lessons is missing, it is <see cref="Statistic.LessonsGiven"/>.
    /// </summary>
    public static Statistic? Subject(World world, int city)
    {
        if (KnowledgeRules.Of(world, city) is not { } known)
        {
            return null;
        }
        return known.Study is { } study && Practice.Next(world, known, study) is not null ? study : Nearest(world, known);
    }

    /// <summary>What the school practices when the player chose nothing.</summary>
    public static Statistic? Nearest(World world, CityKnowledge known)
    {
        var (best, fewest) = ((Statistic?)null, int.MaxValue);
        foreach (var statistic in Practice.All)
        {
            // A piece that still waits for another one comes last, because the lessons do not open it yet.
            if (Practice.Next(world, known, statistic) is { } next
                && Practice.Lessons(statistic, Headway.Of(world, known, next).Left) + (KnowledgeRules.IsNear(known, next) ? 0 : LaterPiece) is var lessons && lessons < fewest)
            {
                (best, fewest) = (statistic, lessons);
            }
        }
        return best ?? (Practice.Next(world, known, Statistic.LessonsGiven) is null ? null : Statistic.LessonsGiven);
    }

    /// <summary>The people who sit in a lesson now.</summary>
    public static IReadOnlyList<Entity> Pupils(World world, Entity school) =>
        [.. world.All<Doing>().Where(item => item.Component.Act.Deed == Deed.Learn && item.Component.Act.Target == school.Id).Select(item => item.Entity)];

    /// <summary>Nobody teaches an empty room.</summary>
    internal static bool CanTeach(World world, Entity school) =>
        !IsShort(world, school) && Subject(world, Ownership.Of(world, school)) != null && Pupils(world, school).Count > 0;

    /// <summary>There is something new to learn, and the city can miss what a new lesson takes.</summary>
    public static bool HasLessons(World world, Entity school) => !IsShort(world, school) && MayBegin(world, school) && Subject(world, Ownership.Of(world, school)) != null;

    /// <summary>The school is open, and this person fits in.</summary>
    public static bool HasSeat(World world, Entity school, Entity person) =>
        world.TryGet<Building>(school, out var building) && building.Role == Role.School && Storage.IsReady(world, school)
        && !IsShort(world, school) && Subject(world, Ownership.Of(world, school)) != null && Pupils(world, school).Count(pupil => pupil != person) < Seats;

    /// <summary>A school asks for goods only when the city can miss them.</summary>
    public static bool MayTake(World world, Entity school, Good good)
    {
        var city = Ownership.Of(world, school);
        return !IsShort(world, good, city) && (good == Good.Wood
            ? Clock.SeasonOf(world.Now) == Season.Spring
                || Pantry.Wood(world, city) >= (Ownership.All<Household>(world, city).Count * Pantry.LogsPerWinterDay) + SpareLogs
            : Pantry.FoodDays(world, LargestFamily, city) >= EnoughFood);
    }

    /// <summary>
    /// A lesson begins only when the city can miss its goods. The city gave away what lies in the school already, and takes it
    /// back only in need. A lesson that began goes on to its end.
    /// </summary>
    internal static bool MayBegin(World world, Entity school) =>
        ForALesson(world, school).All(good => Storage.Held(world, school, good) >= world.Get<Building>(school).Kind.In[good] ? !IsShort(world, good, Ownership.Of(world, school)) : MayTake(world, school, good));

    /// <summary>
    /// The people need this good themselves: bread is first for the hungry, and logs for the cold. Then the lessons stop,
    /// and the school gives back what it has.
    /// </summary>
    public static bool IsShort(World world, Good good, int city)
    {
        var isFood = Needs.FoodIn(good) > 0;
        if (good == Good.Wood)
        {
            // The notice also counts the logs of the open sites, and these close no school.
            return Clock.SeasonOf(world.Now) != Season.Spring && Pantry.MissingFuel(world, city) > 0;
        }

        // The warning is only for the player. Another city looks at its own stores, with the same limit.
        return isFood && (city == Ownership.FirstCity
            ? world.All<Notice>().Any(item => item.Component.Kind == NoticeKind.LittleFood)
            : Pantry.FoodDays(world, 0, city) < NoticeSystem.LittleFood);
    }

    private static bool IsShort(World world, Entity school) => ForALesson(world, school).Any(good => IsShort(world, good, Ownership.Of(world, school)));

    private static IEnumerable<Good> ForALesson(World world, Entity school) =>
        world.Get<Building>(school).Kind.Recipe is { } lesson ? GoodKinds.All.Where(good => lesson.In[good] > 0) : [];

    /// <summary>A free seat for a person with nothing else to do, or null.</summary>
    internal static Errand? Seat(World world, Ways ways, Entity person, Citizen citizen)
    {
        var city = Ownership.Of(world, person);
        if (KnowledgeRules.Of(world, city) == null || Body.Age(citizen, world.Now) < SchoolAge || world.Get<Hands>(person).Load != Good.None)
        {
            return null;
        }
        var at = world.Get<Position>(person);
        var isChild = !Body.IsAdult(citizen, world.Now);
        foreach (var (teacher, job) in world.All<Job>())
        {
            var school = new Entity(job.Workplace);
            if (teacher != person && Ownership.Of(world, school) == city && HasSeat(world, school, person) && Storage.HasGoods(world, school)
                && world.All<Errand>().Count(item => item.Component.Kind == ErrandKind.Learn && item.Component.To == school.Id) < Seats
                && (!isChild || Reach.Near(at, world.Get<Position>(school), ChildRange))
                && ways.CanReach(world, Cell.Of(at), world.Get<Building>(school).Entrance) && MayBegin(world, school))
            {
                return new(ErrandKind.Learn, school.Id);
            }
        }
        return null;
    }

    /// <summary>The lesson is over, and its goods are gone. It counts as one lesson and as some of the work that the pupils practiced.</summary>
    internal static void EndLesson(World world, Entity school, Entity teacher)
    {
        var city = Ownership.Of(world, school);
        var subject = Subject(world, city);
        Statistics.Write(world, city, Statistic.LessonsGiven);
        if (subject is { } practiced and not Statistic.LessonsGiven)
        {
            KnowledgeRules.Change(world, city, known => known with { School = known.School.With(practiced, Practice.OfLesson(practiced)) });
        }
        Discovery.Count(world, city, Way.School, teacher, Statistic.LessonsGiven, subject ?? Statistic.LessonsGiven);
    }
}
