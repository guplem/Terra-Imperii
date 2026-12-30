using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Sim.Buildings;

namespace Terra.Game.Play;

/// <summary>
/// The things around a body that the player leads, and how far a camera can go between them. It looks for the things once
/// in each picture, because the camera asks for many directions.
/// </summary>
internal sealed class CameraRoom(LandView land, GoodsView goods, CityView city)
{
    // The camera is never farther from the eyes. The largest building is 16 m long.
    private const float Reach = 6;
    private const float FarthestSite = Reach + 12;

    // The camera stays this far from each thing, in metres.
    private const float Room = 0.3f;
    private const float RoomAtRock = 0.15f;
    private const float Trunk = 0.6f;
    private const float HeightOfCamera = 2;
    private const float TallTrunk = 5;

    // The rules let a body come nearer to a thing than the camera likes. Then this part of the way is still free.
    private const float NearShare = 0.8f;
    private const float Step = 0.24f;
    private const float WallHeight = 0.95f;

    private readonly List<(Vector2 Place, float Radius)> _trunks = [];
    private readonly List<(Transform3D ToSite, Aabb Walls)> _houses = [];
    private readonly List<(Transform3D ToSite, Faces Rock)> _rock = [];
    private readonly List<Faces> _spare = [];
    private readonly List<Transform3D> _boulders = [];
    private readonly List<(Transform3D ToStack, Aabb Room)> _stacks = [];
    private Vector3 _eyes;

    /// <summary>Finds the things around the eyes.</summary>
    /// <param name="eyes">The place of the eyes.</param>
    /// <param name="open">The number of a building with an open roof, or 0. The camera can look into it.</param>
    public void Look(Vector3 eyes, int open)
    {
        _eyes = eyes;
        _trunks.Clear();
        _houses.Clear();
        foreach (var (_, rock) in _rock)
        {
            _spare.Add(rock);
        }
        _rock.Clear();
        _boulders.Clear();
        _stacks.Clear();
        var place = new Vector2(eyes.X, eyes.Z);
        foreach (var tree in land.TreesNear(place, Reach))
        {
            // The trunk of an old oak is wide, and it leans.
            var (trunk, radius) = tree.TrunkAt(HeightOfCamera);
            _trunks.Add((trunk, Mathf.Min(Mathf.Max(Trunk, radius + Room), trunk.DistanceTo(place) * NearShare)));
        }
        foreach (var rock in land.RocksNear(place, Reach))
        {
            _boulders.Add(rock.AffineInverse());
        }
        _stacks.AddRange(goods.Near(eyes with { Y = eyes.Y - land.GroundAt(eyes.X, eyes.Z) }, Reach));
        foreach (var (id, view) in city.Views)
        {
            if (view.Stage < 1 || view.Position.DistanceTo(eyes) > FarthestSite)
            {
                continue;
            }
            var site = view.Transform.AffineInverse();
            if (view.Building.Role is Role.Stone or Role.Blocks or Role.Water or Role.Herd)
            {
                var near = _spare.Count > 0 ? _spare[^1] : new Faces([]);
                _spare.Remove(near);
                near.Take(view.Model.Walls, site * eyes, Reach);
                _rock.Add((site, near));
            }
            if (view.IsReady && id != open && WallsOf(view) is { } walls && !walls.HasPoint(site * eyes))
            {
                _houses.Add((site, walls.Grow(Mathf.Min(Room, Apart(walls, site * eyes) * NearShare))));
            }
        }
    }

    /// <summary>The box between the walls, on the site of the building. A well has none.</summary>
    public static Aabb? WallsOf(BuildingView view)
    {
        // A porch before the door is still outside.
        var (room, door) = (view.Model.Room, view.Model.Places["Door"].Origin.Z);
        var deep = Mathf.Min(room.End.Y, door) - room.Position.Y;
        return view.Building.Role != Role.Water && room.Size.X > 0 && deep > 0
            ? new(new(room.Position.X, -Reach, room.Position.Y), new(room.Size.X, (view.Model.Height * WallHeight) + Reach, deep))
            : null;
    }

