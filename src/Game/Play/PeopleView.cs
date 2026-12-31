using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.Goods;
using Terra.Game.People;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Fights;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Play.Work;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>
/// Turns the people of the rules into the people of the picture: the place between two ticks, the side to look at, and the motion.
/// A worker in a building goes to a work place of the model, because the rules only know that the person is inside.
/// </summary>
internal sealed partial class PeopleView(GameClock clock, LandView land, CityView city, Crowd crowd, FightView fights)
{
    private const float TurnSpeed = 9;
    private const float ShiftSpeed = 3.2f;

    // A body slides over a shorter way. For a longer one, the feet walk.
    private const float Slide = 0.35f;

    // A body that lies is long, and a turn puts it through a wall. So a person lies down only when the feet are at the end
    // of the bed, and gets up before the first turn.
    private const float LiesWithin = 0.15f;
    private const float RiseSeconds = 0.3f;
    private const double SettleSeconds = 0.3;
    private double _settles;

    // Another person can be faster, so a body never slides back to a place that it left.
    private readonly Dictionary<int, ShownBody> _bodies = [];
    private readonly Strokes _strokes = new(land, city, crowd);
    private readonly WorkSpots _spots = new(clock);
    private readonly SiteWays _ways = new(city);
    private readonly DeckWays _deckWays = new(city);
    private readonly List<PersonView> _figures = [];
    private readonly List<(Blow Blow, Vector3 Feet)> _blows = [];
    private readonly HomePeople _homes = new(clock, city);
    private readonly VisitorView _visitors = new(clock, city);
    private readonly StrangerFade _strangers = new(clock.Shown);

    /// <summary>The models of the people, for a second crowd.</summary>
    public PeopleModels Models => crowd.Models;

    /// <summary>The figures of the last picture, for the pointer and the marks.</summary>
    public IReadOnlyList<PersonView> Figures => _figures;

    /// <summary>How much of a person shows near the camera, from 0 to 1.</summary>
    public float ShownOf(int person) => crowd.ShownOf(person);

    /// <summary>The body that the player leads, or null. It is where the player wants it, not where the rules are.</summary>
    public LedBody? Led { get; set; }

    /// <summary>The camera is with one of the people, or on the way. It is out of the head, or at the eyes.</summary>
    public (bool Near, bool Behind) Camera { get; set; }

    /// <summary>A blow of a tool that the player can hear.</summary>
    public event Action<Blow, Vector3>? Struck;

    /// <summary>
    /// A person did some work since the last picture. The numbers are the seconds of the motion before and now. The sounds
    /// follow it.
    /// </summary>
    public event Action<Entity, Move, double, double, Vector3>? Worked;

    public Feast Feast { get; } = new();

    /// <summary>The calm walks behind a menu, and how many ticks the rules went since then.</summary>
    public (CalmWalk Ways, double Ticks)? Walks { get; set; }

    /// <summary>The rules lead the people again. For a moment, some of them end what they did with their arms.</summary>
    public void EndCalm() => _settles = SettleSeconds;

    public void Show(double delta)
    {
        _settles -= delta;
        Feast.Pass(clock.IsPaused ? 0 : delta);
        var world = clock.Shown;
        var step = (float)delta;
        var speed = clock.IsPaused ? 0 : clock.Speed;
        _figures.Clear();

        // The crowd draws one picture behind, so a blow of the last picture is on the screen now.
        _blows.ForEach(blow => Struck?.Invoke(blow.Blow, blow.Feet));
        _blows.Clear();
        _homes.Share();
        _visitors.Read();
        FindCarts();
        foreach (var (person, citizen) in world.All<Citizen>())
        {
            if (!_bodies.TryGetValue(person.Id, out var body))
            {
                _bodies[person.Id] = body = new() { Direction = person.Id * 2.4f };
            }
            var figure = Draw(person, citizen, body, step, speed) with { Shown = body.Shown = _strangers.Of(world, person, body.Shown, step * speed) };
            _figures.Add(figure);
            fights.Remember(person, figure);
        }
        _strangers.EndPicture();

        // The clock already moves the people smoothly between two ticks, also when a tick is slow. So the crowd gets the
        // place of this picture, and a "tick" of the crowd is one picture.
        (crowd.Speed, crowd.TickSeconds) = (speed, Mathf.Max(0.0001f, step * speed));
        crowd.AtEyes = Led is { IsAtEyes: true } led ? led.Person : 0;
        crowd.Led = Led?.Person ?? 0;
        (crowd.IsNear, crowd.IsBehind) = Camera;
        crowd.Show(fights.WithTheDead(_figures, crowd.GetViewport().GetCamera3D()));
        if (_bodies.Count > _figures.Count)
        {
            foreach (var gone in _bodies.Keys.Where(id => !world.Has<Citizen>(new(id))).ToList())
            {
                _bodies.Remove(gone);
                _ways.Forget(gone);
                _strokes.Leave(gone);
                _spots.Leave(gone);
                _deckWays.Forget(gone);
            }
        }
    }

