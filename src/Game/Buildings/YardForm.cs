using Godot;

namespace Terra.Game.Buildings;

/// <summary>
/// The form of the ground that belongs to one kind of building, on its site: around its yard, around each thing that stands
/// on the ground, and around the goods. <see cref="SiteGround"/> makes the ground of one building with it.
/// </summary>
internal sealed class YardForm
{
    // The earth goes on a little after the last thing that stands on it, and its edge is not even.
    private const float Edge = 0.16f;
    private const float Uneven = 0.14f;

    // Metres from one point of the outline to the next one.
    private const float Step = 1.1f;

    // The edge stones of a base lie outside of the things.
    private const float Stones = 0.22f;

    private readonly float[] _turns;

    /// <param name="feet">The places on the site that need ground below them. Y is south.</param>
    public YardForm(IEnumerable<Vector2> feet)
    {
        var line = Around(feet);
        var low = line.Aggregate((one, other) => one.Min(other));
        var high = line.Aggregate((one, other) => one.Max(other));
        Square = new Rect2(low, high - low).Grow(Stones);
        Middle = Square.GetCenter();
        Rim = [.. line.SelectMany((from, i) => Between(from, line[(i + 1) % line.Count]))
            .Select((place, i) => place + (Middle.DirectionTo(place) * (Edge + (Land.SoftNoise.Hash(i, 5, 431) * Uneven))))
            .OrderBy(place => (place - Middle).Angle())];
        _turns = [.. Rim.Select(place => (place - Middle).Angle())];
    }

    /// <summary>The middle of the ground.</summary>
    public Vector2 Middle { get; }

    /// <summary>The edge of the trodden earth, sorted by the angle around the middle.</summary>
    public IReadOnlyList<Vector2> Rim { get; }

    /// <summary>The straight base of stone for the same things.</summary>
    public Rect2 Square { get; }

    /// <summary>How far a place is outside of the rim, in metres, on the line from the middle. It is negative inside.</summary>
    /// <param name="at">A place on the site.</param>
    /// <param name="near">The number of the point of the rim before the place.</param>
    /// <param name="share">The part of the way from that point to the next one.</param>
    public float Outside(Vector2 at, out int near, out float share)
    {
        var way = at - Middle;
        var found = Array.BinarySearch(_turns, way.Angle());
        near = ((found >= 0 ? found : ~found - 1) + Rim.Count) % Rim.Count;
        var (from, along) = (Rim[near] - Middle, Rim[(near + 1) % Rim.Count] - Rim[near]);

        // The place where the line from the middle meets this side of the rim.
        var across = way.Cross(along);
        share = Mathf.Abs(across) < 1e-6f ? 0 : Mathf.Clamp(from.Cross(way) / across, 0, 1);
        return way.Length() - (from + (along * share)).Length();
    }

    /// <summary>The color of a yard that is no earth, such as the bare rock of a quarry.</summary>
    public Color? Tone { get; init; }

    public bool Holds(Vector2 at) => Outside(at, out _, out _) <= 0;

    private static IEnumerable<Vector2> Between(Vector2 from, Vector2 to)
    {
        var count = Mathf.Max(1, Mathf.RoundToInt(from.DistanceTo(to) / Step));
        return Enumerable.Range(0, count).Select(i => from.Lerp(to, (float)i / count));
    }

    // The convex outline, without corners that nobody sees.
    private static List<Vector2> Around(IEnumerable<Vector2> feet)
    {
        var sorted = feet.Distinct().OrderBy(place => place.X).ThenBy(place => place.Y).ToList();
        List<Vector2> Side(IEnumerable<Vector2> line)
        {
            List<Vector2> side = [];
            foreach (var place in line)
            {
                while (side.Count > 1 && (side[^1] - side[^2]).Cross(place - side[^2]) <= 0)
                {
                    side.RemoveAt(side.Count - 1);
                }
                side.Add(place);
            }
            side.RemoveAt(side.Count - 1);
            return side;
        }
        return [.. Side(sorted), .. Side(sorted.AsEnumerable().Reverse())];
    }
}
