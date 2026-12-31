using Godot;
using Terra.Game.Buildings;
using Terra.Game.People;
using Terra.Play.Work;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

/// <summary>
/// The way of a builder around a site. In the rules, a builder stands in the site, behind its entrance. The picture shows
/// the builder at a wall, so without this the body would walk through the stones to its place and back.
/// </summary>
internal sealed class SiteWays(CityView city)
{
    // The ground of the model, and some air for the shoulders. The goods of a site lie before its front.
    private const float Air = 0.35f;
    private const float Goods = 1.9f;

    private readonly Dictionary<int, Around> _around = [];

    public void Forget(int person) => _around.Remove(person);

    /// <summary>Says if this person goes around a building now. It ends when nothing is between the body and its place in the rules.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="motion">What the person does.</param>
    /// <param name="target">The building of the work.</param>
    /// <param name="at">The place in the rules.</param>
    public bool Start(int person, Move motion, int target, Vector2 at)
    {
        var view = motion == Move.Hammer ? city.Views.GetValueOrDefault(target) : SiteAt(at);
        if (motion is not (Move.Hammer or Move.Walk or Move.Idle) && (view is null || motion is not (Move.Put or Move.Take)))
        {
            Forget(person);
            return false;
        }
        if (view is not null && !(_around.TryGetValue(person, out var known) && known.View == view))
        {
            _around[person] = new(view, FenceOf(view));
        }
        return _around.TryGetValue(person, out var around) && (view is not null || !around.IsDone);
    }

    /// <summary>The place at the side of the site, for a person whose last place is not known.</summary>
    public Vector2 Beside(int person, Vector2 at)
    {
        var around = _around[person];
        return around.ToWorld(around.Fence.Outside(around.ToSite(at)));
    }

    /// <summary>The place at the edge of a site for the one with this number, so two carriers stand beside each other.</summary>
    public Vector2 Aside(int person, Vector2 at, int number)
    {
        if (number == 0)
        {
            return at;
        }
        var around = _around[person];
        var (low, high) = (around.Fence.Low, around.Fence.High);
        var edge = around.Fence.Outside(around.ToSite(at));
        var step = (number + 1) / 2 * (number % 2 == 0 ? -0.85f : 0.85f);
        var isAlong = edge.X > low.X + 0.01f && edge.X < high.X - 0.01f;
        return around.ToWorld(isAlong ? edge with { X = edge.X + step } : edge with { Y = edge.Y + step });
    }

    /// <summary>The place of the body in this picture.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="from">The place in the last picture.</param>
    /// <param name="goal">The place at the wall, or the place in the rules.</param>
    /// <param name="front">The way to the wall, or null for a person who does not work.</param>
    /// <param name="far">The longest step, in metres.</param>
    public Vector2 Next(int person, Vector2 from, Vector2 goal, Vector2? front, float far)
    {
        var around = _around[person];
        var way = front is { } side ? around.Turned(side) : (System.Numerics.Vector2?)null;
        var isSite = GodotObject.IsInstanceValid(around.View) && !around.View.IsWhole;
        var isInside = front is null && around.Fence.IsInside(around.ToSite(goal));
        if (isSite && isInside && around.Stood is not null && around.Fence.IsInside(around.ToSite(from)))
        {
            // Between two hours of work, the builder waits at the wall.
            return from;
        }
        var (at, to) = (from, goal);

        // A fast game makes long steps, so one step can go over some corners.
        for (var i = 0; i < 6 && far > 0; i++)
        {
            // It leaves its old wall first, before it goes to a wall at another side.
            around.Stood = around.Stood is null || !around.Fence.IsInside(around.ToSite(at)) ? way ?? around.Stood : around.Stood;
            to = around.ToWorld(around.Fence.Next(around.ToSite(at), around.ToSite(goal), way, around.Stood));
            var made = at.DistanceTo(to);
            (at, far) = (at.MoveToward(to, far), far - made);
            if (made < 0.001f)
            {
                break;
            }
        }

        // A ready building has a door, so its people go in from the side of their goal.
        var end = isInside ? Beside(person, goal) : goal;
        around.IsDone = front is null && !(isSite && isInside) && at.DistanceTo(end) < 0.05f;
        return at;
    }

    // On the site itself, so it is a straight rectangle at each angle of the building.
    private static Fence FenceOf(BuildingView view)
    {
        var isSite = !view.IsReady && !view.IsDown;
        var ground = view.Model.Ground.GrowIndividual(Air, Air, Air, isSite ? Goods : Air);
        return new(Plain(ground.Position), Plain(ground.End));
    }

    private BuildingView? SiteAt(Vector2 at)
    {
        foreach (var view in city.Views.Values)
        {
            if (!view.IsWhole && view.Holds(at))
            {
                return view;
            }
        }
        return null;
    }

    private static System.Numerics.Vector2 Plain(Vector2 v) => new(v.X, v.Y);

    private sealed class Around(BuildingView view, Fence fence)
    {
        public BuildingView View => view;

        public Fence Fence => fence;

        private readonly Transform3D _toWorld = view.Transform;
        private readonly Transform3D _toSite = view.Transform.AffineInverse();

        public System.Numerics.Vector2 ToSite(Vector2 at) => Flat(_toSite * new Vector3(at.X, 0, at.Y));

        /// <summary>The same for a direction.</summary>
        public System.Numerics.Vector2 Turned(Vector2 way) => Flat(_toSite.Basis * new Vector3(way.X, 0, way.Y));

        public Vector2 ToWorld(System.Numerics.Vector2 at) => _toWorld * new Vector3(at.X, 0, at.Y) is var place ? new(place.X, place.Z) : default;

        private static System.Numerics.Vector2 Flat(Vector3 place) => new(place.X, place.Z);

        public System.Numerics.Vector2? Stood { get; set; }

        public bool IsDone { get; set; }
    }
}
