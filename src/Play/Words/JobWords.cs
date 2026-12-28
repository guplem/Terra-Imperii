using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Who chose the job of a person, and how long it counts.</summary>
public enum JobHold
{
    /// <summary>The person has no job.</summary>
    None,

    /// <summary>The person took it with no order.</summary>
    Alone,

    /// <summary>The player chose it. Something urgent can call the person away.</summary>
    Yours,

    /// <summary>The player locked the person in it.</summary>
    Fixed,
}

/// <summary>Says who chose a job.</summary>
public static class JobWords
{
    /// <summary>The hold of now. A click counts at once, also when its order still waits.</summary>
    public static JobHold Of(World world, IEnumerable<Order> waiting, int person)
    {
        if (!world.TryGet<Job>(new(person), out var job) || !world.Has<Building>(new(job.Workplace)))
        {
            return JobHold.None;
        }
        // The same steps as the rules take later.
        job = waiting.Aggregate(job, (now, order) => order switch
        {
            FixJob fix when fix.Person == person => now with { IsFixed = fix.IsFixed },
            AssignJob assign when assign.Person == person => new(assign.Workplace, true, assign.IsFixed || (now.IsFixed && now.Workplace == assign.Workplace)),
            _ => now,
        });
        return job.IsFixed ? JobHold.Fixed : job.ByOrder ? JobHold.Yours : JobHold.Alone;
    }

    /// <summary>The meaning of the hold, and why the person left the job that the player gave.</summary>
    public static string Help(World world, Texts texts, JobHold hold, int person)
    {
        if (hold == JobHold.None)
        {
            return "";
        }
        var call = hold == JobHold.Alone ? Sim.Lives.Life.Of(world, new(person)).Lines.FirstOrDefault(line => line.Event == LifeEvent.Called) : null;
        if (hold == JobHold.Yours && Crews.SiteOf(world, new(person)) is not null)
        {
            return texts["work.Yours.site.help"];
        }
        var isStillThere = call is not null && world.Get<Building>(new(world.Get<Job>(new(person)).Workplace)).Type == call.Place;
        return isStillThere ? $"{Stories.StoryWords.Say(world, texts, person, call!)}.\n{texts[$"work.{hold}.help"]}" : texts[$"work.{hold}.help"];
    }
}
