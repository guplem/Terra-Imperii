using Godot;

namespace Terra.Game.Buildings;

/// <summary>
/// Where the people of a home sleep and sit, and where its smoke comes out. Two people share each bed of the model, and
/// the others lie on a mat on the floor. The model has the places.
/// </summary>
internal static class HomePlaces
{
    /// <summary>From the floor to the top of a stool, in metres. The motion of sitting is made for a grown person on it.</summary>
    public const float StoolHeight = 0.42f;

    public const int InOneBed = 2;
    private const float BedHalf = 0.25f;
    private const float InTheMiddle = 0.5f;
    private const float Elbows = 0.6f;
    private const float SameFloor = 0.06f;

    // In degrees from the place of who cooks.
    private static readonly float[] AroundFire = [0, 145, 215];

    // From the top of the straw to the end of the roof: the smoke of a hut goes through the straw.
    private const float InRoof = 0.15f;

    /// <summary>The place of a sleeper. The body lies on its back, with the feet to the front of the place.</summary>
    public static Transform3D Bed(ModelPlaces places, int number)
    {
        var (bed, beds, mats) = (number / InOneBed, places.Count("Bed"), places.Count("Mat"));
        return bed >= beds && mats > 0
            ? places[$"Mat{((number - (beds * InOneBed)) % mats) + 1}"]
            : places[$"Bed{(bed % beds) + 1}"] * new Transform3D(Basis.Identity, new(number % InOneBed == 0 ? -BedHalf : BedHalf, 0, 0));
    }

    /// <summary>A stool or a bench, or null when all are taken.</summary>
    public static Transform3D? Seat(ModelPlaces places, int number) => places.TryGet($"Seat{number + 1}", out var seat) ? seat : null;

    /// <summary>
    /// The place of a person who eats when all seats are taken. Around a fire in the middle of a hut, there is room on the
    /// side of the door and behind it, between the beds. In a larger home, it is a place where somebody works.
    /// </summary>
    public static Transform3D Standing(ModelPlaces places, int number)
    {
        var first = places["Work1"];
        if (places.TryGet("Fire1", out var fire) && new Vector2(fire.Value.Origin.X, fire.Value.Origin.Z).Length() < InTheMiddle)
        {
            var around = new Transform3D(Basis.Identity, fire.Value.Origin with { Y = 0 });
            var turn = Mathf.DegToRad(AroundFire[number % AroundFire.Length]);
            return around * new Transform3D(new Basis(Vector3.Up, turn), Vector3.Zero) * around.Inverse() * first;
        }

        // A place with another height is in the yard.
        Transform3D[] inside = [.. Enumerable.Range(1, places.Count("Work")).Select(work => places[$"Work{work}"]).Where(work => Mathf.Abs(work.Origin.Y - first.Origin.Y) < SameFloor)];
        if (inside.Length == 0)
        {
            return first;
        }

        // The next ones stand beside the first ones, one on each side.
        var row = number / inside.Length;
        return inside[number % inside.Length] * new Transform3D(Basis.Identity, new((row % 2 == 0 ? -1 : 1) * ((row + 1) / 2) * Elbows, 0, 0));
    }

    /// <summary>Where the smoke of the fire comes out, on the site. A model with no such place lets it through the top of its roof.</summary>
    public static Vector3 Smoke(ModelPlaces places, float height) =>
        places.TryGet("Smoke", out var smoke) ? smoke.Value.Origin : new Vector3(0, height - InRoof, 0);
}
