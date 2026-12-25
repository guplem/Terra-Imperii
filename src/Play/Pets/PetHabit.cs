using Terra.Play.Life;

namespace Terra.Play.Pets;

/// <summary>What a pet wants to do at its place.</summary>
public enum PetWish : byte
{
    Stand,
    Sit,
    Rest,
    Greet,
    Bark,
    Wash,
}

/// <summary>
/// The movements of one pet, one after the other. It never jumps from one to the next: a pet that lies first sits, and one
/// that sits first gets up. The way over the ground moves the legs, so a foot does not slide.
/// </summary>
/// <param name="kind">The speeds of its gaits.</param>
/// <param name="turn">The length of each act.</param>
public sealed class PetHabit(PetKindRow kind, Func<Act, Turn> turn)
{
    // A gait stays a little longer than it begins, so a pet at the border does not change it at each step.
    private const float Keep = 0.85f;

    public Act Act { get; private set; } = Act.Stand;

    /// <summary>The part of the turn that is done, from 0 to 1.</summary>
    public float Moment { get; private set; }

    /// <summary>It is on its four feet, so it can go now.</summary>
    public bool IsUp => Act is Act.Stand or Act.Greet or Act.Bark || Goes;

    public bool Goes => Act is Act.Walk or Act.Trot or Act.Gallop or Act.Creep;

    /// <summary>It already does this, for a pet that nobody saw before.</summary>
    public void Begin(PetWish wish) => (Act, Moment) = (wish switch
    {
        PetWish.Sit or PetWish.Wash => Act.Sit,
        PetWish.Rest => Act.Rest,
        _ => Act.Stand,
    }, 0);

    /// <summary>The body is in the air, at this part of the jump.</summary>
    public void Jump(float part) => (Act, Moment) = part < 1 ? (Act.Jump, part) : (Act.Stand, 0);

    /// <param name="wish">What it wants when it does not go.</param>
    /// <param name="goes">It has a way before it.</param>
    /// <param name="speed">Its speed in metres of a second.</param>
    /// <param name="metres">The way since the last call, for a body of the size of the model.</param>
    /// <param name="seconds">The seconds since the last call.</param>
    /// <param name="creeps">It goes low and slowly.</param>
    public void Live(PetWish wish, bool goes, float speed, float metres, float seconds, bool creeps = false)
    {
        var (whole, stride) = turn(Act);
        Moment += stride > 0 ? metres / stride : seconds / whole;
        var isOver = Moment >= 1;
        if (Next(wish, goes, speed, isOver, creeps) is { } next && next != Act)
        {
            // From one gait to another one, the feet go on where they are.
            var keeps = Goes && next is Act.Walk or Act.Trot or Act.Gallop or Act.Creep;
            (Act, Moment) = (next, keeps ? Moment % 1 : 0);
        }
        else if (isOver)
        {
            Moment = Passes(Act) ? 1 : Moment % 1;
        }
    }

    private static bool Passes(Act act) => act is Act.SitDown or Act.GetUp or Act.LieDown or Act.StandUp;

    private Act? Next(PetWish wish, bool goes, float speed, bool isOver, bool creeps) => Act switch
    {
        Act.SitDown or Act.StandUp => isOver ? Act.Sit : null,
        Act.LieDown => isOver ? Act.Rest : null,
        Act.GetUp => isOver ? Act.Stand : null,
        Act.Rest => goes || wish != PetWish.Rest ? Act.StandUp : null,
        Act.Wash => goes || isOver ? Act.Sit : null,
        Act.Sit => goes || wish is PetWish.Stand or PetWish.Greet or PetWish.Bark ? Act.GetUp
            : wish == PetWish.Rest ? Act.LieDown : wish == PetWish.Wash ? Act.Wash : null,
        _ when goes => creeps ? Act.Creep : Gait(speed),
        _ => wish switch
        {
            PetWish.Greet => Act.Greet,
            PetWish.Bark => Act.Bark,
            PetWish.Stand => Act.Stand,
            _ => Act.SitDown,
        },
    };

    private Act Gait(float speed) =>
        speed > kind.Trot * (Act == Act.Gallop ? Keep : 1) ? Act.Gallop
        : speed > kind.Walk * (Act is Act.Trot or Act.Gallop ? Keep : 1) ? Act.Trot
        : Act.Walk;
}
