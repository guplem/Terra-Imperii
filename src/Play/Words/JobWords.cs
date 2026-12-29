using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Why a person is in a job.</summary>
public enum JobHold
{
    /// <summary>The person has no job.</summary>
    None,

    /// <summary>The person came alone, and can go again.</summary>
    Alone,

    /// <summary>The player sent the person.</summary>
    Fixed,

    /// <summary>The player sent the person for one day.</summary>
    Day,
}

/// <summary>Says who sent a person to a job.</summary>
public static class JobWords
{
    /// <summary>The hold of now. A click counts at once, also when its order still waits.</summary>
    public static JobHold Of(World world, IEnumerable<Order> waiting, int person)
    {
        // The same steps as the rules take later.
        var job = waiting.Aggregate(world.TryGet<Job>(new(person), out var own) ? own : new(0), (now, order) => order switch
        {
            FixJob fix when fix.Person == person => new(now.Workplace, fix.IsFixed),
            AssignJob assign when assign.Person == person => new(assign.Workplace, true, assign.IsForADay ? 1 : 0),
            _ => now,
        });
        return !world.Has<Building>(new(job.Workplace)) ? JobHold.None : !job.IsFixed ? JobHold.Alone : job.Until == 0 ? JobHold.Fixed : JobHold.Day;
    }

    /// <summary>The player sent the person, so the pin shows.</summary>
    public static bool IsFixed(World world, IEnumerable<Order> waiting, int person) => Of(world, waiting, person) is JobHold.Fixed or JobHold.Day;

    /// <summary>The hold in some words, such as "Fixed here", or nothing for a person with no job.</summary>
    public static string Say(World world, Texts texts, JobHold hold, int person) => hold switch
    {
        JobHold.None => "",
        JobHold.Alone => texts["work.Alone"],
        _ => texts[$"work.{hold}.{world.Get<Citizen>(new(person)).Sex}"],
    };

    /// <summary>What the hold means.</summary>
    public static string Help(World world, Texts texts, JobHold hold, int person) =>
        hold == JobHold.None ? "" : texts[hold == JobHold.Fixed && Crews.SiteOf(world, new(person)) is not null ? "work.Fixed.site.help" : $"work.{hold}.help"];

    /// <summary>What a right click on the face does.</summary>
    public static string RightClick(Texts texts, JobHold hold) =>
        hold == JobHold.None ? "" : texts[hold == JobHold.Alone ? "work.right.fix" : "work.right.release"];

    /// <summary>
    /// The fixed people who do nothing against a lack of food, or of wood. The player hears of them, because they do not go
    /// alone. Who waits at the right place, such as a miller with no grain, also counts.
    /// </summary>
    public static int FixedBeside(World world, bool isFood) => world.Ours<Job>().Count(item => item.Component.IsFixed
        && world.TryGet<Building>(new(item.Component.Workplace), out var place)
        && (world.Has<Waits>(item.Entity) || Crews.IsSite(world, new(item.Component.Workplace)) || !(isFood
            ? place.Role is Role.Gather or Role.Hunt || Supply.MakesFood(world, Ownership.FirstCity, place.Type)
            : place.Type == BuildingType.WoodCamp)));
}
