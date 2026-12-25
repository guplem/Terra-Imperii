using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>
/// The day of a dog. It goes with somebody of its family, some steps behind on the same way. So it never needs to look
/// for a door or a bridge. Where the person works, it waits. It lies at the door when all are at home, and at night it
/// sleeps at the fire.
/// </summary>
public sealed class DogMind(PetBody body, PetKindRow kind, Random random) : PetMind(body, kind, random)
{
    // Metres.
    private const float Crumb = 0.3f;
    private const float Behind = 1.3f;
    private const float Beside = 1.1f;
    private const float Close = 1.5f;
    private const float Gap = 2.5f;
    private const float Lost = 70;
    private const float Leaves = 45;
    private const float Sees = 9;

    // Seconds.
    private const float Thinks = 0.7f;
    private const float Greets = 2.4f;
    private const float Barks = 3;
    private const float Forgets = 45;

    // The last steps of the friend, which the dog does not follow yet.
    private readonly List<Spot> _held = [];
    private readonly Dictionary<int, double> _near = [];
    private Vector2? _last;
    private int _friend;
    private float _still;
    private float _thinks;
    private float _isHome;
    private double _now;
    private (PetWish Wish, Vector2 Face, double Until) _says;
    private double _barkedAt = -Forgets;

    /// <summary>The person that it goes with, or 0.</summary>
    public int Friend => _friend;

    protected override int Leader => _friend;

    private static bool IsNight(double hour) => hour is < 6.5 or > 20;

    protected override void Start(PetScene scene)
    {
        Leave();
        if (FriendOf(scene) is { } friend)
        {
            _friend = friend.Id;
            _last = friend.Flat;
            var side = Enumerable.Range(0, 8).Select(i => friend.Flat + (Vector2.Transform(Vector2.UnitX, Matrix3x2.CreateRotation(i * MathF.PI / 4)) * Behind)).Where(scene.IsFree).Cast<Vector2?>().FirstOrDefault();
            BeginOutside(scene, side ?? friend.Flat);
        }
        else if (scene.House is { } house)
        {
            if (IsNight(scene.Hour))
            {
                BeginInside(house);
            }
            else
            {
                BeginOutside(scene, house.Outside.Flat);
            }
        }
        else if (scene.Owners.Count > 0)
        {
            BeginOutside(scene, scene.Owners[0].Flat);
        }
    }

    protected override void Think(PetScene scene, float seconds)
    {
        (_now, _thinks) = (_now + seconds, _thinks - seconds);
        _still = Body.Goes ? 0 : _still + seconds;
        var friend = scene.Owners.FirstOrDefault(person => person.Id == _friend);
        if (_friend != 0 && friend.Id == 0)
        {
            Leave();
        }
        if (_friend != 0)
        {
            Follow(scene, friend, seconds);
        }
        if (_thinks <= 0)
        {
            _thinks = Thinks;
            Choose(scene);
            Look(scene);
        }
        if (_now < _says.Until && !Body.Goes)
        {
            (Wish, Body.Face) = (_says.Wish, _says.Face);
            return;
        }
        Wish = _still < 2 ? PetWish.Stand : _still < 16 && !IsInside ? PetWish.Sit : PetWish.Rest;
        Body.Face = !IsInside && _friend != 0 && _still < 16 ? friend.Flat : null;
    }

    private void Leave()
    {
        (_friend, _last, _isHome) = (0, null, 0);
        _held.Clear();
    }

    // Each friend of a day is another one, but on two computers it is the same.
    private static PetPerson? FriendOf(PetScene scene, Vector2? near = null)
    {
        foreach (var person in scene.Owners)
        {
            if (!person.IsInside && !scene.IsDeep(person.Flat) && (near is not { } at || Vector2.Distance(at, person.Flat) < Leaves))
            {
                return person;
            }
        }
        return null;
    }

    private void Choose(PetScene scene)
    {
        if (_friend == 0)
        {
            if (!(IsNight(scene.Hour) && IsInside) && FriendOf(scene, scene.House is null ? null : Body.Flat) is { } next)
            {
                Join(scene, next);
            }
            else if (scene.House is { } house && !IsInside && !Body.Goes && IsNight(scene.Hour))
            {
                Pace = Kind.Walk;
                IsLost |= !GoIn(scene, house);
            }
            return;
        }

        // A child that plays is more fun than somebody who works.
        if (_still > 4 && Random.NextSingle() < 0.08f && scene.Owners.FirstOrDefault(person => person is { Plays: true, IsInside: false } && !scene.IsDeep(person.Flat) && Vector2.Distance(person.Flat, Body.Flat) < 25) is { Id: > 0 } child && child.Id != _friend)
        {
            Join(scene, child);
        }
    }

    private void Join(PetScene scene, PetPerson friend)
    {
        Leave();
        if (!GoTo(scene, scene.IsFree(friend.Flat) ? friend.Flat : Edge(scene, friend.Flat)))
        {
            IsLost = Vector2.Distance(Body.Flat, friend.Flat) > Beside * 3;
            return;
        }
        (_friend, _last) = (friend.Id, friend.Flat);

        // It stops before the feet of the friend.
        Shorten(Beside);
    }

