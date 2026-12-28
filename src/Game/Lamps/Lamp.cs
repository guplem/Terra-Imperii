using Godot;

namespace Terra.Game.Lamps;

public enum LampKind
{
    /// <summary>A lit window. It is a flat piece of light with a size and a direction.</summary>
    Window,

    /// <summary>A small flame at a door. It lights the ground.</summary>
    Oil,

    /// <summary>A fire under the open sky. Its flames are a part of the model, so only its glow is here.</summary>
    Fire,

    /// <summary>A small flame in a room. The roof keeps its light, and <see cref="RoomLights"/> shows it in an open room.</summary>
    Room,

    /// <summary>The glow around the fire of a room. The flames are a part of the model.</summary>
    Hearth,
}

/// <summary>
/// A place that gives light at night. `Place` holds the middle and the direction: a window and a lamp look away from
/// their wall with +Z. `Size` is the width and the height of a window, or the height of a flame, in metres. `Reach` is how
/// far the light goes over the ground, and `Flicker` goes from 0 to 1.
/// </summary>
public readonly record struct Lamp(LampKind Kind, Transform3D Place, Vector2 Size, Color Color, float Strength, float Reach, float Flicker)
{
    private const float Flame = 0.15f;
    private const string Digits = "0123456789";

    private static readonly Color OfWindow = new("ffb14e");
    private static readonly Color OfWarmWindow = new("ff9a3a");
    private static readonly Color OfOil = new("ffa544");
    private static readonly Color OfFire = new("ff8f38");

    /// <summary>The fire in the middle of a feast. It is larger than the one of a yard, so its light reaches all rings of people.</summary>
    public static Lamp OfFeast(Vector3 place, float power) => new(LampKind.Fire, new(Basis.Identity, place + (Vector3.Up * 0.4f)), Vector2.One * 0.5f, OfFire, power, 10, 0.4f);

    /// <summary>
    /// The lights of a building. The markers of its model say where they are: a building with no lamp has no light, so no
    /// flame hangs in the air.
    /// </summary>
    /// <param name="markers">The markers of the model.</param>
    /// <param name="building">The place of the building in the world.</param>
    /// <param name="burning">How strong its fire burns, from 0 to 1. A fire makes the windows of a home warmer, and their light moves.</param>
    public static IEnumerable<Lamp> OfBuilding(IEnumerable<KeyValuePair<string, Transform3D>> markers, Transform3D building, float burning)
    {
        // Workers come and go all the time. A window that follows them would paint the light of the whole land again and again.
        var all = markers.ToArray();
        var warm = all.Any(item => item.Key == "Bed1") ? burning : 0;
        foreach (var (name, marker) in all)
        {
            var place = building * marker;
            var straight = new Transform3D(place.Basis.Orthonormalized(), place.Origin);

            // The marker is at the foot of the flame.
            var flame = straight with { Origin = place.Origin + (Vector3.Up * Flame * 0.6f) };
            var hole = marker.Basis.Scale;
            switch (name.TrimEnd(Digits.ToCharArray()))
            {
                case "Window":
                    yield return new(LampKind.Window, straight, new(hole.X, hole.Y), OfWindow.Lerp(OfWarmWindow, warm), Mathf.Lerp(0.42f, 0.55f, warm), 4.6f, Mathf.Lerp(0.08f, 0.3f, warm));
                    break;
                case "Lamp":
                    yield return new(LampKind.Oil, flame, Vector2.One * Flame, OfOil, 0.85f, 6.2f, 0.3f);
                    break;
                case "RoomLamp":
                    yield return new(LampKind.Room, flame, Vector2.One * Flame * 0.8f, OfOil, 0.7f, 2.6f, 0.2f);
                    break;
                case "Fire" when burning > 0:
                    yield return new(LampKind.Hearth, straight, Vector2.One * 0.3f, OfFire, 0.8f * burning, 3.4f, 0.4f);
                    break;
                case "YardFire" when burning > 0:
                    yield return new(LampKind.Fire, straight, Vector2.One * 0.3f, OfFire, 0.9f * burning, 6.2f, 0.4f);
                    break;
            }
        }
    }

    /// <summary>A number from 0 to 1 that says when this lamp lights up in the evening. It stays the same for a place.</summary>
    internal float Turn
    {
        get
        {
            var any = Mathf.Abs(Mathf.Sin((Place.Origin.X * 12.9898f) + (Place.Origin.Z * 78.233f)) * 43758.547f);
            return any - Mathf.Floor(any);
        }
    }
}
