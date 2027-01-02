using System.Diagnostics;
using Godot;
using Terra.Game.Camera;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Transport;
using Terra.Game.People;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Inspect;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Inspect;

/// <summary>Asks the screen for what only it knows.</summary>
internal sealed class InspectProbe(
    Viewport viewport, PlayState play, StrategyCamera camera, LandView land, CityView city, PeopleView people, Crowd crowd,
    CartsView carts, WildHerdsView herds, Pointer pointer, DirectControl direct, Func<double> ticks)
{
    private readonly FrameLog _frames = new();
    private ulong _last;
    private double _ownMs;

    public void Watch(bool isOn)
    {
        _frames.Clear();
        _last = 0;
        if (Arguments.Value("measure") is null)
        {
            RenderingServer.ViewportSetMeasureRenderTime(viewport.GetViewportRid(), isOn);
        }
    }

    /// <summary>The shapes of the next step of F3. Nothing of them exists before this.</summary>
    public InspectShapesView Shapes() => new(play.World, land, city, people, () => direct.Person != 0 ? direct.Place : new(camera.Shown.X, camera.Shown.Z));

    /// <summary>Call it in each picture.</summary>
    public void Count()
    {
        var now = Time.GetTicksUsec();
        if (_last != 0)
        {
            _frames.Add((now - _last) / 1e6);
        }
        _last = now;
    }

    public IReadOnlyList<string> Read()
    {
        var watch = Stopwatch.StartNew();
        var world = play.World;
        var eye = viewport.GetCamera3D();
        var mouse = Input.MouseMode == Input.MouseModeEnum.Captured ? viewport.GetVisibleRect().Size / 2 : viewport.GetMousePosition();
        var aim = pointer.At(eye, mouse);
        var selected = play.Selection.Items;
        var thing = direct.Person != 0 ? direct.Person : selected.Count > 0 ? selected[0] : aim.Target;
        var isLed = direct.Person != 0;
        var view = camera.Shown;
        if (isLed)
        {
            var away = eye.GlobalBasis.Z;
            var body = direct.Place;
            view = new(body.X, body.Y, Mathf.Max(StrategyCamera.NearestZoom, eye.GlobalPosition.DistanceTo(new(body.X, land.FloorAt(body.X, body.Y), body.Y))), Mathf.Atan2(away.X, away.Z), Mathf.Max(0.02f, Mathf.Asin(away.Y)));
        }
        var (fps, slowest, longest) = _frames.Read();
        if (fps <= 0)
        {
            // Nobody measures while F3 is off. The engine still counts.
            fps = Engine.GetFramesPerSecond();
        }
        var rid = viewport.GetViewportRid();
        var peopleSteps = new int[PeopleModels.Levels + 1];
        crowd.CountDetails(peopleSteps);
        var treeSteps = new int[ForestView.Steps];
        land.Forest.CountDetails(treeSteps);
        bool IsSeen(Vector3 place) => eye.IsPositionInFrustum(place);
        int Seen<T>()
            where T : class =>
            world.All<T>().Count(item => world.TryGet<Position>(item.Entity, out var at) && IsSeen(new(at.X / 1000f, land.FloorAt(at.X / 1000f, at.Z / 1000f) + 0.5f, at.Z / 1000f)));
        var window = DisplayServer.WindowGetSize();
        var facts = new InspectFacts
        {
            Version = Hud.Version,
            Ticks = ticks(),
            Speed = play.Clock.IsPaused ? 0 : play.Clock.Speed,
            Players = play.Party?.Players.Count ?? 0,
            IsHost = play.Party?.IsHost ?? false,
            View = view.ToString(),
            IsLed = isLed,
            Below = ((int)(aim.Ground.X * 1000), (int)(aim.Ground.Z * 1000)),
            Fps = fps,
            SlowestFps = slowest,
            LongestMs = longest,
            ProcessorMs = RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid) + RenderingServer.GetFrameSetupTimeCpu(),
            CardMs = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid),
            TickMs = play.Clock.LastTickSeconds * 1000,
            Triangles = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
            DrawCalls = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
            MemoryMb = System.Environment.WorkingSet / (1024 * 1024),
            OwnMs = _ownMs,
            PeopleSeen = people.Figures.Count(figure => figure.Shown >= 1 && IsSeen(figure.Place + Vector3.Up)),
            AnimalsSeen = herds.Animals.Count(animal => IsSeen(animal.Place)),
            TreesSeen = Seen<Tree>(),
            PilesSeen = Seen<Pile>(),
            BuildingsSeen = city.Views.Values.Count(building => IsSeen(building.Position + Vector3.Up)),
            CartsSeen = carts.Places.Count(cart => IsSeen(cart.Place.Origin)),
            Quality = Picture.Choice.Shown.ToString(),
            IsLowered = Picture.Choice.Lowered is not null,
            Scale = viewport.Scaling3DScale,
            Limit = Engine.MaxFps,
            PeopleDetails = peopleSteps,
            TreeDetails = treeSteps,
            PlantReach = Picture.Details.PlantReach,
            ShadowReach = Picture.Details.ShadowReach,
            Grass = Picture.Details.Grass,
            Card = RenderingServer.GetVideoAdapterName(),
            Processor = OS.GetProcessorName(),
            Window = (window.X, window.Y),
            Floor = city.Views.TryGetValue(thing, out var shown) ? shown.Position.Y : null,
        };
        var lines = InspectLines.Of(world, facts, thing);
        _ownMs = watch.Elapsed.TotalMilliseconds;
        return lines;
    }
}
