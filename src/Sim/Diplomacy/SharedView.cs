using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// An agreement of two cities: each one sees what the other one sees. It is the component of its own entity.
/// </summary>
/// <param name="From">The city that offered it.</param>
/// <param name="To">The other city.</param>
/// <param name="Until">The tick of its end.</param>
public sealed record SharedView(int From, int To, long Until)
{
    internal bool IsOf(int city) => From == city || To == city;
}

public static class SharedViews
{
    /// <summary>One year. Then the neighbor comes again, if it still trusts the city.</summary>
    internal const int Lasts = Calendar.TicksPerYear;

    /// <summary>With absolute vision, there is nothing to share.</summary>
    internal static bool CanOffer(World world, int city, int other) =>
        !Vision.Of(world).IsAbsolute && !Friends(world, city).Contains(other);

    /// <summary>The cities that share their view with this one.</summary>
    internal static IEnumerable<int> Friends(World world, int city) => world.All<SharedView>()
        .Where(item => item.Component.IsOf(city)).Select(item => item.Component.From == city ? item.Component.To : item.Component.From);

    /// <summary>First, each city tells the other one all that it knows.</summary>
    internal static void Begin(World world, int from, int to)
    {
        if (!CanOffer(world, from, to))
        {
            return;
        }
        world.Set(world.Create(), new SharedView(from, to, world.Now + Lasts));
        Sights.Tell(world, from, to, Teller.Friend);
        Sights.Tell(world, to, from, Teller.Friend);
        News.Report(world, NoticeKind.ViewShared, Severity.Info, Ownership.Middle(world, from), city: to, neighbor: from);
    }

    /// <summary>The time is over, or nobody lives in one of the two cities.</summary>
    internal static void EndOld(World world)
    {
        foreach (var (entity, view) in world.All<SharedView>())
        {
            if (world.Now >= view.Until || !Ownership.HasPeople(world, view.From) || !Ownership.HasPeople(world, view.To))
            {
                End(world, entity, view);
            }
        }
    }

    /// <summary>A city closed its doors.</summary>
    internal static void EndAll(World world, int city, int other)
    {
        foreach (var (entity, view) in world.All<SharedView>())
        {
            if (view.IsOf(city) && view.IsOf(other))
            {
                End(world, entity, view);
            }
        }
    }

    private static void End(World world, Entity entity, SharedView view)
    {
        world.Destroy(entity);
        News.Report(world, NoticeKind.ViewEnded, Severity.Info, Ownership.Middle(world, view.From), city: view.To, neighbor: view.From);
    }
}
