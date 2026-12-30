using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.Moments;
using Terra.Play.Cities;
using Terra.Play.Time;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Buildings;

/// <summary>Draws every building of the world except the roads, and opens the roofs near the camera.</summary>
internal sealed partial class CityView(SimWorld world, LandView land, Paints paints) : Node3D
{
    // The roof goes away when the eye is this near. It comes back a little later, so that it never blinks.
    private const float OpenFrom = 27;
    private const float CloseFrom = 32;

    // The rules look around once in a second.
    private const int NewSite = 2 * SightSystem.Round;
    private const int TicksBetweenLooks = 5;

    private readonly Dictionary<int, BuildingView> _views = [];
    private readonly Dictionary<int, BridgeView> _bridges = [];
    private (long, long, long) _seen = (-1, -1, -1);
    private readonly bool _isVeiled = !Vision.Of(world).IsAbsolute;
    private HashSet<int> _watched = [];
    private bool _isFirst = true;
    private long _litAt = -TicksBetweenLooks;

    /// <summary>A building needs its ground free of flowers and grass. The land can listen to it.</summary>
    public event Action<Vector2[]>? Covered;

    public IReadOnlyDictionary<int, BuildingView> Views => _views;

    public IReadOnlyDictionary<int, BridgeView> Bridges => _bridges;

    /// <summary>The buildings with a burning fire: homes, workplaces and temples.</summary>
    public HashSet<int> Burning { get; private set; } = [];

    /// <summary>The things below the pointer and in the selection, which get light and an open roof.</summary>
    public int Hovered { get; set; }

    public Func<int, bool> IsSelected { get; set; } = _ => false;

    /// <summary>
    /// While the player is one of the people, only this building opens, or none with 0. With null, the camera and the
    /// selection open them.
    /// </summary>
    public int? OnlyOpen { get; set; }

    /// <summary>The speed of the game, or 0 in a pause.</summary>
    public int Speed { get; set; } = 1;

    /// <summary>Reads the world again after a tick.</summary>
    public void Follow()
    {
        var now = (world.Revision<Building>(), world.Revision<Site>() + world.Revision<Demolition>(), world.Revision<WorkDone>());
        var watched = Watched();
        if (now != _seen)
        {
            _seen = now;
            Read(watched);
        }
        _watched = watched;
        if (world.Now - _litAt >= TicksBetweenLooks)
        {
            (_litAt, Burning) = (world.Now, [.. HomeFires.Lit(world), .. WorkFires.Lit(world)]);
        }
    }

    // The buildings of others that somebody sees now. The player hears and sees only the changes of these.
    private HashSet<int> Watched() => !_isVeiled ? [] :
        [.. world.All<Building>().Select(item => item.Entity).Where(entity => world.IsForeign(entity.Id) && Sights.Of(world, Ownership.FirstCity, entity) == View.Seen).Select(entity => entity.Id)];

    // A change that nobody of us watched happened some time ago.
    private bool IsNews(int id, HashSet<int> watched) => !_isFirst && (!_isVeiled || !world.IsForeign(id) || (_watched.Contains(id) && watched.Contains(id)));

