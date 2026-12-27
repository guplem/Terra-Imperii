using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>What a dog and a cat have in common: where they are, and the ways between the fire, the land and a wall.</summary>
public abstract class PetMind(PetBody body, PetKindRow kind, Random random)
{
    private const float MostToHand = 4; // seconds

    private readonly GiveWay _aside = new(body, kind);
    private PetHouse? _in;
    private Perch? _on;
    private double _answers;
    private Vector2 _friend;
    private float _comes;
    private bool _goesToHand;

    /// <summary>The person that it goes with, or 0.</summary>
    protected virtual int Leader => 0;

    protected PetBody Body => body;

    protected PetKindRow Kind => kind;

    protected Random Random => random;

    protected PetWish Wish { get; set; } = PetWish.Stand;

    /// <summary>How fast it goes, in metres of a second.</summary>
    protected float Pace { get; set; } = 1;

    /// <summary>It is at the fire of its home, or on the way to it.</summary>
    public bool IsInside => _in is not null;

    /// <summary>The wall where it is, or where it goes.</summary>
    public Perch? On => _on;

    /// <summary>The building below its feet, or 0 on the land.</summary>
    public int Building => body.OnFloor ? _in?.Id ?? _on?.Building ?? 0 : 0;

    /// <summary>It is on a wall or a roof.</summary>
    public bool IsHigh => _on is not null && !body.Goes;

    /// <summary>It found no way to the place where it must be. The picture lets it go away softly and calls <see cref="Begin"/>.</summary>
    public bool IsLost { get; protected set; }

    /// <summary>No wall and no step of a house is below it, or it rests at the fire. So a person can stroke it.</summary>
    public bool IsNear => _on is null && !(body.Goes && body.OnFloor);

    /// <summary>It comes to a hand, or a hand is on it.</summary>
    public bool IsAnswering => _answers > 0;

    /// <summary>It stands before the hand now.</summary>
    public bool IsAtHand => _answers > 0 && _comes <= 0;

    /// <summary>Puts it where it is at this hour, for the first picture.</summary>
    public void Begin(PetScene scene)
    {
        (_in, _on, IsLost, _answers) = (null, null, false, 0);
        body.Creeps = false;
        body.Face = null;
        Start(scene);
    }

    /// <summary>One picture. `seconds` are the seconds of the game.</summary>
    public void Live(PetScene scene, float seconds)
    {
        if (seconds <= 0)
        {
            return;
        }
        if (_answers > 0)
        {
            LiveAtHand(seconds);
            return;
        }
        Think(scene, seconds);
        _aside.Look(scene, Leader, seconds);
        body.Live(Wish, _aside.IsBusy ? Math.Max(Pace, kind.Walk) : Pace, seconds);
    }

    /// <summary>Somebody at this place strokes it for some seconds, and it answers.</summary>
    public void Answer(Vector2 friend, double seconds)
    {
        if (!IsNear)
        {
            return;
        }
        if (body.Goes)
        {
            // It leaves its way before the door.
            _in = null;
            body.Way.Clear();
        }
        (_answers, _friend, _comes) = (seconds, friend, MostToHand);
    }

    /// <summary>The person goes away.</summary>
    public void LetGo() => _answers = Math.Min(_answers, 0);

    // First to the place where the hand reaches its head. The seconds of the answer begin there.
    private void LiveAtHand(float seconds)
    {
        var way = body.Flat - _friend;
        var goal = _friend + ((way.Length() < 0.05f ? Vector2.UnitX : Vector2.Normalize(way)) * kind.Hand);
        _comes -= seconds;
        body.Face = _friend;
        body.Way.Clear();
        if (_comes > 0 && Math.Abs(way.Length() - kind.Hand) > (_goesToHand ? 0.04f : 0.12f))
        {
            _goesToHand = true;
            body.Way.Add(new(new(goal.X, body.At.Y, goal.Y), body.OnFloor));
            body.Live(PetWish.Stand, kind.Walk, seconds);
            return;
        }
        (_goesToHand, _comes) = (false, 0);
        _answers -= seconds;
        body.Live(PetWish.Greet, 0, seconds);
    }

    protected abstract void Start(PetScene scene);

    protected abstract void Think(PetScene scene, float seconds);

    /// <summary>It lies at the fire from the start.</summary>
    protected void BeginInside(PetHouse house)
    {
        _in = house;
        var (last, before) = (house.In[^1], house.In.Count > 1 ? house.In[^2] : house.Outside);
        body.Place(last, MathF.Atan2(last.At.X - before.At.X, last.At.Z - before.At.Z), PetWish.Rest);
        Wish = PetWish.Rest;
    }

    protected void BeginOn(Perch perch)
    {
        _on = perch;
        var side = random.Next(2) == 0 ? perch.Side : -perch.Side;
        body.Place(perch.Top, MathF.Atan2(side.X, side.Y), PetWish.Sit);
        Wish = PetWish.Sit;
    }

    // On a wall it stands along the wall. Across it, half of the body would lie in the air.
    protected void TurnAlong(Perch perch)
    {
        var looks = new Vector2(MathF.Sin(body.Heading), MathF.Cos(body.Heading));
        body.Face = body.Flat + (Vector2.Dot(looks, perch.Side) < 0 ? -perch.Side : perch.Side);
    }

    protected void BeginOutside(PetScene scene, Vector2 at)
    {
        body.Place(scene.On(at), random.NextSingle() * MathF.Tau, PetWish.Sit);
        Wish = PetWish.Sit;
    }

    /// <summary>To a place on the land. It says false when there is no way.</summary>
    protected bool GoTo(PetScene scene, Vector2 place) => Go(scene, place, [], null, null);

    /// <summary>To the fire of the home.</summary>
    protected bool GoIn(PetScene scene, PetHouse house) => _in?.Id == house.Id || Go(scene, house.Outside.Flat, house.In, house, null);

    /// <summary>Up to a wall.</summary>
    protected bool GoUp(PetScene scene, Perch perch) => _on == perch || Go(scene, perch.Start.Flat, perch.Up, null, perch);

    // From the fire or the wall down to the land, then over the land, and then up or in.
    private bool Go(PetScene scene, Vector2 to, IReadOnlyList<Spot> last, PetHouse? house, Perch? perch)
    {
        List<Spot> way = _in is { } home ? Spot.Back(home.In, home.Outside) : _on is { } wall ? Spot.Back(wall.Up, wall.Start) : [];
        var start = way.Count > 0 ? way[^1].Flat : body.Flat;
        if (scene.Way(start, to) is not { } over)
        {
            return false;
        }
        body.Way.Clear();
        body.Way.AddRange([.. way, .. over, .. last]);
        body.Face = null;
        (_in, _on) = (house, perch);
        return true;
    }
}
