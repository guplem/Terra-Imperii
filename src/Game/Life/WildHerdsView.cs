using Godot;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Game.World;
using Terra.Play.Time;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;

namespace Terra.Game.Life;

/// <summary>
/// Draws the wild herds of the rules around the place that the player looks at: see <see cref="WildPack"/>. What the player sees is what
/// the hunters hunt.
/// </summary>
internal sealed partial class WildHerdsView(GameClock clock, LandView land, Func<IReadOnlyList<PersonView>> people) : Node3D
{
    /// <summary>A herd that is farther from the middle of the screen is not in the picture.</summary>
    private const float Farthest = 230;

    /// <summary>One that is in the picture stays until this distance, so it does not come and go at the border.</summary>
    private const float Leaves = 260;

    /// <summary>A camera that is higher above the ground scares nobody.</summary>
    private const float LowCamera = 20;

    /// <summary>They see a person from so much farther than the place from which they flee.</summary>
    private const float Notice = 2;

    private readonly Dictionary<int, WildPack> _packs = [];
    private readonly Dictionary<HerdType, Stack<WildPack>> _free = [];
    private readonly Dictionary<int, List<(Prey Prey, Position At)>> _fallen = [];

    // After the start or a jump of the camera, the herds are there at once.
    private Vector2? _focus;

    private readonly Dictionary<int, float> _light = [];

    /// <summary>The herds that the hunters' camp of the player reaches, each with its kind and its home.</summary>
    public IReadOnlyCollection<(HerdType Type, Position Home)> Hunted { get; set; } = [];

    /// <summary>How much they shine, from 0 to 1.</summary>
    public float HuntedLight { get; set; }

    public WildHerdsView()
        : this(null!, null!, () => [])
    {
    }

    /// <summary>All animals in the picture, except those that lie on the ground.</summary>
    public IEnumerable<ShownAnimal> Animals => _packs.SelectMany(pack => pack.Value.Animals(pack.Key));

    /// <summary>The nearest animal of this kind in the picture, for the robot.</summary>
    public Vector2? NearestOf(HerdType type, Vector2 to) =>
        _packs.Where(pack => pack.Value.Type == type).SelectMany(pack => pack.Value.Animals(pack.Key)).Select(animal => (Vector2?)Surroundings.Flat(animal.Place)).MinBy(at => at!.Value.DistanceTo(to));

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var world = clock.Shown;
        var focus = FocusOf(camera);
        var isJump = _focus is not { } last || last.DistanceTo(focus) > Farthest / 2;
        _focus = focus;
        foreach (var list in _fallen.Values)
        {
            list.Clear();
        }
        foreach (var (pile, prey) in world.All<Prey>())
        {
            if (!_fallen.TryGetValue(prey.Herd, out var list))
            {
                _fallen[prey.Herd] = list = [];
            }
            list.Add((prey, world.Get<Position>(pile)));
            Want(prey.Herd, prey.Type, world.Get<Position>(pile), focus, isJump);
        }
        foreach (var (entity, herd) in world.All<WildHerd>())
        {
            Want(entity.Id, herd.Type, Herds.At(herd, world.Now), focus, isJump);
        }
        var eye = camera.GlobalPosition;
        var low = eye.Y - land.HeightAt(eye.X, eye.Z) < LowCamera ? new Vector2(eye.X, eye.Z) : (Vector2?)null;
        var step = clock.IsPaused ? 0 : (float)delta * clock.Speed;
        var mayFind = true;
        foreach (var (id, pack) in _packs.ToList())
        {
            world.TryGet<WildHerd>(new(id), out var herd);
            var fallen = _fallen.GetValueOrDefault(id) ?? [];
            var isNear = pack.Middle.DistanceTo(focus) < Leaves;
            if (mayFind && isNear && pack.NeedsSolid)
            {
                // One herd in a picture, because it reads all trees.
                mayFind = false;
                pack.FindSolid();
            }
            var reach = HerdKinds.Of(pack.Type).Wild!.Fear / 1000f * Notice;
            var isHunted = herd is not null && Hunted.Contains((herd.Type, herd.Home));
            _light[id] = Mathf.MoveToward(_light.GetValueOrDefault(id), isHunted ? HuntedLight : 0, (float)delta * 4);
            pack.Shapes.Shine = _light[id];
            pack.Show(isNear ? herd : null, isNear ? fallen : [], new(world.Now, clock.Blend, step, (float)delta, at => Danger(at, reach, low)));
            if (pack.Starts && HerdLook.Of(pack.Type).Flight is { } sound)
            {
                Surroundings.PlayAt(sound, new(pack.Middle.X, land.FloorAt(pack.Middle.X, pack.Middle.Y), pack.Middle.Y));
            }
            if (pack.IsGone && (!isNear || (herd is null && fallen.Count == 0)))
            {
                Free(id, pack);
            }
        }
    }

    // The place on the ground in the middle of the screen.
    private Vector2 FocusOf(Camera3D camera)
    {
        var (eye, way) = (camera.GlobalPosition, -camera.GlobalBasis.Z);
        var high = Mathf.Max(eye.Y - land.SurfaceAt(eye.X, eye.Z), 1);
        var far = way.Y < -0.02f ? Mathf.Min(high / -way.Y, 260) : 60;
        return new Vector2(eye.X, eye.Z) + (new Vector2(way.X, way.Z) * far);
    }

    private void Want(int id, HerdType type, Position at, Vector2 focus, bool isJump)
    {
        if (_packs.ContainsKey(id) || new Vector2(at.X / 1000f, at.Z / 1000f).DistanceTo(focus) > Farthest)
        {
            return;
        }
        if (_free.TryGetValue(type, out var free) && free.TryPop(out var pack))
        {
            pack.Shapes.Visible = true;
            pack.IsThere = isJump;
        }
        else
        {
            pack = new WildPack(land, type, isJump);
            AddChild(pack.Shapes);
        }
        pack.Middle = new(at.X / 1000f, at.Z / 1000f);
        _packs[id] = pack;
    }

    private void Free(int id, WildPack pack)
    {
        _packs.Remove(id);
        _light.Remove(id);
        pack.Reset();
        pack.Shapes.Shine = 0;
        pack.Shapes.Visible = false;
        if (!_free.TryGetValue(pack.Type, out var free))
        {
            _free[pack.Type] = free = new();
        }
        free.Push(pack);
    }

    private Vector2? Danger(Vector2 at, float reach, Vector2? low)
    {
        foreach (var person in people())
        {
            if (Surroundings.Flat(person.Place) is var place && place.DistanceSquaredTo(at) < reach * reach)
            {
                return place;
            }
        }
        return low is { } eye && eye.DistanceTo(at) < reach ? eye : null;
    }
}
