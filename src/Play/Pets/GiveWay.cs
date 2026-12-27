using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>
/// A pet goes around the people, and it gets up for somebody who would step on it. People do not go around a pet: their
/// way comes from the rules, which do not know it.
/// </summary>
/// <param name="body">The body of the pet.</param>
/// <param name="kind">Its speeds.</param>
internal sealed class GiveWay(PetBody body, PetKindRow kind)
{
    private const float Air = 0.55f; // metres from the middle of a person to the middle of the pet
    private const float Aside = 0.85f;
    private const float Reach = 4.5f;
    private const float Looks = 1.5f; // seconds
    private const float LooksAtRest = 3.2f; // it must get up first
    private const float Again = 0.35f;

    private readonly Dictionary<int, Vector2> _seen = [];
    private float _waits;

    /// <summary>It goes to the side now, and it does not think of its own way.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Puts a corner into the way of the pet when somebody will be there. Only on the land: a house has no room for it.</summary>
    /// <param name="scene">What the pet knows.</param>
    /// <param name="friend">It goes behind this person, so the two know each other.</param>
    /// <param name="seconds">The time since the last picture.</param>
    public void Look(PetScene scene, int friend, float seconds)
    {
        IsBusy &= body.Goes;
        _waits -= seconds;
        var near = scene.Near ?? [];
        if (_waits <= 0 && !body.OnFloor && !(body.Goes && body.Way[0].Jump))
        {
            var own = body.Goes ? Vector2.Normalize(body.Way[0].Flat - body.Flat + new Vector2(1e-5f, 0)) * Math.Max(body.Speed, kind.Walk * 0.6f) : Vector2.Zero;
            foreach (var person in near)
            {
                if (person.Id != friend && !person.IsInside && _seen.TryGetValue(person.Id, out var before)
                    && Meets(person.Flat, (person.Flat - before) / seconds, own) is { } meets && Step(scene, meets.Place, meets.Side, own))
                {
                    _waits = Again;
                    break;
                }
            }
        }
        _seen.Clear();
        foreach (var person in near)
        {
            _seen[person.Id] = person.Flat;
        }
    }

    // Where the person is when the two come too near to each other, and the side of the pet with room, or null.
    private (Vector2 Place, Vector2 Side)? Meets(Vector2 person, Vector2 goes, Vector2 own)
    {
        var (apart, moves) = (person - body.Flat, goes - own);
        if (apart.Length() > Reach || moves.LengthSquared() < 0.01f || (!body.Goes && goes.LengthSquared() < 0.05f))
        {
            return null;
        }
        var soon = Math.Clamp(-Vector2.Dot(apart, moves) / moves.LengthSquared(), 0, body.Goes ? Looks : LooksAtRest);
        var nearest = apart + (moves * soon);

        // Somebody who goes away is no problem, also from a place that is too near.
        if (nearest.Length() > Air || soon <= 0)
        {
            return null;
        }
        var way = Vector2.Normalize(body.Goes ? own : goes);
        var across = new Vector2(-way.Y, way.X);
        return (person + (goes * soon), Vector2.Dot(across, nearest) > 0 ? -across : across);
    }

    private bool Step(PetScene scene, Vector2 person, Vector2 side, Vector2 own)
    {
        // Who goes passes beside the person. Who sits only steps out of the way.
        var way = body.Goes ? Vector2.Normalize(own) : Vector2.Zero;
        var from = body.Goes ? body.Flat + (way * Math.Max(0.4f, Vector2.Dot(person - body.Flat, way))) : body.Flat;
        foreach (var to in (ReadOnlySpan<Vector2>)[side, -side])
        {
            var place = from + (to * Aside);
            if (!scene.IsFree(place) || Vector2.Distance(place, person) < Air || !PetWay.IsStraight(body.Flat, place, scene.IsFree)
                || (body.Goes && !body.Way[0].OnFloor && !PetWay.IsStraight(place, body.Way[0].Flat, scene.IsFree)))
            {
                continue;
            }

            // The corners of the old way up to the person would bring it back.
            while (body.Way.Count > 1 && !body.Way[0].OnFloor && !body.Way[1].Jump
                && PetWay.IsStraight(place, body.Way[1].Flat, scene.IsFree)
                && (Vector2.Dot(body.Way[0].Flat - from, way) < 0.3f || Vector2.Distance(body.Way[0].Flat, person) < Aside))
            {
                body.Way.RemoveAt(0);
            }
            body.Way.Insert(0, scene.On(place));
            IsBusy = true;
            return true;
        }
        return false;
    }
}
