using System.Numerics;
using Terra.Play.Life;

namespace Terra.Play.Pets;

/// <summary>A point of the way of a pet, in metres. X is east, Y is up and Z is south.</summary>
/// <param name="At">The place of the feet.</param>
/// <param name="OnFloor">It is on a floor or a wall, and not on the land.</param>
/// <param name="Jump">The pet jumps to it from the point before.</param>
public readonly record struct Spot(Vector3 At, bool OnFloor = false, bool Jump = false)
{
    public Vector2 Flat => new(At.X, At.Z);

    /// <summary>The same way from its end to its start. The first point of the result comes after the end.</summary>
    /// <param name="way">The way there.</param>
    /// <param name="start">Where that way began.</param>
    public static List<Spot> Back(IReadOnlyList<Spot> way, Spot start)
    {
        List<Spot> back = [];
        for (var i = way.Count - 1; i >= 0; i--)
        {
            back.Add((i > 0 ? way[i - 1] : start) with { Jump = way[i].Jump });
        }
        return back;
    }
}

/// <summary>The body of one pet in the picture: it goes along its way, turns softly and jumps.</summary>
/// <param name="kind">Its speeds.</param>
/// <param name="turn">The length of each act.</param>
/// <param name="size">It is so many times larger than its model.</param>
public sealed class PetBody(PetKindRow kind, Func<Act, Turn> turn, float size = 1)
{
    private const float Turns = 6; // radians of a second
    private const float Gains = 5; // metres of a second, in a second
    private const float Near = 0.02f;

    // A body that turns at one place moves its feet as if it went so many metres for each radian.
    private const float FeetOfTurn = 0.14f;

    // The moments of the jump when the feet leave the ground and come down, in parts of the movement. `pet.py` has them too.
    private const float Leaves = 0.28f / 0.9f;
    private const float Lands = 0.72f / 0.9f;

    // The root of half of the pull of the earth: a fall of 1 m takes 1 / 2.2 seconds.
    private const float HalfOfFall = 2.2f;

    private Spot _from;
    private float _jump = -1;

    public PetHabit Habit { get; } = new(kind, turn);

    public float Size => size;

    public Vector3 At { get; private set; }

    public Vector2 Flat => new(At.X, At.Z);

    /// <summary>Its feet are on a floor or a wall, or it is in the air.</summary>
    public bool OnFloor { get; private set; }

    /// <summary>In radians. 0 looks to +Z.</summary>
    public float Heading { get; private set; }

    public float Speed { get; private set; }

    public List<Spot> Way { get; } = [];

    /// <summary>The side where it looks when it stands, or null.</summary>
    public Vector2? Face { get; set; }

    public bool Creeps { get; set; }

    public bool Goes => Way.Count > 0;

    /// <summary>The metres from here to the end of the way.</summary>
    public float Rest
    {
        get
        {
            var (at, sum) = (Flat, 0f);
            foreach (var spot in Way)
            {
                sum += Vector2.Distance(at, spot.Flat);
                at = spot.Flat;
            }
            return sum;
        }
    }

    /// <summary>It is there from the start of the picture.</summary>
    public void Place(Spot at, float heading, PetWish wish)
    {
        Way.Clear();
        (_from, At, OnFloor, Heading, Speed, _jump) = (at, at.At, at.OnFloor, heading, 0, -1);
        Habit.Begin(wish);
    }

