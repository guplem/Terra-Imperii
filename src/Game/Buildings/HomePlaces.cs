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

    /// <summary>Where the smoke of the fire comes out, on the site. A model with no such place lets it through the top of its roof.</summary>
    public static Vector3 Smoke(ModelPlaces places, float height) =>
        places.TryGet("Smoke", out var smoke) ? smoke.Value.Origin : new Vector3(0, height - InRoof, 0);
}
