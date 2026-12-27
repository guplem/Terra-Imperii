using System.Numerics;

namespace Terra.Play.Build;

/// <summary>One person on a bridge that people build or take down.</summary>
internal sealed class DeckWorker
{
    // The smallest grown person is larger than this, and a child of 14 years is smaller.
    private const float Grown = 0.87f;
    private const float StretchSpeed = 0.5f; // metres in a second
    private const float RoomSpeed = 0.7f;

    private readonly List<Vector2> _way = [];

    public int Number { get; init; }

    /// <summary>The height of the body, as a part of the usual one.</summary>
    public float Size { get; init; } = 1;

    /// <summary>A small person stands so much nearer to the thing in the hands.</summary>
    public Vector2 Reach { get; private set; }

    /// <summary>The step aside for another person at the same place.</summary>
    public Vector2 Room { get; private set; }

    /// <summary>A log is too heavy for a child.</summary>
    public bool IsSmall => Size < Grown;

    public Vector2 Feet { get; set; }

    public DeckBody Body { get; set; } = new(default, null, DeckHands.Free, null);

    public DeckJob? Job { get; set; }

    /// <summary>The person has another task, and only ends the job.</summary>
    public bool Leaves { get; set; }

    /// <summary>The person takes the thing back to where it was.</summary>
    public bool Returns { get; set; }

    /// <summary>The last part of the way.</summary>
    public Vector2 Going { get; set; }

    /// <summary>The place where a person without a job waits.</summary>
    public Vector2? Spot { get; set; }

    public bool IsOnTheWay => _way.Count > 0;

    public DeckWorker Copy()
    {
        var copy = new DeckWorker { Number = Number, Size = Size, Feet = Feet, Body = Body, Reach = Reach, Room = Room, Job = Job, Leaves = Leaves, Returns = Returns, Going = Going, Spot = Spot };
        copy._way.AddRange(_way);
        return copy;
    }

    /// <summary>The step to the thing and away from it is a soft one.</summary>
    public void Stretch(float seconds)
    {
        var way = DeckHold.Nearer(Body, Size) - Reach;
        var far = way.Length();
        Reach += far > seconds * StretchSpeed ? way * (seconds * StretchSpeed / far) : way;
    }

    /// <summary>
    /// The stones of two people can come down at one place. Then the people stand beside each other along the bridge.
    /// </summary>
    public void MakeRoom(IEnumerable<DeckWorker> others, float seconds)
    {
        const float wide = 0.6f;
        var (before, all) = (0, 1);
        foreach (var other in others)
        {
            if (other != this && Vector2.DistanceSquared(other.Feet, Feet) < 0.45f * 0.45f)
            {
                all++;
                before += Math.Abs(other.Feet.Y - Feet.Y) < 0.02f ? (other.Number < Number ? 1 : 0) : other.Feet.Y < Feet.Y ? 1 : 0;
            }
        }
        var way = new Vector2(0, (before - ((all - 1) / 2f)) * wide) - Room;
        var far = way.Length();
        Room += far > seconds * RoomSpeed ? way * (seconds * RoomSpeed / far) : way;
    }

    /// <summary>People who stand on logs that slide go with them, and nobody walks over their end.</summary>
    /// <param name="from">The near end of the logs.</param>
    /// <param name="to">The far end.</param>
    /// <param name="way">How far they slide now.</param>
    public void Ride(float from, float to, float way)
    {
        if (Feet.Y <= from || Feet.Y > to + 0.5f || Math.Abs(Feet.X) >= 1)
        {
            return;
        }
        Feet += new Vector2(0, way - Math.Clamp(Feet.Y - to + 0.3f, 0, Math.Abs(way)));
        if (Job is null)
        {
            _way.Clear();
        }
    }

    /// <summary>Goes around the load, and on the right side of the floor, so that two people can pass.</summary>
    /// <param name="goal">The end of the way.</param>
    /// <param name="hasPiles">Two piles come along the sides, so the way is between them.</param>
    public void Go(Vector2 goal, bool hasPiles)
    {
        _way.Clear();
        if (Math.Abs(goal.Y - Feet.Y) > 1)
        {
            var lane = (Math.Abs(goal.X) > 0.5f ? Math.Sign(goal.X) : goal.Y > Feet.Y ? -1 : 1) * (hasPiles ? DeckPlan.Middle : DeckPlan.Lane);
            _way.Add(new(lane, Feet.Y));
            _way.Add(new(lane, goal.Y));
        }
        _way.Add(goal);
    }

    /// <summary>The piles come now, or they are gone, so the person changes the side.</summary>
    public void Turn(bool hasPiles)
    {
        if (IsOnTheWay)
        {
            Go(_way[^1], hasPiles);
        }
    }

    /// <summary>Walks for some seconds, and gives the seconds that are left at the next corner.</summary>
    /// <param name="seconds">The time for the walk.</param>
    /// <param name="others">The people on the bridge. Nobody walks into the back of another person.</param>
    public float Walk(float seconds, IEnumerable<DeckWorker> others)
    {
        var goal = _way[0];
        var speed = others.Any(IsInFront) ? DeckJob.Fast * 0.4f : DeckJob.Fast;
        var from = Feet;
        var far = Vector2.Distance(Feet, goal);
        var step = Math.Min(far, seconds * speed);
        Body = new(default, far > 0.01f ? null : Body.Face, DeckHands.Free, null);
        Feet = far <= step ? goal : Vector2.Lerp(Feet, goal, step / far);
        if (far <= step)
        {
            _way.RemoveAt(0);
        }
        Going = Feet - from;
        return seconds - (step / speed);
    }

    /// <summary>Nobody hits a pile to take it out, and a load that goes back needs a push.</summary>
    public static DeckBody Backwards(DeckBody body, DeckJob job) => job.IsHaul && body.Hands == DeckHands.Rope
        ? body with { Face = new(0, -1), Hands = DeckHands.Hold }
        : body.Hands == DeckHands.Hammer ? body with { Hands = DeckHands.Hold, Beat = null } : body;

    private bool IsInFront(DeckWorker other) => other != this && Vector2.DistanceSquared(other.Feet, Feet) < 0.45f * 0.45f
        && Vector2.Dot(other.Going, _way[0] - Feet) > 0 && (Vector2.Dot(other.Feet - Feet, _way[0] - Feet) is var ahead && (ahead > 0.01f || (ahead > -0.01f && other.Number < Number)));
}
