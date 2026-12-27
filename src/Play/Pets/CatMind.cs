using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>
/// The day of a cat. It goes alone. In the day it sits, washes itself and sleeps on a wall in the sun, at dusk it creeps
/// around its home, and at night it sleeps at the fire.
/// </summary>
public sealed class CatMind(PetBody body, PetKindRow kind, Random random) : PetMind(body, kind, random)
{
    private const float Far = 13; // metres from the door
    private const float Tries = 6;

    // The seconds that are left at this place, and with this wish.
    private float _stays;
    private float _holds;

    private static bool IsNight(double hour) => hour is < 5.5 or > 21.5;

    private static bool IsTwilight(double hour) => hour is < 7.4 or > 18;

    protected override void Start(PetScene scene)
    {
        _stays = 5 + (Random.NextSingle() * 40);
        if (scene.House is { } house)
        {
            if (IsNight(scene.Hour))
            {
                BeginInside(house);
            }
            else if (house.Perches.Count > 0 && !IsTwilight(scene.Hour))
            {
                BeginOn(house.Perches[Random.Next(house.Perches.Count)]);
            }
            else
            {
                BeginOutside(scene, house.Outside.Flat);
            }
        }
        else if (scene.Owners.Count > 0)
        {
            BeginOutside(scene, Around(scene, scene.Owners[0].Flat, 3) ?? scene.Owners[0].Flat);
        }
    }

    protected override void Think(PetScene scene, float seconds)
    {
        if (Body.Goes)
        {
            Wish = PetWish.Stand;
            return;
        }
        Body.Creeps = false;
        if (On is { } perch)
        {
            TurnAlong(perch);
        }
        (_stays, _holds) = (_stays - seconds, _holds - seconds);
        if (_holds <= 0)
        {
            Hold(scene.Hour);
        }
        if (_stays <= 0)
        {
            Go(scene);
        }
    }

    // What it does at one place, one thing after the other.
    private void Hold(double hour)
    {
        var any = Random.NextSingle();
        (Wish, _holds) = IsInside ? (PetWish.Rest, 60)
            : any < 0.35f ? (PetWish.Wash, 4.5f)
            : any < 0.70f || IsTwilight(hour) ? (PetWish.Sit, 5 + (Random.NextSingle() * 8))
            : (PetWish.Rest, 14 + (Random.NextSingle() * 25));
    }

    private void Go(PetScene scene)
    {
        _stays = Tries;
        if (scene.House is not { } house)
        {
            // A family without a home keeps its cat near.
            if (scene.Owners.Count > 0 && Around(scene, scene.Owners[0].Flat, 4) is { } near && Vector2.Distance(near, Body.Flat) > 2)
            {
                Pace = Vector2.Distance(near, Body.Flat) > 15 ? Kind.Trot : Kind.Walk * 0.8f;
                IsLost |= !GoTo(scene, near) && Vector2.Distance(near, Body.Flat) > 40;
            }
            return;
        }
        if (IsNight(scene.Hour))
        {
            Pace = Kind.Walk;
            if (GoIn(scene, house))
            {
                Stay(40, 60);
            }
            return;
        }
        var isTwilight = IsTwilight(scene.Hour);
        if (!isTwilight && house.Perches.Count > 0 && Random.NextSingle() < (On is null ? 0.8f : 0.25f))
        {
            Pace = Kind.Walk;
            if (GoUp(scene, house.Perches[Random.Next(house.Perches.Count)]))
            {
                Stay(45, 60);
            }
        }
        else if (Around(scene, house.Outside.Flat, Far) is { } place && GoTo(scene, place))
        {
            Pace = isTwilight ? 0.45f : Kind.Walk * 0.8f;
            Body.Creeps = isTwilight;
            Stay(isTwilight ? 4 : 14, 14);
        }
    }

    private void Stay(float least, float more) => (_stays, _holds) = (least + (Random.NextSingle() * more), 0);

    private Vector2? Around(PetScene scene, Vector2 middle, float far)
    {
        for (var i = 0; i < 12; i++)
        {
            var side = Vector2.Transform(Vector2.UnitX, Matrix3x2.CreateRotation(Random.NextSingle() * MathF.Tau));
            var place = middle + (side * far * (0.3f + (0.7f * Random.NextSingle())));
            if (scene.IsFree(place))
            {
                return place;
            }
        }
        return null;
    }
}
