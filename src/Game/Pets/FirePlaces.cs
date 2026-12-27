using Godot;
using Terra.Game.Buildings;
using Terra.Game.Play;
using Plain = System.Numerics.Vector3;

namespace Terra.Game.Pets;

/// <summary>
/// Where the pets of a home sleep: on the floor beside the fire, with room for the whole body, and not on a person who
/// sleeps or sits there, or in the jars of the stock.
/// </summary>
internal static class FirePlaces
{
    // Metres.
    private const float HalfLong = 0.42f;
    private const float ToPeople = 0.6f;
    private const float Apart = 1.0f;
    private const float Level = 0.06f;
    private const float FromStones = 0.65f;
    private const float HalfSleeper = 0.7f;

    // Two families in one home can have two pets, and a widower who married again brings one more.
    private const int Most = 3;

    private static readonly float[] FromFire = [0.85f, 1.0f, 1.2f, 1.45f, 1.7f];

    /// <summary>The ways from the door, the best place first. A home without a free place has one that ends at the door.</summary>
    /// <param name="corners">The three corners of each triangle of the walls and the things in the home.</param>
    /// <param name="places">The marks of the model.</param>
    public static List<List<Plain>> Ways(Vector3[] corners, ModelPlaces places)
    {
        var door = places["Door"].Origin;
        var (rooms, start) = (new Indoors(corners, door), new Vector2(door.X, door.Z));
        List<List<Plain>> ways = [];
        if ((places.TryGet("Fire1", out var found) || places.TryGet("YardFire1", out found) || places.TryGet("Smoke", out found)) && found is { } fire)
        {
            var middle = new Vector2(fire.Origin.X, fire.Origin.Z);
            var people = PeopleOf(places);
            var beds = Beds(rooms, middle, fire.Origin.Y).OrderBy(bed => bed.Far).ThenBy(bed => bed.Tail.DistanceTo(start)).ToList();
            var free = beds.Where(bed => people.All(person => Points(bed).All(point => point.DistanceTo(person) > ToPeople))).ToList();
            List<Vector2> taken = [];
            foreach (var bed in free.Count > 0 ? free : beds)
            {
                if (ways.Count < Most && taken.All(other => other.DistanceTo(bed.Place) > Apart))
                {
                    taken.Add(bed.Place);
                    ways.Add([On(start), .. rooms.Route(start, bed.Tail).Select(On), On(bed.Place)]);
                }
            }
        }
        return ways.Count > 0 ? ways : [[On(start)]];

        Plain On(Vector2 place) => new(place.X, rooms.Floor(place), place.Y);
    }

    // The body lies beside the fire and not with the nose in it. It comes from the side of its tail.
    private static IEnumerable<(Vector2 Place, Vector2 Tail, float Far)> Beds(Indoors rooms, Vector2 fire, float flame)
    {
        foreach (var far in FromFire)
        {
            for (var i = 0; i < 32; i++)
            {
                var side = Vector2.Right.Rotated(i / 2 * Mathf.Tau / 16);
                var (place, along) = (fire + (side * far), side.Orthogonal() * (i % 2 == 0 ? HalfLong : -HalfLong));
                // The top of a wall can be free too, and a stair goes there. It is higher than the fire.
                if (rooms.Floor(place) < flame && Lies(rooms, place, along) && Enumerable.Range(0, 8).All(step => rooms.IsFree(place.Lerp(fire + (side * FromStones), step / 8f))))
                {
                    yield return (place, place - along, far);
                }
            }
        }
    }

    private static bool Lies(Indoors rooms, Vector2 place, Vector2 along) =>
        Points((place, place - along, 0)).All(point => rooms.IsFree(point) && Math.Abs(rooms.Floor(point) - rooms.Floor(place)) < Level);

    private static Vector2[] Points((Vector2 Place, Vector2 Tail, float Far) bed) => [bed.Place, bed.Tail, (bed.Place * 2) - bed.Tail];

    private static List<Vector2> PeopleOf(ModelPlaces places)
    {
        List<Vector2> all = [];
        foreach (var (name, place) in places.All)
        {
            if (name.StartsWith("Bed", StringComparison.Ordinal) || name.StartsWith("Mat", StringComparison.Ordinal))
            {
                all.AddRange(((ReadOnlySpan<float>)[-HalfSleeper, 0, HalfSleeper]).ToArray().Select(far => place * new Vector3(0, 0, far)).Select(point => new Vector2(point.X, point.Z)));
            }
            else if (name.StartsWith("Seat", StringComparison.Ordinal) || name.StartsWith("Stock", StringComparison.Ordinal))
            {
                all.Add(new(place.Origin.X, place.Origin.Z));
            }
        }
        return all;
    }
}