    /// <summary>How far a camera can go from the eyes, at most this many metres.</summary>
    /// <param name="way">The direction, 1 long.</param>
    /// <param name="most">The farthest place that the camera wants.</param>
    public float Free(Vector3 way, float most)
    {
        foreach (var (place, radius) in _trunks)
        {
            most = Mathf.Min(most, ToTrunk(place, radius, way) ?? most);
        }
        foreach (var (site, walls) in _houses)
        {
            most = Mathf.Min(most, ToBox(walls, site * _eyes, site.Basis * way) ?? most);
        }
        foreach (var (site, rock) in _rock)
        {
            most = Mathf.Min(most, rock.FarTo(site * _eyes, site.Basis * way, RoomAtRock) ?? most);
        }
        foreach (var boulder in _boulders)
        {
            most = Mathf.Min(most, ToBall(boulder * _eyes, boulder.Basis * way) ?? most);
        }
        return OverGround(way, most);
    }

    /// <summary>How far a line goes to a box, or null when it does not meet the box.</summary>
    public static float? ToBox(Aabb box, Vector3 from, Vector3 way)
    {
        var (one, two) = ((box.Position - from) / way, (box.End - from) / way);
        var (near, far) = (one.Min(two), one.Max(two));
        var enters = Mathf.Max(near.X, Mathf.Max(near.Y, near.Z));
        return enters >= 0 && enters < Mathf.Min(far.X, Mathf.Min(far.Y, far.Z)) ? enters : null;
    }

    private static float Apart(Aabb box, Vector3 place)
    {
        var out3 = (box.Position - place).Max(place - box.End);
        return Mathf.Max(out3.X, Mathf.Max(out3.Y, out3.Z));
    }

    private float? ToTrunk(Vector2 place, float radius, Vector3 way)
    {
        var (from, flat) = (new Vector2(_eyes.X, _eyes.Z) - place, new Vector2(way.X, way.Z));
        return Meets(flat.LengthSquared(), from.Dot(flat), from.LengthSquared() - (radius * radius)) is { } far && way.Y * far < TallTrunk ? far : null;
    }

    // The ball is a little larger than the rock. A body can stand so near that its eyes are inside of the ball.
    private static float? ToBall(Vector3 from, Vector3 way)
    {
        var apart = from.Length();
        var radius = apart <= 1 ? 0 : 1 + Mathf.Min(RoomAtRock, (apart - 1) * NearShare);
        return radius == 0 ? null : Meets(way.LengthSquared(), from.Dot(way), (apart * apart) - (radius * radius));
    }

    // The first answer of `square * t * t + 2 * half * t + rest = 0`: where a line meets a circle or a ball.
    private static float? Meets(float square, float half, float rest)
    {
        var under = (half * half) - (square * rest);
        return under > 0 && half < 0 && square > 1e-6f ? Mathf.Max(0, (-half - Mathf.Sqrt(under)) / square) : null;
    }

    // The land has no simple shape, and the goods stand on it. So this looks at one place after another.
    private float OverGround(Vector3 way, float most)
    {
        for (var from = 0f; from < most; from += Step)
        {
            var to = Mathf.Min(most, from + Step);
            if (IsOver(_eyes + (way * to)))
            {
                continue;
            }
            for (var i = 0; i < 5; i++)
            {
                var middle = (from + to) / 2;
                (from, to) = IsOver(_eyes + (way * middle)) ? (middle, to) : (from, middle);
            }
            return from;
        }
        return most;
    }

    private bool IsOver(Vector3 place)
    {
        if (place.Y < Mathf.Max(land.SurfaceAt(place.X, place.Z), land.GroundAt(place.X, place.Z)) + Room)
        {
            return false;
        }
        if (_stacks.Count > 0)
        {
            var over = place with { Y = place.Y - land.GroundAt(place.X, place.Z) };
            foreach (var (stack, room) in _stacks)
            {
                if (room.HasPoint(stack * over))
                {
                    return false;
                }
            }
        }
        return true;
    }
}
