namespace Terra.Play.Life;

/// <summary>What an animal on the ground does. Each act is a movement of the model file with the same name.</summary>
public enum Act
{
    Stand,
    Listen,
    Lower,
    Eat,
    Raise,
    Walk,
    Gallop,
    Leap,
    LieDown,
    Rest,
    StandUp,

    /// <summary>The hunt: it falls on its side and stays there. <see cref="Habit"/> never does this by itself.</summary>
    Fall,

    // --- Only pets do these. Their models have no movement to eat, to listen or to leap.
    Trot,
    SitDown,
    Sit,
    GetUp,
    Greet,
    Bark,
    Wash,

    /// <summary>A cat goes low and slowly.</summary>
    Creep,

    /// <summary>A cat jumps up or down. See <see cref="Pets.PetBody"/> for the way of the body.</summary>
    Jump,
}

/// <summary>What an animal needs now. The habit finds the acts between.</summary>
public enum Wish
{
    Calm,
    Go,
    Listen,
    Flee,

    /// <summary>It keeps its head at the grass.</summary>
    Eat,

    /// <summary>It lies down when nothing else is wanted.</summary>
    Rest,
}

/// <summary>The seconds of one turn of an act, and the metres that it covers, or 0 for an act at one place.</summary>
public readonly record struct Turn(float Seconds, float Stride = 0);

/// <summary>
/// The acts of one animal, one after the other. It never jumps: an animal that eats lifts its head before it walks, and
/// one that lies stands up before it runs. Two animals with another chance never keep the same time.
/// </summary>
/// <param name="chance">Gives a number from 0 to 1.</param>
/// <param name="turn">The length of each act.</param>
/// <param name="leaps">Some turns of its run are leaps. An animal that can stop at any moment has none, else it stops in the air.</param>
public sealed class Habit(Func<float> chance, Func<Act, Turn> turn, bool leaps = true)
{
    // How much faster a frightened animal stands up or lifts its head.
    private const float Haste = 2;

    // Before this part of the way down, an animal that lies down still stands on its legs.
    private const float OnLegs = 0.3f;

    private float _left;

    public Act Act { get; private set; } = Act.Stand;

    /// <summary>The part of the turn that is done, from 0 to 1.</summary>
    public float Moment { get; private set; }

    /// <summary>The feet carry the animal over the ground.</summary>
    public bool Goes => Act is Act.Walk or Act.Gallop or Act.Leap;

    public bool Runs => Act is Act.Gallop or Act.Leap;

    /// <summary>Starts in the middle of a quiet act, so that a new herd does not begin at one moment.</summary>
    public void Begin()
    {
        var any = chance();
        Take(any < 0.5f ? Act.Eat : any < 0.7f ? Act.Rest : any < 0.85f ? Act.Listen : Act.Stand);
        Moment = chance();
        _left *= chance();
    }

    /// <summary>`metres` is the way over the ground since the last call, for a body of the size of the model.</summary>
    public void Live(Wish wish, float seconds, float metres)
    {
        var (whole, stride) = turn(Act);
        Moment += stride > 0 ? metres / stride : seconds * (wish == Wish.Flee ? Haste : 1) / whole;
        _left -= seconds;
        var isOver = Moment >= 1;
        if (isOver && !Passes(Act))
        {
            Moment -= MathF.Floor(Moment);
        }
        if (Next(wish, isOver) is { } next && next != Act)
        {
            Take(next);
        }
    }

    /// <summary>An act that goes from one rest to another one, and not around.</summary>
    private static bool Passes(Act act) => act is Act.Lower or Act.Raise or Act.LieDown or Act.StandUp;

    private Act? Next(Wish wish, bool isOver) => (wish, Act) switch
    {
        (_, Act.StandUp) => isOver ? wish == Wish.Flee ? Act.Gallop : Act.Stand : null,
        (Wish.Flee, Act.LieDown) when Moment < OnLegs => Act.Gallop,
        (Wish.Flee, Act.Rest or Act.LieDown) => Act.StandUp,

        // The two turns have the same first moment, so one can follow the other.
        (Wish.Flee, Act.Gallop or Act.Leap) => isOver ? leaps && chance() < 0.24f ? Act.Leap : Act.Gallop : null,
        (Wish.Flee, _) => Act.Gallop,
        (_, Act.Leap) => isOver ? Act.Gallop : null,
        (_, Act.LieDown) => isOver ? Act.Rest : null,
        (_, Act.Lower) => isOver ? Act.Eat : null,
        (_, Act.Raise) => isOver ? wish == Wish.Calm && chance() < 0.6f ? Act.Stand : Act.Listen : null,
        (Wish.Go, Act.Eat) or (Wish.Listen, Act.Eat) => Act.Raise,
        (Wish.Go, Act.Rest) => Act.StandUp,
        (Wish.Go, _) => Act.Walk,
        (Wish.Listen, Act.Rest) => null, // it only turns the ears
        (Wish.Listen, _) => Act.Listen,
        (_, Act.Walk or Act.Gallop) => Act.Stand,
        (Wish.Eat, Act.Eat) => null,
        (Wish.Eat, Act.Rest) => Act.StandUp,
        (Wish.Eat, _) => Act.Lower,
        (Wish.Rest, Act.Eat) => Act.Raise,
        (Wish.Rest, Act.Rest) => null,
        (Wish.Rest, _) => Act.LieDown,
        (_, Act.Eat) => _left <= 0 ? Act.Raise : null,
        (_, Act.Rest) => _left <= 0 ? Act.StandUp : null,
        _ => _left <= 0 ? Idle() : null,
    };

    private Act Idle()
    {
        var any = chance();
        return any < 0.72f ? Act.Lower : any < 0.80f ? Act.LieDown : Act == Act.Stand ? Act.Listen : Act.Stand;
    }

    private void Take(Act act)
    {
        // A turn on the ground goes on where the one before ended.
        Moment = Runs && act is (Act.Gallop or Act.Leap) ? Moment : 0;
        Act = act;
        _left = act switch
        {
            Act.Eat => 6 + (chance() * 16),
            Act.Rest => 25 + (chance() * 40),
            Act.Listen => 2 + (chance() * 5),
            _ => 1.5f + (chance() * 5),
        };
    }
}
