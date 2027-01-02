using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Pets;
using Terra.Game.Transport;
using Terra.Play.Roads;
using Terra.Play.Selections;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using SimWorld = Terra.Sim.Core.World;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Play;

/// <summary>What is below the pointer: the thing, or 0, the place on the ground, and the canal below a bridge, or 0.</summary>
internal readonly record struct Aim(int Target, Vector3 Ground, int Below = 0);

/// <summary>Finds the thing below a pixel. It uses the shapes of the picture, because the rules have no height.</summary>
internal sealed class Pointer(SimWorld world, LandView land, CityView city, PeopleView people, CartsView carts, PetsView pets, WildHerdsView herds, RoadCity roads)
{
    private const float Farthest = 2_500;

    // A person far away has only a few pixels, so the pointer gets some help: this part of the distance.
    private const float Help = 0.007f;

    private Dictionary<Cell, FlatPlace> _flat = [];
    private long _seenFields = -1;

    public Aim At(Camera3D camera, Vector2 pixel)
    {
        var (from, way) = (camera.ProjectRayOrigin(pixel), camera.ProjectRayNormal(pixel));
        var far = Reach(from, way);
        var ground = from + (way * far);
        var (best, at) = (0, far + 1.5f);
        void See(int id, float distance)
        {
            if (distance < at)
            {
                (best, at) = (id, distance);
            }
        }
        foreach (var (id, view) in city.Views)
        {
            See(id, Hit(view, from, way));
        }
        foreach (var (entity, pile) in world.All<Pile>())
        {
            See(entity.Id, Ball(from, way, PlaceOf(entity) + (Vector3.Up * 0.3f), 0.7f + (0.02f * pile.Amount)));
        }
        foreach (var (entity, _) in world.All<Grave>().Where(item => item.Component.IsLaid && world.Has<Position>(item.Entity)))
        {
            See(entity.Id, Ball(from, way, PlaceOf(entity) + (Vector3.Up * 0.45f), 0.65f));
        }
        foreach (var (id, place) in carts.Places)
        {
            // The bed with the goods, and the poles.
            See(id, Mathf.Min(Ball(from, way, place * new Vector3(0, 0.7f, 0), 0.85f), Ball(from, way, place * new Vector3(0, 0.75f, 1.2f), 0.5f)));
        }
        foreach (var figure in people.Figures.Where(figure => figure.Shown >= 1))
        {
            // A person before a wall or in an open house is what the player wants.
            var hit = Post(from, way, figure.Place, figure.Look.Height, 0.35f);
            See(figure.Id, hit - (hit < Farthest ? 2.5f : 0));
        }
        foreach (var pet in pets.Shown)
        {
            // A small body gets the same help as a person, but a person beside it comes first.
            var hit = Ball(from, way, pet.Place + (Vector3.Up * 0.2f), 0.3f);
            if (hit >= Farthest)
            {
                continue;
            }
            if (!pet.Mind.IsInside || !city.Views.TryGetValue(pet.Mind.Building, out var home))
            {
                See(pet.Pet.Id, hit - 2.3f);
            }
            else if (home.IsOpen && best == pet.Mind.Building)
            {
                // The player looks into the home from above, so the walls before the pet do not count.
                (best, at) = (pet.Pet.Id, hit);
            }
        }
        foreach (var animal in herds.Animals)
        {
            // It walks, so the pointer gets a little help. A person before it comes first.
            var hit = Ball(from, way, animal.Place + (Vector3.Up * animal.Tall * 0.5f), Mathf.Max(0.4f, animal.Tall * 0.75f));
            See(animal.Herd, hit - (hit < Farthest ? 1.2f : 0));
        }
        if (best == 0)
        {
            foreach (var (entity, tree) in world.All<Tree>().Where(item => IsKnown(item.Entity)))
            {
                // The trunk and the round top.
                var foot = PlaceOf(entity);
                var size = tree.SizePermille / 1000f;
                See(entity.Id, Mathf.Min(Post(from, way, foot, 3 * size, 0.5f), Ball(from, way, foot + (Vector3.Up * 4.2f * size), 1.9f * size)));
            }
            foreach (var (entity, wild) in world.All<Wild>().Where(item => IsKnown(item.Entity)))
            {
                var (foot, size) = (PlaceOf(entity), wild.SizePermille / 1000f);
                See(entity.Id, wild.Type == WildType.FruitTree
                    ? Mathf.Min(Post(from, way, foot, 3 * size, 0.5f), Ball(from, way, foot + (Vector3.Up * 2.7f * size), 1.6f * size))
                    : Ball(from, way, foot + (Vector3.Up * (wild.Type is WildType.LooseStones or WildType.Greens ? 0.1f : 0.6f) * size), 1.1f * size));
            }
            foreach (var (entity, stone) in world.All<StoneOutcrop>().Where(item => !land.IsRockGone(item.Entity.Id) && IsKnown(item.Entity)))
            {
                See(entity.Id, Ball(from, way, PlaceOf(entity), 1.3f * stone.SizePermille / 1000f));
            }
        }
        var flat = best != 0 ? new(best, 0) : OnGround(ground);
        return new(flat.Top, ground, flat.Below);
    }