    /// <param name="wish">What it does at its place.</param>
    /// <param name="pace">How fast it wants to go, in metres of a second.</param>
    /// <param name="seconds">The seconds of the game in this picture.</param>
    public void Live(PetWish wish, float pace, float seconds)
    {
        if (seconds <= 0)
        {
            return;
        }
        if (_jump >= 0)
        {
            Fly(seconds);
            return;
        }
        while (Way.Count > 0 && !Way[0].Jump && Vector2.Distance(Way[0].Flat, Flat) < Near)
        {
            Arrive();
        }
        var way = Way.Count > 0 ? Way[0].Flat - Flat : Face is { } face ? face - Flat : Vector2.Zero;
        var turned = Habit.IsUp && way.LengthSquared() > 1e-4f ? Turn(MathF.Atan2(way.X, way.Y), seconds) : 0;
        if (Way.Count > 0 && Way[0].Jump && Habit.IsUp)
        {
            Speed = 0;
            if (Math.Abs(turned) < 0.02f)
            {
                _jump = 0;
                _from = new(At, true);
                OnFloor = true;
                Habit.Jump(0);
                return;
            }
        }
        var goes = Way.Count > 0 && !Way[0].Jump;
        var before = Flat;
        if (goes && Habit.IsUp)
        {
            // It slows down before the end, and it does not go to a side where it does not look.
            var wanted = Math.Min(pace, 0.35f + (Rest * 2.5f)) * Math.Max(0, 1 - (Math.Abs(turned) * 1.4f));
            Speed += Math.Clamp(wanted - Speed, -Gains * 2 * seconds, Gains * seconds);
            Step(Speed * seconds);
        }
        else
        {
            Speed = 0;
        }
        var metres = Vector2.Distance(before, Flat);
        var isTurning = Way.Count > 0 || Math.Abs(turned) > 0.15f;
        Habit.Live(wish, isTurning, Speed, (metres + (metres < Near * seconds ? Math.Min(Math.Abs(turned), Turns * seconds) * FeetOfTurn : 0)) / size, seconds, Creeps);
    }

    // The angle that is left before the turn of this picture.
    private float Turn(float wanted, float seconds)
    {
        var left = MathF.IEEERemainder(wanted - Heading, MathF.Tau);
        Heading += Math.Clamp(left * Math.Min(1, 8 * seconds), -Turns * seconds, Turns * seconds);
        return left;
    }

    private void Step(float far)
    {
        while (far > 0 && Way.Count > 0 && !Way[0].Jump)
        {
            var goal = Way[0];
            var rest = goal.Flat - Flat;
            var length = rest.Length();
            if (length <= far)
            {
                far -= length;
                Arrive();
                continue;
            }
            var share = far / length;
            At = new(At.X + (rest.X * share), At.Y + ((goal.At.Y - At.Y) * share), At.Z + (rest.Y * share));
            OnFloor = goal.OnFloor || _from.OnFloor;
            far = 0;
        }
    }

    private void Arrive()
    {
        _from = Way[0];
        (At, OnFloor) = (_from.At, _from.OnFloor);
        Way.RemoveAt(0);
    }

    private void Fly(float seconds)
    {
        var goal = Way[0];

        // It rises over the higher end, so the feet pass the edge of a wall. A high jump takes the time that a fall needs.
        var top = Math.Max(_from.At.Y, goal.At.Y) + 0.15f;
        var (rise, fall) = (MathF.Sqrt(top - _from.At.Y), MathF.Sqrt(top - goal.At.Y));
        var whole = turn(Act.Jump).Seconds;
        var slower = Math.Max(1, (rise + fall) / (whole * (Lands - Leaves) * HalfOfFall));
        _jump = Math.Min(1, _jump + (seconds / whole / (_jump >= Leaves && _jump < Lands ? slower : 1)));
        var share = Math.Clamp((_jump - Leaves) / (Lands - Leaves), 0, 1);
        var left = rise - (share * (rise + fall));


        // Near a high wall, it goes up beside the wall and then over it, and down it leaves the edge first and then falls.
        // Else its back would go through the edge.
        var steep = 1 + (1.6f * Math.Min(1, Math.Abs(goal.At.Y - _from.At.Y)));
        var over = goal.At.Y > _from.At.Y ? MathF.Pow(share, steep) : 1 - MathF.Pow(1 - share, steep);
        At = Vector3.Lerp(_from.At, goal.At, over) with { Y = top - (left * left) };
        Habit.Jump(_jump);
        if (_jump >= 1)
        {
            Arrive();
            _jump = -1;
        }
    }
}
