using Godot;
using Terra.Game.Buildings;

namespace Terra.Game.Play;

/// <summary>The places around a building where its people stand, so that nobody stands in somebody else.</summary>
internal static class BuilderPlaces
{
    private const float Apart = 0.8f;
    private const int Enough = 12;
    private const int OnSide = 9;
    private const float Floor = 0.03f;

    // The first blow of a site is at its walls. The outer line of the ground can be so far from them.
    private const float Outside = 0.6f;

    // A door or a yard is a hole in the wall. Nobody hits the things behind it.
    private const float Hole = 0.4f;
    private const float Farthest = 2.2f;

    // A body needs so much room around its middle.
    private const float Body = 0.22f;

    // Heights of a low ring of stones, a table or a post, from the best one.
    private static readonly float[] Lower = [0.7f, 0.45f, 0.2f];

    // The front is where the goods of a site lie, so it is the last side.
    private static readonly Vector3[] Sides = [Vector3.Left, Vector3.Back, Vector3.Right, Vector3.Forward];

    /// <summary>
    /// The places where a hammer hits, each one with its front to the building. The first `Beside` of them are not at the
    /// front.
    /// </summary>
    /// <param name="faces">The walls of the building.</param>
    /// <param name="ground">The ground of the model. Y is south.</param>
    /// <param name="high">The height of a blow.</param>
    /// <param name="stand">From the place of the blow to the body.</param>
    public static (Transform3D[] Places, int Beside) Of(Faces faces, Rect2 ground, float high, Vector3 stand)
    {
        List<Transform3D> places = [];
        var beside = Add(Sides[..3]);
        Add(Sides[3..]);
        return ([.. places], beside);

        int Add(Vector3[] ways)
        {
            // Walls first, then the things that are lower or farther in, and then the middle.
            foreach (var place in Walls(faces, ground, high, ways).Concat(Low(faces, ground, high, ways)).Concat(Edge(faces, ground, high, ways)))
            {
                var body = place * stand;
                if (places.Count < Enough && places.All(other => (other * stand).DistanceTo(body) >= Apart) && IsFree(faces, body))
                {
                    places.Add(place);
                }
            }
            return places.Count;
        }
    }

    /// <summary>The places for those who take, put or wait at a store: the store itself, and then beside and behind it.</summary>
    public static Transform3D[] AtStore(Faces faces, Transform3D store)
    {
        var turn = store.Basis.Orthonormalized();
        var beside = from row in (int[])[0, -1, 1]
                     from step in (int[])[0, -1, 1, -2, 2]
                     where row != 0 || step != 0
                     select new Transform3D(store.Basis, store.Origin + (turn * new Vector3(step * Apart * 1.05f, 0, row * Apart * 1.05f)));
        var free = beside.Where(place => IsFree(faces, place.Origin)).ToList();

        // A store between walls still has room for a second one, a step back.
        free = free.Count > 0 ? free : [new(store.Basis, store.Origin - (turn.Z * Apart * 1.05f))];
        return [store, .. free];
    }

    // Five places on each side, where the hammer meets the wall near the outer line.
    private static IEnumerable<Transform3D> Walls(Faces faces, Rect2 ground, float high, Vector3[] ways) => ways.SelectMany(way =>
    {
        var hits = Line(ground.Grow(Outside), way, high, 5).Select(from => (From: from, Far: faces.FarTo(from, way) ?? float.MaxValue)).ToArray();
        var nearest = hits.Min(hit => hit.Far);
        return hits.Where(hit => hit.Far < Farthest + Outside && hit.Far < nearest + Hole).Select(hit => Facing(way, hit.From + (way * hit.Far)));
    });

    private static IEnumerable<Transform3D> Low(Faces faces, Rect2 ground, float high, Vector3[] ways) =>
        from height in Lower.Prepend(high)
        from way in ways
        from start in Line(ground.Grow(Outside), way, height, OnSide)
        let far = faces.FarTo(start, way)
        where far < (Math.Abs(way.X) > 0 ? ground.Size.X : ground.Size.Y) / 2 + Outside
        select Facing(way, start + (way * far.Value));

    // From the edge with the face to the middle: first where the hammer meets something on that way, then the free edge.
    private static IEnumerable<Transform3D> Edge(Faces faces, Rect2 ground, float high, Vector3[] ways)
    {
        var middle = new Vector3(ground.GetCenter().X, 0, ground.GetCenter().Y);
        var spots = (from grow in (float[])[0, Outside]
                     from way in ways
                     from at in Line(ground.Grow(grow), way, 0, OnSide)
                     select (At: at, Way: (middle - at).Normalized(), Far: at.DistanceTo(middle))).ToArray();
        var hits = from height in Lower.Prepend(high)
                   from spot in spots
                   let far = faces.FarTo(spot.At with { Y = height }, spot.Way)
                   where far < spot.Far
                   select Facing(spot.Way, spot.At + (spot.Way * far.Value));
        return hits.Concat(spots.Select(spot => Facing(spot.Way, spot.At)));
    }

    private static IEnumerable<Vector3> Line(Rect2 ground, Vector3 way, float high, int count)
    {
        var side = new Vector3(-way.Z, 0, way.X);
        var middle = new Vector3(ground.GetCenter().X, high, ground.GetCenter().Y) - (way * (way.X == 0 ? ground.Size.Y : ground.Size.X) / 2);
        var wide = way.X == 0 ? ground.Size.X : ground.Size.Y;
        return Enumerable.Range(0, count).Select(i => middle + (side * wide * (((i + 0.5f) / count) - 0.5f)));
    }

    // Nothing stands where the body does, from the knees to the head.
    private static bool IsFree(Faces faces, Vector3 at) =>
        !(faces.FarTo(at with { Y = 1.6f }, Vector3.Down) < 1.25f)
        && ((float[])[0.4f, 1.1f]).All(high => ((Vector3[])[Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Back])
            .All(way => !(faces.FarTo(at with { Y = high }, way) < Body)));

    private static Transform3D Facing(Vector3 way, Vector3 at) => new(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)), at with { Y = Floor });
}
