using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Play.Work;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;

namespace Terra.Game.Play;

/// <summary>Where a tool hits, and where a body stands for it. The animation says where the edge is at the hit.</summary>
internal sealed class Strokes(LandView land, CityView city, Crowd crowd)
{
    private const float UsualHeight = 1.7f;
    private const float Farthest = 2.2f;

    // Two people who swing a pick beside each other.
    private const float Elbows = 1.3f;

    // At the eyes, the rock would hide the head of the own pick, so only its point goes in.
    private const float PickInView = 0.16f;

    // The places in a rock where a pick can hit, with the front to it.
    private readonly Dictionary<(string Model, Move, bool), Transform3D[]> _rocks = [];

    // The places around a building where a hammer can hit. The first ones are not at the front.
    private readonly Dictionary<(string Model, bool), (Transform3D[] Places, int Beside)> _walls = [];

    // The place that each builder has now, so that two of them never stand in each other.
    private readonly Dictionary<int, (int Site, int Place)> _builders = [];

    /// <summary>The place to stand to cut this tree, or null when the action hits nothing round.</summary>
    /// <param name="act">The action of the person.</param>
    /// <param name="from">The body comes from this side.</param>
    /// <param name="height">The height of the body.</param>
    /// <param name="isAtEyes">The camera is at the eyes, so the arms are a little farther before the body.</param>
    /// <param name="hasStone">The person has no axe, and hits with a stone in the hand.</param>
    public Stance? For(Act act, Vector2 from, float height, bool isAtEyes, bool hasStone)
    {
        if (act.Deed != Deed.Chop || land.TreeOf(act.Target) is not { } tree)
        {
            return null;
        }
        var (edge, cut) = crowd.Hit(hasStone ? Move.Hammer : Move.Chop, height, isAtEyes, hasStone);
        var (middle, radius) = tree.TrunkAt(edge.Y);
        return Stance.At(Plain(from), Plain(middle), radius, new(edge.X, edge.Z), new(cut.X, cut.Z));
    }

    /// <summary>The place in a building where the tool of this worker meets the wall or the rock.</summary>
    /// <param name="view">The building.</param>
    /// <param name="motion">The work.</param>
    /// <param name="worker">The number of the worker between the others, or of the person for a hammer.</param>
    /// <param name="site">The number of the building.</param>
    /// <param name="height">The height of the body.</param>
    /// <param name="isAtEyes">The camera is at the eyes.</param>
    public Transform3D At(BuildingView view, Move motion, int worker, int site, float height, bool isAtEyes)
    {
        var model = view.Model.Name;
        if (motion == Move.Hammer)
        {
            if (!_walls.TryGetValue((model, isAtEyes), out var walls))
            {
                var edge = crowd.Hit(motion, UsualHeight, isAtEyes).Edge;
                _walls[(model, isAtEyes)] = walls = BuilderPlaces.Of(view.Model.Solid, view.Model.Ground, edge.Y, new(-edge.X, 0, Stance.Bite - edge.Z));
            }
            return Before(walls.Places.Length > 0 ? walls.Places[PlaceOf(worker, site, view, walls)] : view.Model.Work(0).Orthonormalized(), motion, height, isAtEyes);
        }

        if (!_rocks.TryGetValue((model, motion, isAtEyes), out var rocks))
        {
            _rocks[(model, motion, isAtEyes)] = rocks = Rocks(view.Model, crowd.Hit(motion, UsualHeight, isAtEyes).Edge.Y);
        }
        return Before(rocks[worker % rocks.Length], motion, height, isAtEyes);
    }

    // The place of a body whose tool hits this wall. The Z of the wall goes into it.
    private Transform3D Before(Transform3D wall, Move motion, float height, bool isAtEyes)
    {
        var edge = crowd.Hit(motion, height, isAtEyes).Edge;
        var back = isAtEyes && motion == Move.DigStone ? PickInView : 0;
        return wall * new Transform3D(Basis.Identity, new(-edge.X, 0, Stance.Bite - edge.Z - back));
    }

    /// <summary>This person does not build now, so another one can have the place.</summary>
    public void Leave(int person) => _builders.Remove(person);

    /// <summary>The place of the edge at a hit of this body.</summary>
    public Vector3 Edge(Move motion, Vector3 feet, float direction, float height, bool isAtEyes, bool hasStone)
    {
        var edge = crowd.Hit(motion, height, isAtEyes, hasStone).Edge;
        return feet + new Vector3(edge.X, edge.Y, edge.Z).Rotated(Vector3.Up, direction);
    }

    // A builder keeps the place until the work ends.
    private int PlaceOf(int person, int site, BuildingView view, (Transform3D[] Places, int Beside) walls)
    {
        if (_builders.TryGetValue(person, out var own) && own.Site == site && own.Place < walls.Places.Length)
        {
            return own.Place;
        }

        // Steps of the golden ratio: the builders spread around the house. Then the next free place, and the front last.
        var first = (int)(person * 0.618034 % 1 * walls.Beside);
        var order = Enumerable.Range(first, walls.Beside).Select(i => i % walls.Beside)
            .Concat(Enumerable.Range(walls.Beside, walls.Places.Length - walls.Beside)).ToArray();
        var open = order.Where(i => !_builders.Any(other => other.Key != person && other.Value == (site, i))).ToArray();
        var place = open.Where(i => IsClear(view, walls.Places[i])).Concat(open).Append(0).First();
        _builders[person] = (site, place);
        return place;
    }

    // No neighbor building, tree or water is there.
    private bool IsClear(BuildingView view, Transform3D place)
    {
        var body = view.Transform * (place * new Vector3(0, 0, -0.5f));
        var at = new Vector2(body.X, body.Z);
        return !land.TreeNear(at, 0.4f) && land.DepthAt(at.X, at.Y) <= 0 && !city.Views.Values.Any(other => other != view && other.Holds(at));
    }

    private static System.Numerics.Vector2 Plain(Vector2 v) => new(v.X, v.Y);

    // The model says where the workers of a quarry stand. The rock before them can be nearer or farther, and there is
    // room for more people beside them.
    private static Transform3D[] Rocks(BuildingModel model, float high)
    {
        var places = new List<Transform3D>();
        var marks = model.Places.All.Where(marker => marker.Key.StartsWith("Work", StringComparison.Ordinal)).OrderBy(marker => marker.Key)
            .Select(marker => marker.Value.Orthonormalized()).ToArray();
        foreach (var aside in (float[])[0, Elbows, -Elbows])
        {
            foreach (var spot in marks.Select(mark => mark.TranslatedLocal(new(aside, 0, 0))))
            {
                var isOpen = !(model.FarTo(spot.Origin + (Vector3.Up * UsualHeight), Vector3.Down) < UsualHeight - 0.3f);
                if (isOpen && model.FarTo(spot.Origin + (Vector3.Up * high), spot.Basis.Z) is { } far and < Farthest
                    && places.All(place => place.Origin.DistanceTo(spot.TranslatedLocal(new(0, 0, far)).Origin) > Elbows * 0.8f))
                {
                    places.Add(spot.TranslatedLocal(new(0, 0, far)));
                }
            }
        }
        return places.Count > 0 ? [.. places] : [model.Work(0).Orthonormalized()];
    }
}