    /// <summary>Where the body that the player leads stands for this action, or null when any place is good.</summary>
    public Vector2? StandFor(Act act, Vector2 from, bool isAtEyes) => _strokes.For(act, from, HeightOf(Led?.Person ?? 0), isAtEyes, Motions.HasNo(clock.Shown, Led?.Person ?? 0, ToolUse.Axe)) is { } stance
        ? new(stance.Place.X, stance.Place.Y)
        : null;

    /// <summary>Where the rules have a person at this picture, in metres.</summary>
    public Vector2 PlaceOf(Entity person)
    {
        var now = Metres(clock.Shown.Get<Position>(person));
        return clock.Before.TryGet<Position>(person, out var old) ? Metres(old).Lerp(now, clock.Blend) : now;
    }

    private PersonView Draw(Entity person, Citizen citizen, ShownBody body, float step, int speed)
    {
        var world = clock.Shown;
        var now = Metres(world.Get<Position>(person));
        var before = clock.Before.TryGet<Position>(person, out var old) ? Metres(old) : now;
        var place = before.Lerp(now, clock.Blend);
        var pace = (now - before).Length() * Terra.Sim.Core.World.TicksPerSecond;
        world.TryGet<Doing>(person, out var doing);
        var led = Led is { } mine && mine.Person == person.Id ? mine : (LedBody?)null;
        if (led is { } own)
        {
            // The way of this picture, in the same form as the way between two ticks.
            (now, before, place, pace) = (own.Place, own.Place - own.Speed, own.Place, own.Speed.Length());
        }
        if (led is null && !_carts.ContainsKey(person.Id) && Walks is { } calm && calm.Ways.Of(person.Id, calm.Ticks, new(place.X, place.Y)) is { } at)
        {
            var calmly = new Vector2(at.X, at.Y);
            var from = body.Calm ?? calmly;
            (now, before, place, pace) = (calmly, from, calmly, step > 0 ? (calmly - from).Length() / step : 0);
            body.Calm = calmly;
        }
        else
        {
            if (body.Calm is { } shown && led is null)
            {
                // The player gave an order, so the person walks from the shown place to the one of the rules.
                body.Shift = shown - place;
            }
            body.Calm = null;
        }
        var does = pace > 0.05f ? null : led?.Does;
        var pose = fights.Pose(person, place, led?.Speed ?? ((now - before) * Terra.Sim.Core.World.TicksPerSecond));
        doing = does is null ? body.Nap.Follow(doing, world.Now, pace > 0.05f) : null;
        // Who runs out of bed stands up first, as before any other way.
        var isUp = led is not null || (body.Motion != Move.Sleep && body.Rise <= 0);
        if (pose is { } fight && isUp && !Swimmer.Is(world, person, led is null ? null : new((int)(place.X * 1000), (int)(place.Y * 1000)), led is not null && _deckWays.HighOf(person.Id, place) is not null) && !_carts.ContainsKey(person.Id) && doing?.Act.Deed is not (Deed.Train or Deed.Sleep))
        {
            return Fight(person, citizen, body, fight, place, led?.Speed ?? (now - before), step * Math.Max(1, speed), led);
        }
        var deed = doing is { } work ? DigWork.Seen(world, work.Act) : Deed.Wait;
        var home = pace > 0.05f || does is not null ? null : _homes.Place(person, doing?.Act, now, led is not null);
        var motion = pace > 0.05f ? Move.Walk : does ?? home?.Motion ?? (doing is { } seen ? DigWork.MotionOf(world, person, seen.Act) : Move.Idle);

        if ((clock.IsHeld || _settles > 0) && motion is Move.Take or Move.Put or Move.Sow or Move.Harvest or Move.Gather)
        {
            // These motions follow the ticks of the rules, so they would stand still in the middle.
            motion = Move.Idle;
        }
        var thrown = motion is Move.Idle or Move.Throw ? ThrowOf(world, clock.Blend, person, doing) : null;
        motion = thrown is null ? motion : Move.Throw;
        var pulls = _carts.TryGetValue(person.Id, out var cart);
        if (pulls && motion is Move.Walk or Move.Idle)
        {
            motion = _teams.ContainsKey(person.Id) ? motion == Move.Walk ? Move.Lead : Move.HoldRope : motion == Move.Walk ? Move.Pull : Move.HoldPoles;
        }
        var feast = led is null && home is null && motion is not (Move.Walk or Move.Sleep) ? Feast.From(now) : null;
        if (doing?.Act.Deed is not (Deed.Build or Deed.Demolish))
        {
            _strokes.Leave(person.Id);
        }
        if (doing?.Act.Deed is not (Deed.Take or Deed.Put or Deed.Wait))
        {
            _spots.Leave(person.Id);
        }

        Vector2? face = pace > 0.05f ? now - before : null;
        var goal = Vector2.Zero;
        var high = land.FloorAt(place.X, place.Y);
        if (home is { Spot: var seat })
        {
            goal = new Vector2(seat.Origin.X, seat.Origin.Z) - place;
            face = new(seat.Basis.Z.X, seat.Basis.Z.Z);
            // The short legs of a child do not come to the floor, so the body is as high as the stool.
            var small = motion is Move.Sit or Move.Eat ? 1 - Mathf.Min(1, HeightOf(person.Id) / Person.ModelHeight) : 0;
            high = Mathf.Max(high, seat.Origin.Y) + (HomePlaces.StoolHeight * small);
        }
        else if (deed < Deed.Browse && doing != null && motion != Move.Walk && PlaceOf(doing.Act, now) is { } view)
        {
            var spot = view.Transform * (Swing.Seconds(motion) > 0
                ? _strokes.At(view, motion, motion == Move.Hammer ? person.Id : _spots.NumberOf(person, new(doing.Act.Target)), doing.Act.Target, HeightOf(person.Id), led is { IsAtEyes: true })
                : _spots.Of(view, person, doing.Act));
            goal = new Vector2(spot.Origin.X, spot.Origin.Z) - place;
            var look = spot.Basis.Z;
            face = new(look.X, look.Z);
            high = Mathf.Max(high, spot.Origin.Y);
        }
        else if (doing != null && deed == Deed.Chop && motion != Move.Walk && StanceOf(person, doing.Act, place, led) is { } stance)
        {
            goal = new Vector2(stance.Place.X, stance.Place.Y) - place;
            face = new(Mathf.Sin(stance.Direction), Mathf.Cos(stance.Direction));
        }
        else if (Under(now) is { } floor)
        {
            high = Mathf.Max(high, floor);
        }
        else if (deed == Deed.Herd && motion != Move.Walk && world.TryGet<Terra.Sim.Herding.Flock>(new(doing!.Act.Target), out var flock))
        {
            face = Metres(flock.At) - place;
        }
        else if (thrown is { } aim)
        {
            face = aim.At - place;
        }
        else if (doing is { Act.Target: > 0 } && motion != Move.Walk && world.TryGet<Position>(new(doing.Act.Target), out var target))
        {
            face = Metres(target) - place;
        }

        if (motion == Move.Idle && MessengerWords.IsWaiting(world, person.Id) && DoorAt(now) is { } door)
        {
            // The messenger looks from the door to the people, and not at the wall.
            face = door;
        }
        if (led is { Direction: { } side } && (motion == Move.Walk || face is null))
        {
            face = new(Mathf.Sin(side), Mathf.Cos(side));
        }

        var isNew = body.Look is null;
        var leavesBed = motion != Move.Sleep || (!isNew && body.Shift.DistanceTo(goal) > 0.01f);
        body.Rise = body.Motion == Move.Sleep && leavesBed && led is null ? RiseSeconds : body.Rise - (step * speed);
        if (body.Rise > 0)
        {
            (goal, face) = (body.Shift, null);
            motion = motion == Move.Walk ? Move.Walk : Move.Idle;
        }
        if (motion is Move.Pull or Move.HoldPoles or Move.Lead or Move.HoldRope)
        {
            // The hands are on the poles or on the rope, so the body looks where the cart does.
            face = cart;
        }
        Transport.Porter? porter = led is null && pulls && _teams.TryGetValue(person.Id, out var team) ? Transport.Porter.Of(world, person, team, Moment) : null;
        var builder = _deckWays.Of(
            person.Id, led is not null, motion == Move.Hammer ? doing?.Act.Target ?? 0 : 0, body.At ?? place, place, motion == Move.Idle, body.Motion == Move.Walk, HeightOf(person.Id) / Person.ModelHeight, step * speed);
        if (builder is { } figure)
        {
            (body.Shift, high, motion, pace, face) = (figure.Place - place, figure.High ?? land.FloorAt(figure.Place.X, figure.Place.Y), figure.Motion, figure.Pace, figure.Face);
            goal = body.Shift;
        }
        var pastime = body.Rise <= 0 && led is null && builder is null && !(deed == Deed.Play && pace > 0.05f) ? _visitors.Show(person, doing?.Act, place, step * speed, isNew) : null;
        var isAround = body.Rise <= 0 && led is null && home is null && builder is null && pastime is null && !pulls && _ways.Start(person.Id, motion, doing?.Act.Target ?? 0, now);
        if (isAround)
        {
            var from = body.At ?? (motion == Move.Hammer ? place + goal : _ways.Beside(person.Id, place));
            var far = (ShiftSpeed + pace) * step * speed;
            var rules = motion is Move.Put or Move.Take ? _ways.Aside(person.Id, place, _spots.StoreNumber(person.Id, doing!.Act.Target)) : place;
            var next = _ways.Next(person.Id, from, motion == Move.Hammer ? place + goal : rules, motion == Move.Hammer ? face : null, far);
            var made = next - from;

            // Legs move only when the body does. A pause keeps the last picture.
            var goes = far > 0 ? made.LengthSquared() > 1e-6f * far : body.Motion == Move.Walk;
            body.Shift = next - place;
            if (goes)
            {
                (motion, pace, face) = far > 0 ? (Move.Walk, made.Length() / (step * speed), made) : (Move.Walk, pace, (Vector2?)null);
            }
            else if (motion != Move.Hammer)
            {
                (motion, face) = motion is Move.Put or Move.Take ? (motion, place - next) : (Move.Idle, (Vector2?)null);
                high = body.High ?? high;
            }
        }
        else if (pastime is { } free)
        {
            _ways.Forget(person.Id);
            (motion, face, pace) = (free.Motion, free.Face ?? face, free.Pace);
            body.Shift = goal = free.At - place;
            high = free.High ?? land.FloorAt(free.At.X, free.At.Y);
        }
        else if (porter is { } haul)
        {
            motion = Carry(body, haul, step * speed, ref face, ref pace);
            goal = body.Shift;
        }
        else if (builder is null)
        {
            goal = home is null && led is null && !pulls && goal == Vector2.Zero && motion is Move.Walk or Move.Idle ? BesideCarts(person.Id, place) : goal;
            body.Shift = isNew ? goal : body.Shift.MoveToward(goal, ShiftSpeed * step * Math.Max(1, speed));
        }
        if (!isAround && body.Shift.DistanceTo(goal) > (Swing.Seconds(motion) > 0 || pulls ? Slide : 0) && (pulls || motion is not Move.Walk))
        {
            // On the way to the work place, inside the building.
            (motion, face) = (Move.Walk, goal - body.Shift);
            pace = ShiftSpeed;
        }
        if (feast is { } toFeast && motion != Move.Walk)
        {
            // Only the picture changes: a builder keeps the place at the wall.
            (motion, face) = (Move.Cheer, toFeast);
        }
        place += body.Shift;
        body.At = place;
        var deck = led is not null ? _deckWays.HighOf(person.Id, place) : null;
        high = isAround && motion == Move.Walk ? land.FloorAt(place.X, place.Y) : deck ?? high;
        if (Afloat(person, body, place, led is not null, deck is not null || builder?.High is not null) is { } afloat)
        {
            (high, motion) = (afloat, pace > 0.05f ? Move.Swim : Move.Tread);
        }
        body.High = body.High is { } last ? Mathf.MoveToward(last, high, 4 * step * Math.Max(1, speed)) : high;
        if (face is { } way && way.LengthSquared() > 0.0001f)
        {
            var wanted = Mathf.Atan2(way.X, way.Y);
            body.Direction = isNew ? wanted : Mathf.LerpAngle(body.Direction, wanted, 1 - Mathf.Exp(-TurnSpeed * step * Math.Max(1, speed)));
            if (motion == Move.Sleep && home is not null && Math.Abs(Mathf.AngleDifference(body.Direction, wanted)) > LiesWithin)
            {
                motion = Move.Idle;
            }
        }
        var turned = builder is { Beat: { } strokes } ? strokes * Math.Max(Swing.Seconds(motion), 0.01f) : Swing.InAction(motion, doing, world.Now - 1 + clock.Blend, SoftNoise.Hash(person.Id, 2, 350));
        Advance(person, body, motion, motion is Move.Walk or Move.Pull or Move.Lead or Move.Swim ? pace : 1, step * speed, turned, new(place.X, body.High.Value, place.Y), led is { IsAtEyes: true });

        var clothes = LookOf(person, citizen, body);
        var hands = world.Get<Hands>(person);
        Soak(person, body, step * speed);
        var load = body.Swims ? Load.None : builder is { } carrier ? carrier.Load : LoadOf(person, doing?.Act, motion, pulls);
        load = GameOf(world, person, load);
        load = porter is { Has: false } ? Load.None : porter is not null ? Motions.LoadOf(doing!.Act.Good, Culture.OfThing(world, person)) : load;
        float? progress = porter is not null ? porter.Value.Beat : builder is not null ? builder.Value.Beat : motion == Move.Throw ? thrown?.Progress : motion is Move.Take or Move.Put && doing is { Until: > 0 }
            ? Mathf.Clamp((world.Now - 1 + clock.Blend - doing.Since) / (doing.Until - doing.Since), 0, 1)
            : Swing.Cycle(motion) is var beat and > 0 ? body.Progress / beat : null;
        return new(
            person.Id, new(place.X, body.High.Value, place.Y), body.Direction, clothes,
            motion == Move.Ready ? Held.MotionOf(pose!.Value.Move) : motion, motion == Move.Ready ? pose!.Value.Progress : progress, deed == Deed.Eat && motion != Move.Walk ? Tool.Bread : Motions.ToolOf(world, person, motion == Move.Hoe && deed is Deed.Build or Deed.Demolish ? Move.Hammer : motion), motion == Move.Sow ? Load.Basket : load, Held.LeftOf(world, person, hands), WetTo: body.Wet.To, Wetness: body.Wet.Share, IsToolInBelt: load is Load.Log or Load.Block && hands.HasToolInBelt);
    }