    private void Read(HashSet<int> watched)
    {
        foreach (var gone in _views.Keys.Where(id => !world.Has<Building>(new(id))).ToList())
        {
            land.Raised.Leave(_views[gone]);
            if (_isVeiled && _views[gone].IsForeign && !_watched.Contains(gone))
            {
                _views[gone].BecomeForgotten();
                _views.Remove(gone);
                continue;
            }
            if (_views[gone].IsDown)
            {
                Sounds.PlayAt(Sound.FallingWall, _views[gone].Position);
            }
            _views[gone].Leave();
            _views.Remove(gone);
        }
        foreach (var gone in _bridges.Keys.Where(id => !world.Has<Building>(new(id))).ToList())
        {
            _bridges[gone].Leave();
            _bridges.Remove(gone);
        }
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Kind.Deck != null)
            {
                Follow(entity, building);
                continue;
            }
            if (building.Kind.Open)
            {
                continue;
            }
            if (!_views.TryGetValue(entity.Id, out var view))
            {
                // A new site has only its stakes. All else stood there before somebody looked.
                var isFound = _isVeiled && !_isFirst && world.IsForeign(entity.Id)
                    && !(watched.Contains(entity.Id) && world.TryGet<Site>(entity, out var site) && world.Now - site.Since < NewSite);
                _views[entity.Id] = view = new(land, paints, building, CityFlag.Of(world, Ownership.Of(world, entity)), world.IsForeign(entity.Id), !_isFirst && !isFound);
                if (isFound)
                {
                    view.BecomeFound();
                }
                AddChild(view);
                land.Raised.Add(view, view.Ground.Cells, view.Ground.HeightAt);

                // A building that people take down keeps its ground until the player does not see it anymore.
                view.TreeExited += () => land.Raised.Remove(view);
                Covered?.Invoke(Outline(view));
                if (!_isFirst && !world.IsForeign(entity.Id))
                {
                    Moments.Moments.Show(Moment.BuildingPlaced, view.Position);
                }
            }
            // A building that stays was ready before.
            var (wasReady, stood) = (view.IsReady || view.IsDown, view.Stage);
            var isDown = world.Has<Demolition>(entity);
            view.Show(isDown ? 1000 - Demolishing.Progress(world, entity) : Construction.Progress(world, entity), isDown);
            if (isDown && view.Stage < stood && IsNews(entity.Id, watched))
            {
                Sounds.PlayAt(Sound.FallingWall, view.Position);
            }
            if (view.IsReady && !wasReady && !isDown && !_isFirst && !world.IsForeign(entity.Id))
            {
                Moments.Moments.Show(Moment.BuildingReady, view.Position);
            }
        }
        _isFirst = false;
    }

    private void Follow(Entity entity, Building bridge)
    {
        var place = new Vector3(bridge.Entrance.Center.X / 1000f, 0, bridge.Entrance.Center.Z / 1000f);
        place.Y = land.HeightAt(place.X, place.Z);
        if (!_bridges.TryGetValue(entity.Id, out var view))
        {
            _bridges[entity.Id] = view = new(land, paints, bridge, _isVeiled && world.IsForeign(entity.Id));
            AddChild(view);
            Covered?.Invoke(view.Outline(view.Half + 0.4f, 2.4f));
            if (world.Has<Site>(entity))
            {
                Covered?.Invoke(view.StoreGround);
            }
            if (!_isFirst && !world.IsForeign(entity.Id))
            {
                Moments.Moments.Show(Moment.BuildingPlaced, place);
            }
        }
        var (wasReady, isDown) = (view.IsReady || view.IsDown, world.Has<Demolition>(entity));
        view.Show((isDown ? Construction.Whole - Demolishing.Share(world, entity) : Construction.Share(world, entity)) / (float)Construction.Whole, isDown);
        if (view.IsReady && !wasReady && !isDown && !_isFirst && !world.IsForeign(entity.Id))
        {
            Moments.Moments.Show(Moment.BuildingReady, view.Position + (Vector3.Up * 5));
        }
    }

    public override void _Process(double delta)
    {
        foreach (var (id, bridge) in _bridges)
        {
            (bridge.IsHovered, bridge.Speed) = (id == Hovered || IsSelected(id), Speed);
        }
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        foreach (var (id, view) in _views)
        {
            // The stalls of a market, the rack of a clearing and the post of a square have no walls, so they hide nothing and stay.
            var hasWalls = view.Building is not ({ Role: Role.Market or Role.Square } or { Type: BuildingType.TrainingClearing or BuildingType.Yard });
            var apart = eye.DistanceTo(view.Position + (Vector3.Up * 2));
            view.IsOpen = OnlyOpen is { } only ? id == only : hasWalls && (IsSelected(id) || apart < (view.IsOpen ? CloseFrom : OpenFrom));
            view.IsHovered = id == Hovered;
            view.Speed = Speed;
            view.IsLit = Burning.Contains(id);
        }
    }

    private static Vector2[] Outline(BuildingView view)
    {
        var ground = view.Model.Ground;
        return
        [
            .. ((Vector2[])[ground.Position, new(ground.End.X, ground.Position.Y), ground.End, new(ground.Position.X, ground.End.Y)])
                .Select(corner => view.Transform * new Vector3(corner.X, 0, corner.Y)).Select(place => new Vector2(place.X, place.Z)),
        ];
    }
}
