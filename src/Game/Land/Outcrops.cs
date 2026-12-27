using Godot;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// The large rocks of the rules, each with smaller ones at its foot. The rules let people build over them. The builders
/// take away each rock that touches the new place, else it goes through a wall.
/// </summary>
internal sealed partial class Outcrops : Node3D
{
    // The sides of a rock are cut, so it is a little smaller than its size.
    private const float Side = 0.8f;
    private const float BreakSeconds = 6;
    private const int Shapes = 3;

    // From here, a rock is less than 30 pixels high, and a quarter of the triangles shows the same cuts.
    private const float FarFrom = 150;

    // From here, it is less than 15 pixels high.
    private const float FarthestFrom = 400;

    private readonly List<(Drawn Many, int Number, int Entity, Copy Copy, float Radius)> _rocks = [];
    private readonly HashSet<int> _gone = [];

    // The large rocks of each zone, in the order in which people break them.
    private readonly Dictionary<int, List<int>> _zones = [];
    private readonly List<(Drawn Many, int Number, Copy Whole, float Age)> _broken = [];

    public Outcrops(SimWorld world, Relief relief, DetailWatch watch, Material stone)
    {
        var rocks = new Dictionary<(int Zone, int Shape), List<(int Entity, Copy Copy)>>();
        foreach (var (entity, outcrop) in world.All<StoneOutcrop>())
        {
            var place = world.Get<Terra.Sim.Core.Position>(entity);
            var zone = relief.Land.ZoneAt(place.X, place.Z);
            _zones.TryAdd(zone, []);
            _zones[zone].Add(entity.Id);
            var (x, z, size) = (place.X / 1000f, place.Z / 1000f, outcrop.SizePermille / 1000f);
            for (var i = 0; i < 6; i++)
            {
                float Any(int layer) => SoftNoise.Hash(entity.Id, i, layer);
                var (away, turn) = (i == 0 ? 0 : (2.2f + (Any(190) * 2.6f)) * size, Any(191) * Mathf.Tau);
                var (atX, atZ) = (x + (Mathf.Cos(turn) * away), z + (Mathf.Sin(turn) * away));
                var scale = size * (i == 0 ? 3.3f : 0.45f + (Any(192) * Any(192) * 1.9f));
                var shape = new Vector3(scale * (0.9f + (Any(193) * 0.4f)), scale * (0.75f + (Any(194) * 0.5f)), scale);
                var tint = 0.9f + (Any(195) * 0.16f);
                var group = (zone, (entity.Id + i) % Shapes);
                rocks.TryAdd(group, []);
                rocks[group].Add((i == 0 ? entity.Id : 0, new(
                    new(atX, relief.HeightAt(atX, atZ) + (scale * 0.18f), atZ),
                    Mathf.DegToRad(outcrop.Turn) + (i * 1.3f),
                    shape,
                    new(tint, tint * 0.985f, tint * 0.96f))));
            }
        }
        // Each zone has its own groups, so the card leaves out the zones that the player does not see.
        // The shadow of a rock comes from its next simpler shape, which has the same corners and lies inside it.
        var shapes = Enumerable.Range(0, Shapes).Select(i => Enumerable.Range(0, 3).Select(detail => SmallMeshes.Rock(21 + i, detail, 9)).ToArray()).ToArray();
        foreach (var ((_, shape), copies) in rocks)
        {
            var meshes = shapes[shape];
            DetailCopies Make(GeometryInstance3D.ShadowCastingSetting shadow, params Mesh[] details)
            {
                var made = new DetailCopies(watch, [.. copies.Select(rock => rock.Copy)], [.. details.Select(mesh => (DetailShape[])[new(mesh, stone, Shadow: shadow)])], [FarFrom, FarthestFrom], meshes[2]);
                AddChild(made);
                return made;
            }
            var drawn = new Drawn(
                Make(GeometryInstance3D.ShadowCastingSetting.Off, meshes[2], meshes[1], meshes[0]),
                Make(GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, meshes[1], meshes[0], meshes[0]));
            _rocks.AddRange(copies.Select((rock, number) => (
                drawn, number, rock.Entity, rock.Copy, Mathf.Max(rock.Copy.Size.X, rock.Copy.Size.Z) * Side)));
        }
    }