    private void Advance(Entity person, ShownBody body, Move motion, float pace, float step, float? turned, Vector3 place, bool isAtEyes)
    {
        if (motion != body.Motion)
        {
            (body.Motion, body.Progress) = (motion, motion is Move.Walk or Move.Pull or Move.Lead ? 0 : turned ?? SoftNoise.Hash(person.Id, 2, 350) * 0.4f);
        }
        var before = body.Progress;
        body.Progress = turned ?? body.Progress + (pace * step);
        if (Swing.Seconds(motion) is var beat and > 0 && Mathf.Floor(before / beat) != Mathf.Floor(body.Progress / beat))
        {
            _blows.Add((new(person.Id, motion, _strokes.Edge(motion, place, body.Direction, HeightOf(person.Id), isAtEyes, motion == Move.Hammer && Motions.HasStone(clock.Shown, person)), body.Direction), place));
        }
        Worked?.Invoke(person, motion, before, body.Progress, place);
    }

    // Two people at one tree do not stand in each other. The player chooses the own side.
    private Stance? StanceOf(Entity person, Act act, Vector2 from, LedBody? led)
    {
        if (led is null && clock.Shown.TryGet<Position>(new(act.Target), out var tree))
        {
            var middle = Metres(tree);
            from = middle + (from - middle).Rotated((SoftNoise.Hash(person.Id, act.Target, 353) - 0.5f) * 1.6f);
        }
        return _strokes.For(act, from, HeightOf(person.Id), led is { IsAtEyes: true }, Motions.HasNo(clock.Shown, person.Id, ToolUse.Axe));
    }

    internal float HeightOf(int person) => _bodies.GetValueOrDefault(person)?.Look?.Height ?? 1.7f;

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);
}