    /// <summary>The things in a box of the screen.</summary>
    public IEnumerable<int> In(Camera3D camera, Rect2 box)
    {
        bool IsIn(Vector3 place) => !camera.IsPositionBehind(place) && box.HasPoint(camera.UnprojectPosition(place));
        var roads = world.All<Building>().Where(item => item.Component.Kind.Open).Select(item => item.Entity);
        return people.Figures.Where(figure => figure.Shown >= 1 && IsIn(figure.Place + (Vector3.Up * 0.9f))).Select(figure => figure.Id)
            .Concat(city.Views.Where(item => IsIn(item.Value.Position + (Vector3.Up * 1.5f))).Select(item => item.Key))
            .Concat(roads.Where(road => IsIn(PlaceOf(road))).Select(road => road.Id));
    }

    private FlatPlace OnGround(Vector3 ground)
    {
        if (_seenFields != world.Revision<Field>() + world.Revision<Building>())
        {
            _seenFields = world.Revision<Field>() + world.Revision<Building>();
            _flat = FlatPlace.All(world);
        }
        if (_flat.TryGetValue(new(Mathf.FloorToInt(ground.X / 2), Mathf.FloorToInt(ground.Z / 2)), out var flat))
        {
            return flat;
        }

        // The stones of a road at an angle also lie beside its cells.
        return roads.Line.CellAt(new(ground.X, ground.Z)) is { } road ? _flat.GetValueOrDefault(road) : default;
    }

    // The empty paper of the map hides the trees and the rocks, so the pointer does not find them either.
    private bool IsKnown(Entity thing) => Sights.Of(world, Ownership.FirstCity, thing) != View.Unknown;

    // Steps over the land until the ray is below it, and then goes back in halves.
    private float Reach(Vector3 from, Vector3 way)
    {
        var (before, at) = (0f, 0f);
        while (at < Farthest)
        {
            var place = from + (way * at);
            var over = place.Y - land.SurfaceAt(place.X, place.Z);
            if (over <= 0)
            {
                for (var i = 0; i < 12; i++)
                {
                    var middle = (before + at) / 2;
                    place = from + (way * middle);
                    (before, at) = place.Y > land.SurfaceAt(place.X, place.Z) ? (middle, at) : (before, middle);
                }
                return at;
            }
            before = at;
            at += Mathf.Clamp(over * 0.6f, 0.4f, 25);
        }
        return Farthest;
    }

    private Vector3 PlaceOf(Entity entity)
    {
        var at = world.Get<Position>(entity);
        var (x, z) = (at.X / 1000f, at.Z / 1000f);
        return new(x, land.FloorAt(x, z), z);
    }

    // The box around a house, in the space of the house.
    private static float Hit(BuildingView view, Vector3 from, Vector3 way)
    {
        var inverse = view.Transform.AffineInverse();
        var (start, line) = (inverse * from, inverse.Basis * way);
        var ground = view.Model.Ground.Grow(-0.4f);
        var high = view.IsReady && !view.IsOpen ? view.Model.Height * 0.8f : view.IsReady ? 2.4f : 1.2f;
        var (low, top) = (new Vector3(ground.Position.X, -0.5f, ground.Position.Y), new Vector3(ground.End.X, high, ground.End.Y));
        var (near, far) = (0f, Farthest);
        for (var axis = 0; axis < 3; axis++)
        {
            if (Mathf.Abs(line[axis]) < 1e-6f)
            {
                if (start[axis] < low[axis] || start[axis] > top[axis])
                {
                    return float.MaxValue;
                }
                continue;
            }
            var (a, b) = ((low[axis] - start[axis]) / line[axis], (top[axis] - start[axis]) / line[axis]);
            (near, far) = (Mathf.Max(near, Mathf.Min(a, b)), Mathf.Min(far, Mathf.Max(a, b)));
        }
        return near <= far ? near : float.MaxValue;
    }

    private static float Ball(Vector3 from, Vector3 way, Vector3 middle, float radius)
    {
        var along = (middle - from).Dot(way);
        return along > 0 && (from + (way * along)).DistanceTo(middle) < radius + (along * Help) ? along : float.MaxValue;
    }

    // The nearest point of the ray to an upright post.
    private static float Post(Vector3 from, Vector3 way, Vector3 foot, float tall, float radius)
    {
        var flat = new Vector2(way.X, way.Z);
        var squared = Mathf.Max(flat.LengthSquared(), 1e-5f);
        var along = Mathf.Max(0, new Vector2(foot.X - from.X, foot.Z - from.Z).Dot(flat) / squared);

        // From high above, the ray crosses the post between its foot and its top.
        var place = from + (way * along);
        if (place.Y > foot.Y + tall || place.Y < foot.Y)
        {
            var high = Mathf.Clamp(place.Y, foot.Y, foot.Y + tall);
            along = Mathf.Abs(way.Y) > 1e-4f ? (high - from.Y) / way.Y : along;
            place = from + (way * along);
        }
        var apart = new Vector2(place.X - foot.X, place.Z - foot.Z).Length();
        return along > 0 && apart < radius + (along * Help) ? along : float.MaxValue;
    }
}
