using System.Numerics;
using Terra.Play.Life;
using Terra.Play.Pets;
using Xunit;

namespace Terra.Play.Tests.Pets;

/// <summary>The picture of one pet. In each step it proves that nothing jumps and that no wall is in the body.</summary>
internal sealed class PetGame
{
    public const float Step = 0.05f;

    // A house of 6 by 6 metres. Its door is at the south.
    private static readonly Vector2 Low = new(20, 20);
    private static readonly Vector2 High = new(26, 26);

    private PetHouse _house = new(5, new(new(23, 0, 27)), [new(new(23, 0.1f, 25.5f), true), new(new(23, 0.1f, 23), true)],
        [new(new(new(18.5f, 0, 23)), [new(new(19.6f, 1.2f, 23), true, true), new(new(20.2f, 2, 23), true, true)], Vector2.UnitY, 5)]);

    public PetGame(PetKind kind)
    {
        Body = new(PetKinds.Of(kind), Turns);
        var row = PetKinds.Of(kind);
        Mind = row.IsCat ? new CatMind(Body, row, new Random(1)) : new DogMind(Body, row, new Random(1));
    }

    public PetBody Body { get; }

    public PetMind Mind { get; }

    public Dictionary<int, PetPerson> People { get; } = [];

    public List<PetPerson> Strangers { get; } = [];

    /// <summary>All people beside the pet.</summary>
    public List<PetPerson> Near { get; } = [];

    /// <summary>A place where no pet finds a way, such as a field, or null.</summary>
    public (Vector2 Low, Vector2 High)? Field { get; set; }

    /// <summary>The field is a deep river. People swim there.</summary>
    public bool IsRiver { get; set; }

    public int Asked { get; private set; }

    // The new house stands where the old one did, so the ways are the same.
    public void Move(int home) => _house = _house with { Id = home };

    public void Begin(double hour) => Mind.Begin(Scene(hour));

    public void Live(double hour)
    {
        var before = Body.At;
        Mind.Live(Scene(hour), Step);
        Assert.False(Mind.IsLost);
        Assert.InRange(Vector3.Distance(before, Body.At), 0, 7 * Step);
        Assert.True(Body.OnFloor || !IsWall(Body.Flat), $"In a wall at {Body.At}");
    }

    public HashSet<Act> Run(double hour, float seconds)
    {
        HashSet<Act> acts = [];
        for (var i = 0; i < seconds / Step; i++)
        {
            Live(hour);
            acts.Add(Body.Habit.Act);
        }
        return acts;
    }

    private PetScene Scene(double hour) => new(hour, _house, [.. People.Values], Strangers, IsOpen, _ => 0, Near, at => IsRiver && !IsOpen(at));

    private bool IsOpen(Vector2 at)
    {
        Asked++;
        return IsFree(at) && (Field is not { } field || at.X < field.Low.X || at.Y < field.Low.Y || at.X > field.High.X || at.Y > field.High.Y);
    }

    public static Turn Turns(Act act) => act switch
    {
        Act.Walk => new(0.8f, 0.6f),
        Act.Trot => new(0.45f, 0.9f),
        Act.Gallop => new(0.4f, 1.6f),
        Act.Creep => new(1.1f, 0.25f),
        Act.Jump => new(0.9f),
        Act.Stand or Act.Sit or Act.Rest => new(6),
        Act.Wash => new(5),
        _ => new(1),
    };

    public static Vector3 On(Vector2 at) => new(at.X, 0, at.Y);

    public static bool IsFree(Vector2 at) => at.X < Low.X - 0.3f || at.Y < Low.Y - 0.3f || at.X > High.X + 0.3f || at.Y > High.Y + 0.3f;

    public static bool IsWall(Vector2 at) => at.X > Low.X && at.Y > Low.Y && at.X < High.X && at.Y < High.Y;

    public static List<Vector3> Box(Vector3 low, Vector3 high)
    {
        Vector3 At(int i) => new((i & 1) == 0 ? low.X : high.X, (i & 2) == 0 ? low.Y : high.Y, (i & 4) == 0 ? low.Z : high.Z);
        return [.. ((int[])[2, 3, 7, 2, 7, 6, 0, 1, 3, 0, 3, 2, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2, 1, 5, 7, 1, 7, 3]).Select(At)];
    }
}
