using System.Numerics;
using Terra.Sim.Buildings;

namespace Terra.Play.Build;

/// <summary>All the work of a bridge as jobs for one person. Each style of bridge has a plan of its own, and the same crew does it.</summary>
public abstract class DeckPlan
{
    /// <summary>The way beside a load.</summary>
    public const float Lane = 0.72f;

    /// <summary>The way between two piles that come along both sides.</summary>
    public const float Middle = 0.32f;

    /// <param name="work">The parts of the bridge.</param>
    /// <param name="bed">The height of the ground below a place of the floor. It is negative.</param>
    public static DeckPlan Of(DeckWork work, Func<float, float>? bed) => work.Style == DeckStyle.Arches ? new ArchPlan(work, bed) : new LogPlan(work, bed);

    /// <summary>The jobs, in the order in which people take them.</summary>
    public IReadOnlyList<DeckJob> Jobs => Work;

    protected List<DeckJob> Work { get; } = [];

    /// <summary>All things that people carry here.</summary>
    public abstract IReadOnlyList<DeckItem> Items { get; }

    /// <summary>Where an item is in the ready bridge.</summary>
    public abstract DeckPose Rest(DeckItem item);

    /// <summary>People need it only during the work, and take it away again.</summary>
    public virtual bool IsLoose(DeckItem item) => false;

    /// <summary>The far end of the floor that can carry people, in metres.</summary>
    /// <summary>The floor is so much lower here until its last part lies.</summary>
    public virtual float Missing(float along, Func<DeckItem, bool> isPlaced) => 0;

    public abstract float FloorTo(Func<DeckItem, bool> isPlaced, Func<DeckItem, DeckPose?> poseOf);

    /// <summary>The places where somebody can wait and is in nobody's way, the best one first.</summary>
    /// <param name="floor">The end of the floor.</param>
    /// <param name="isEndBusy">Others need the end of the floor.</param>
    public abstract IEnumerable<Vector2> Spots(float floor, bool isEndBusy);

    protected DeckJob Job(int load, IReadOnlyList<DeckItem> items, Vector2 feet, Func<DeckItem, DeckPose> from)
    {
        var job = new DeckJob(Work.Count, load, items, feet, [.. items.Select(from)]);
        Work.Add(job);
        return job;
    }
}