    // Who works in a field has the dog at its edge, on the side where the dog comes from.
    private Vector2 Edge(PetScene scene, Vector2 friend)
    {
        var far = Vector2.Distance(friend, Body.Flat);
        for (var at = Crumb; at < far; at += Crumb)
        {
            var place = Vector2.Lerp(friend, Body.Flat, at / far);
            if (scene.IsFree(place))
            {
                return place;
            }
        }
        return Body.Flat;
    }

    // The way of the friend becomes the way of the dog, without the last steps.
    private void Follow(PetScene scene, PetPerson friend, float seconds)
    {
        _isHome = friend.IsHome ? _isHome + seconds : 0;
        if (_isHome > 3)
        {
            Leave();
            if (scene.House is { } house && IsNight(scene.Hour))
            {
                Pace = Kind.Walk;
                IsLost |= !GoIn(scene, house);
            }
            return;
        }
        if (friend.IsInside)
        {
            return;
        }
        if (scene.IsDeep(friend.Flat))
        {
            // The friend swims. The dog goes on to the bank and waits there. From the other bank, it looks for a way around.
            Body.Way.AddRange(_held);
            _held.Clear();
            _last ??= friend.Flat;
            Pace = Math.Clamp(Body.Rest * 1.1f, Kind.Walk * 0.9f, Kind.Trot * 2);
            return;
        }
        var last = _last ?? Body.Flat;
        var made = Vector2.Distance(last, friend.Flat);
        if (made > Gap)
        {
            // The friend came out at another side, or the picture began again.
            Join(scene, friend);
            return;
        }
        if (made > Crumb)
        {
            _held.Add(scene.On(friend.Flat));
            _last = friend.Flat;
        }
        while (_held.Count > (int)(Behind / Crumb))
        {
            if (Body.Way.Count == 0 && Vector2.Distance(_held[0].Flat, Body.Flat) > Gap)
            {
                Join(scene, friend);
                return;
            }
            Body.Way.Add(_held[0]);
            _held.RemoveAt(0);
        }
        var apart = Vector2.Distance(friend.Flat, Body.Flat);
        if (apart < Beside * 0.8f && Body.Rest > Beside)
        {
            // The friend came back to the dog.
            Body.Way.Clear();
            _held.Clear();
        }
        else if (apart < Close && friend.Goes && !Body.Goes && apart < Vector2.Distance(last, Body.Flat) - 0.01f)
        {
            StepAside(scene, friend);
        }
        IsLost |= apart > Lost;
        Pace = Math.Clamp(Body.Rest * 1.1f, Kind.Walk * 0.9f, Kind.Trot * 2);
    }

    // The dog stands where the friend wants to go.
    private void StepAside(PetScene scene, PetPerson friend)
    {
        var way = _held.Count > 1 ? _held[^1].Flat - _held[^2].Flat : Body.Flat - friend.Flat;
        var side = Vector2.Normalize(way.LengthSquared() > 1e-6f ? new(-way.Y, way.X) : Vector2.UnitX);
        side = Vector2.Dot(side, Body.Flat - friend.Flat) < 0 ? -side : side;
        foreach (var place in (ReadOnlySpan<Vector2>)[Body.Flat + side, Body.Flat - (side * 1.6f)])
        {
            if (scene.IsFree(place))
            {
                Body.Way.Add(scene.On(place));
                return;
            }
        }
    }

    private void Shorten(float by)
    {
        while (Body.Way.Count > 0 && by > 0)
        {
            var from = Body.Way.Count > 1 ? Body.Way[^2] : new Spot(Body.At, Body.OnFloor);
            var far = Vector2.Distance(from.Flat, Body.Way[^1].Flat);
            if (far > by)
            {
                Body.Way[^1] = Body.Way[^1] with { At = Vector3.Lerp(Body.Way[^1].At, from.At, by / far) };
                return;
            }
            by -= far;
            Body.Way.RemoveAt(Body.Way.Count - 1);
        }
    }

    // It greets somebody of the family who was away, and it barks at a stranger.
    private void Look(PetScene scene)
    {
        foreach (var person in scene.Owners)
        {
            if (person.IsInside || Vector2.Distance(person.Flat, Body.Flat) > 2.6f)
            {
                continue;
            }
            if (_near.TryGetValue(person.Id, out var seen) && _now - seen > Forgets && !Body.Goes && !IsInside)
            {
                _says = (PetWish.Greet, person.Flat, _now + Greets);
            }
            _near[person.Id] = _now;
        }
        if (!Body.Goes && !IsInside && _now - _barkedAt > Forgets && _now > _says.Until
            && scene.Strangers.FirstOrDefault(person => Vector2.Distance(person.Flat, Body.Flat) < Sees) is { Id: > 0 } stranger)
        {
            (_says, _barkedAt) = ((PetWish.Bark, stranger.Flat, _now + Barks), _now);
        }
    }
}
