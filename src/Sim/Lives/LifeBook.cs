using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Work;

namespace Terra.Sim.Lives;

/// <summary>Writes the lives. Only the rule that does a thing calls it, so no line is ever false.</summary>
internal static class LifeBook
{
    /// <summary>Who has more practice than this is no beginner any more, and nobody teaches this person.</summary>
    internal const int Beginner = 1_500;

    /// <summary>A person with so much practice more can show the work to a beginner.</summary>
    internal const int Ahead = 3_000;

    // A trade of a year is worth more than a loss of long ago. A shorter one was only some help.
    private const int RealTrade = Calendar.DaysPerYear;

    public static void Came(World world, Entity person) => world.Set(person, new Life(new([new(LifeEvent.Came, world.Now)])));

    public static void Born(World world, Entity child, Entity mother, int father)
    {
        world.Set(child, new Life(new([new(LifeEvent.Born, world.Now, Named.Of(world, father), Named.Of(world, mother.Id))])));
        foreach (var parent in (int[])[mother.Id, father])
        {
            Add(world, new(parent), new(LifeEvent.HadChild, world.Now, Named.Of(world, child.Id)));
        }
    }

    public static void Married(World world, Entity one, Entity other)
    {
        Add(world, one, new(LifeEvent.Married, world.Now, Named.Of(world, other.Id)));
        Add(world, other, new(LifeEvent.Married, world.Now, Named.Of(world, one.Id)));
    }

    /// <summary>Call it before the person is gone: the line needs the name.</summary>
    public static void Lost(World world, Entity dead)
    {
        var own = Family.Of(world, dead);
        var name = Named.Of(world, dead.Id);
        foreach (var (other, family) in world.All<Family>())
        {
            LifeEvent? loss = family.Partner == dead.Id ? LifeEvent.LostPartner
                : family.Mother == dead.Id || family.Father == dead.Id ? LifeEvent.LostParent
                : own.Mother == other.Id || own.Father == other.Id ? LifeEvent.LostChild
                : null;
            if (loss is { } what && other != dead && world.Has<Citizen>(other))
            {
                Add(world, other, new(what, world.Now, name));
            }
        }
    }

    /// <summary>The person did some work of this kind just now.</summary>
    public static void Worked(World world, Entity person, Skill skill, Act act)
    {
        var life = Life.Of(world, person);
        var today = (int)(world.Now / Calendar.TicksPerDay);
        var line = life.Lines.Concat(life.Rest ?? new([])).FirstOrDefault(line => line.Event == LifeEvent.Worked && line.Skill == skill);
        if (line is null)
        {
            Fit(world, person, [.. life.Lines, new(LifeEvent.Worked, world.Now, Teacher(world, person, skill, act), null, skill, 1, today)], life.Rest);
            return;
        }
        var next = line.Last == today ? line : line with { Days = line.Days + 1, Last = today };
        if (next.Who is null && world.Get<Skills>(person).Practice(skill) < Beginner)
        {
            next = next with { Who = Teacher(world, person, skill, act) };
        }
        if (next == line)
        {
            return;
        }
        if (life.Rest?.Contains(line) != true)
        {
            world.Set(person, life with { Lines = new(life.Lines.Select(old => old == line ? next : old)) });
            return;
        }
        // It can be worth a line now.
        var lines = life.Lines.ToList();
        lines.Insert(lines.FindLastIndex(old => old.At <= next.At) + 1, next);
        Fit(world, person, lines, life.Rest.Where(old => old != line));
    }

    /// <summary>The person left the job of the player for something urgent. Only the last time is worth a line.</summary>
    public static void Called(World world, Entity person, BuildingType place)
    {
        var life = Life.Of(world, person);
        Fit(world, person, [.. life.Lines.Where(line => line.Event != LifeEvent.Called), new(LifeEvent.Called, world.Now, Place: place)], life.Rest);
    }

    /// <summary>The player marks this person, or takes the mark away.</summary>
    public static Refusal Mark(World world, Entity person, bool isOn)
    {
        if (!world.Has<Citizen>(person))
        {
            return Refusal.Gone;
        }
        if (isOn)
        {
            world.Set(person, new Remembered());
        }
        else
        {
            world.Remove<Remembered>(person);
        }
        return Refusal.None;
    }

    // Somebody with more practice who does the same work now, at the same thing or at the same workplace.
    private static Named? Teacher(World world, Entity person, Skill skill, Act act)
    {
        var own = world.Get<Skills>(person).Practice(skill);
        if (own >= Beginner)
        {
            return null;
        }
        var job = world.TryGet<Job>(person, out var mine) ? mine.Workplace : 0;
        var best = default(Entity);
        var most = own + Ahead - 1;
        foreach (var (other, doing) in world.All<Doing>())
        {
            var isBeside = doing.Act.Target == act.Target
                || (job != 0 && world.TryGet<Job>(other, out var theirs) && theirs.Workplace == job);
            if (other != person && isBeside && ActionRules.SkillOf(world, doing.Act) == skill
                && world.Get<Skills>(other).Practice(skill) is var practice && practice > most)
            {
                (best, most) = (other, practice);
            }
        }
        return best == default ? null : Named.Of(world, best.Id);
    }

    private static void Add(World world, Entity person, LifeLine line)
    {
        var life = Life.Of(world, person);
        Fit(world, person, [.. life.Lines, line], life.Rest);
    }

    // The newest event always has room.
    private static void Fit(World world, Entity person, List<LifeLine> lines, IEnumerable<LifeLine>? rest)
    {
        List<LifeLine> kept = [.. rest ?? []];
        while (lines.Count > Life.MostLines)
        {
            var least = Least(lines[^1].Event is LifeEvent.Worked or LifeEvent.Called ? lines : lines[..^1]);
            lines.Remove(least);
            if (least.Event == LifeEvent.Worked)
            {
                kept.Add(least);
            }
        }
        world.Set(person, new Life(new(lines), kept.Count > 0 ? new(kept) : null));
    }

    // The line that a player misses least: a call to other work, then the shortest work, then the oldest loss, then the oldest child or wedding. Of two
    // works, the later one goes, so that they do not take turns. The start of the life always stays.
    private static LifeLine Least(IReadOnlyList<LifeLine> lines) =>
        lines.FirstOrDefault(line => line.Event == LifeEvent.Called)
        ?? lines.Where(line => line.Event == LifeEvent.Worked && line.Days < RealTrade).Reverse().MinBy(line => line.Days)
        ?? lines.FirstOrDefault(line => line.Event >= LifeEvent.LostPartner)
        ?? lines.FirstOrDefault(line => line.Event is LifeEvent.HadChild or LifeEvent.Married)
        ?? lines[^1];
}
