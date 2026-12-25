using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>A person as a pet sees them in this picture.</summary>
/// <param name="Id">The number of the person.</param>
/// <param name="At">The place of the feet, in metres.</param>
/// <param name="IsInside">In a building, where the pet does not follow.</param>
/// <param name="IsHome">In the home of the pet.</param>
/// <param name="Goes">On the way.</param>
/// <param name="Plays">A child that plays.</param>
public readonly record struct PetPerson(int Id, Vector3 At, bool IsInside, bool IsHome, bool Goes, bool Plays)
{
    public Vector2 Flat => new(At.X, At.Z);
}

/// <summary>The home of a pet, with the ways through its door and up to its walls.</summary>
/// <param name="Id">The building.</param>
/// <param name="Outside">The ground before the door.</param>
/// <param name="In">The way from there to the place at the fire.</param>
/// <param name="Perches">Where a cat can lie in the sun, here and on the houses beside it.</param>
public sealed record PetHouse(int Id, Spot Outside, IReadOnlyList<Spot> In, IReadOnlyList<Perch> Perches);

/// <summary>What one pet knows in this picture.</summary>
/// <param name="Hour">The hour of the sky, from 0 to 24.</param>
/// <param name="House">Its home when it is ready, or null.</param>
/// <param name="Owners">The people of its family who are in the picture.</param>
/// <param name="Strangers">Those near it from other cities.</param>
/// <param name="IsFree">A pet can be at this place of the land.</param>
/// <param name="Land">The height of the land.</param>
/// <param name="Near">All people beside it. It goes around them.</param>
/// <param name="Drowns">The water is too deep to stand in here. A person swims there, and a pet does not.</param>
public sealed record PetScene(
    double Hour,
    PetHouse? House,
    IReadOnlyList<PetPerson> Owners,
    IReadOnlyList<PetPerson> Strangers,
    Func<Vector2, bool> IsFree,
    Func<Vector2, float> Land,
    IReadOnlyList<PetPerson>? Near = null,
    Func<Vector2, bool>? Drowns = null)
{
    public bool IsDeep(Vector2 at) => Drowns?.Invoke(at) ?? false;

    public Spot On(Vector2 at) => new(new(at.X, Land(at), at.Y));

    /// <summary>The way over the land as points on it, or null when there is none.</summary>
    public List<Spot>? Way(Vector2 from, Vector2 to) => PetWay.Find(from, to, IsFree)?.Select(On).ToList();
}