    /// <summary>The place and the radius of each rock that is there.</summary>
    public IEnumerable<(Vector2, float)> Rocks => _rocks.Select(rock => (new Vector2(rock.Copy.Place.X, rock.Copy.Place.Z), rock.Radius));

    /// <summary>The builders or the people of a quarry took the large rock of this entity away.</summary>
    public bool IsGone(int entity) => _gone.Contains(entity);

    /// <summary>The people of a quarry break the rocks of its zone one after another. The last one goes with the last stone.</summary>
    /// <param name="used">The part of a zone that people took, in percent.</param>
    /// <param name="atOnce">In a game that begins, they are gone already.</param>
    public void Dig(Func<int, int> used, bool atOnce)
    {
        foreach (var (zone, rocks) in _zones)
        {
            foreach (var entity in rocks.Take(rocks.Count * used(zone) / 100).Where(_gone.Add))
            {
                foreach (var rock in _rocks.Where(rock => rock.Entity == entity))
                {
                    _broken.Add((rock.Many, rock.Number, rock.Copy, atOnce ? BreakSeconds : 0));
                }
                _rocks.RemoveAll(rock => rock.Entity == entity);
            }
        }
    }

    // A rock sinks slowly, because nothing may go away in one picture.
    public override void _Process(double delta)
    {
        for (var i = _broken.Count - 1; i >= 0; i--)
        {
            var (many, number, whole, age) = _broken[i];
            age += (float)delta;
            var rest = 1 - Mathf.SmoothStep(0, BreakSeconds, age);
            many.Change(number, whole with { Size = whole.Size * rest });
            _broken[i] = (many, number, whole, age);
            if (rest <= 0)
            {
                _broken.RemoveAt(i);
            }
        }
    }

    /// <summary>Takes each rock away that touches an outline, in metres.</summary>
    public void Clear(Vector2[] outline)
    {
        for (var i = _rocks.Count - 1; i >= 0; i--)
        {
            var (many, number, entity, copy, radius) = _rocks[i];
            var place = new Vector2(copy.Place.X, copy.Place.Z);
            if (Touches(outline, place, radius))
            {
                many.Change(number, new(new(place.X, 0, place.Y), 0, Vector3.Zero, Colors.White));
                _gone.Add(entity);
                _rocks.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// The rocks around a place, each as a round shape: from a ball with the radius 1 to its place on the land.
    /// </summary>
    public IEnumerable<Transform3D> Near(Vector2 place, float reach)
    {
        foreach (var (_, _, _, copy, radius) in _rocks)
        {
            if (new Vector2(copy.Place.X, copy.Place.Z).DistanceTo(place) < reach + radius)
            {
                yield return new(new Basis(Vector3.Up, copy.Turn) * Basis.FromScale(copy.Size * Side), copy.Place);
            }
        }
    }

    /// <summary>A circle and a shape without hollows have ground in common.</summary>
    internal static bool Touches(Vector2[] outline, Vector2 place, float radius)
    {
        var (left, right) = (0, 0);
        for (var i = 0; i < outline.Length; i++)
        {
            var (from, to) = (outline[i], outline[(i + 1) % outline.Length]);
            if (Nearest(from, to, place).DistanceTo(place) < radius)
            {
                return true;
            }
            _ = (to - from).Cross(place - from) > 0 ? left++ : right++;
        }
        return left == 0 || right == 0;
    }

    // What the eye sees of some rocks, and their shadows.
    private sealed record Drawn(DetailCopies Seen, DetailCopies Shadow)
    {
        public void Change(int number, Copy now)
        {
            Seen.Change(number, now);
            Shadow.Change(number, now);
        }
    }

    private static Vector2 Nearest(Vector2 from, Vector2 to, Vector2 place)
    {
        var way = to - from;
        return from + (way * Mathf.Clamp((place - from).Dot(way) / way.LengthSquared(), 0, 1));
    }
}
