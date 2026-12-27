using Godot;
using Terra.Game.Farms;
using Terra.Game.Goods;
using Terra.Game.Lamps;
using Terra.Game.Land;
using Terra.Play.Build;
using Terra.Play.Details;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;

namespace Terra.Game.Buildings;

/// <summary>
/// One building on the screen, from the first stakes to the ready house. Nothing of it appears or goes away in one
/// picture: <see cref="StageChange"/> says how much of each part stands.
/// </summary>
internal sealed partial class BuildingView : Node3D
{
    private const float FadeSeconds = 0.35f;

    // The bare earth, the base and the stakes of a new site.
    private const float GroundSeconds = 0.7f;

    private const int Whole = 4;

    // The border of a part that grows is soft, so it begins below the ground and ends over the top. See `fading.gdshader`.
    private const float Soft = 0.7f;
    private const float Inward = 0.012f;

    // More than the height of each building.
    private const float Everything = 1000;

    // A fire needs some time to catch and to die down.
    private const float FireSeconds = 1.8f;

    // Farther than this, nobody can see a pot on a shelf.
    private const float InteriorRange = 95;
    private const float SmallRange = 260;

    // On flatter ground, the picture of a building in the hand does not show the earth below it.
    private const float LeastBank = 0.3f;

    // A building that our people find comes softly, as a whole.
    private const float FoundSeconds = 1.6f;

    private readonly Paints _paints;
    private readonly MeshInstance3D _body = new();
    private readonly MeshInstance3D _roof = new();
    private readonly MeshInstance3D _interior = new();
    private readonly MeshInstance3D _flame = new() { Visible = false };
    private readonly MeshInstance3D _stage = new();
    private readonly MeshInstance3D _stageBefore = new();
    private readonly MeshInstance3D _yard;
    private readonly Banners? _banners;
    private readonly MeshInstance3D _stakes = new();
    private readonly MeshInstance3D _base = new();
    private readonly Appearance _inside = new(InteriorRange);
    private readonly Appearance _small = new(SmallRange);
    private bool _hasStakes = true;
    private int _stageShown = -1;
    private float _roofShown = 1;
    private readonly StageChange _change = new();
    private bool _isSettled;
    private float _ground;
    private float _found = 1;
    private bool _isForgotten;
    private float _yardShown = 1;
    private float _staked;
    private float _glow;
    private float _burning;
    private float _flameShown = -1;
    private float _furnished;
    private bool _isFirst = true;
    private Dictionary<Good, Transform3D>? _heaps;

    public BuildingView(LandView land, Paints paints, Building building, CityFlag? flag = null, bool isForeign = false, bool isNew = false)
    {
        (_paints, Building, IsForeign) = (paints, building, isForeign);
        _ground = _staked = isNew ? 0 : 1;
        Model = BuildingModel.Of(building.Type, building.Builders);
        var middle = building.Middle;
        var turned = new Transform3D(new Basis(Vector3.Up, BuildingModel.Angle(building.Degrees)), new(middle.X / 1000f, 0, middle.Z / 1000f));

        // Nobody cuts stones for a building of mud, straw or clay.
        var isOfEarth = building.Kind.Stage == 1 || building.Kind.Cost[Good.Clay] > 0;
        Ground = new(land.HeightAt, turned, Model.Yard, Model.Places["Door"].Origin, isOfEarth, new Vector2(building.Kind.Width, building.Kind.Depth) * (Terra.Sim.Terrain.Land.CellSize / 1000f));
        Transform = Ground.Place;
        _base.Mesh = Ground.IsStone ? Ground.Stones().Build() : null;
        AddChild(_yard = Yard(land, paints, building, Ground));
        if (Model.Yard.Tone is { } tone)
        {
            _yard.SetInstanceShaderParameter("own", tone);
        }
        _stakes.Mesh = Stakes.Around(Model.Ground);
        (_body.Mesh, _roof.Mesh, _interior.Mesh) = (Model.Part("Body"), Model.Part("Roof"), Model.Part("Interior"));
        _flame.Mesh = Model.Part("Flame");
        foreach (var part in (MeshInstance3D[])[_body, _roof, _interior, _flame, _stage, _stageBefore, _stakes, _base])
        {
            part.MaterialOverride = paints.Solid;
            AddChild(part);
        }
        foreach (var part in (MeshInstance3D[])[_body, _roof, _interior, _flame, _stage, _stageBefore])
        {
            part.Transform = Model.Fit;
        }
        if (flag is not null && Model.Places.Count(Banners.Place) > 0)
        {
            AddChild(_banners = new Banners(flag, Model.Places, paints));
        }
        // They keep this layer for ever. The engine forgets to part a mesh from a light when its layer changes, and then the
        // game crashes at its end. The shader keeps the light in the open rooms.
        _body.Layers = _interior.Layers = 1 | RoomLights.Layer;
        _interior.CastShadow = _flame.CastShadow = _stakes.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    public Building Building { get; }

    public bool IsForeign { get; }

    public BuildingModel Model { get; }

    /// <summary>The trodden earth or the stones that carry it.</summary>
    public SiteGround Ground { get; }

    /// <summary>The place, in metres, is between the walls.</summary>
    public bool Holds(Vector2 at) => Building.Holds(new(Mathf.FloorToInt(at.X * 1000), Mathf.FloorToInt(at.Y * 1000)));

    /// <summary>True shows the inside.</summary>
    public bool IsOpen { get; set; }

    public bool IsHovered { get; set; }

    /// <summary>The fire of the home or of the work burns.</summary>
    public bool IsLit { get; set; }

    public bool IsReady => _stageShown == Whole;

    /// <summary>It is ready, and the picture shows it too: nothing of the site is left.</summary>
    public bool IsWhole => IsReady && _change.IsDone;

    /// <summary>It has the see-through paint of a building in the hand.</summary>
    public bool IsGhost => _body.MaterialOverride == _paints.Ghost;

    /// <summary>How much of it stands, from 0 to 4.</summary>
    public int Stage => _stageShown;

    /// <summary>People take it down.</summary>
    public bool IsDown { get; private set; }

    /// <summary>The speed of the game, or 0 in a pause: the walls wait for the people who make them.</summary>
    public int Speed { get; set; } = 1;

    /// <summary>The rules know it no more, and what is left of it goes away.</summary>
    public bool IsGone { get; private set; }

    /// <summary>Shows the building at a part of its work, from 0 to 1000. A demolition goes the other way.</summary>
    public void Show(int progress, bool isDown = false)
    {
        // The stakes around it show the order before the first tile falls.
        IsDown = isDown;
        _hasStakes = isDown || _stageShown == 0;
        var stage = progress switch
        {
            <= 0 => 0,
            < 340 => 1,
            < 700 => 2,
            < 1000 => 3,
            _ => Whole,
        };
        if (stage == _stageShown)
        {
            return;
        }

        _stageShown = stage;
        _hasStakes = isDown || stage == 0;
        _change.Go(stage);
        _isSettled = false;
        DrawStages();
        if (_isFirst && IsInsideTree())
        {
            // The first picture comes before the first process of a new node, and a new site must not show whole in it.
            _Process(0);
        }
    }

    /// <summary>It stands since a long time, but our people see it now for the first time.</summary>
    public void BecomeFound() => _found = 0;

    /// <summary>It went away while nobody looked, and now somebody looks. So nobody sees how the walls fall.</summary>
    public void BecomeForgotten() => (IsGone, _isForgotten, _hasStakes, IsOpen, IsHovered, IsLit) = (true, true, false, false, false, false);

    /// <summary>The rules know this building no more. What is left of it goes away softly, and then this node too.</summary>
    public void Leave()
    {
        (IsGone, Speed) = (true, Math.Max(1, Speed));
        (_hasStakes, IsOpen, IsHovered, IsLit) = (false, false, false, false);
        _change.Go(StageChange.None);
        _isSettled = false;
    }

    /// <summary>Shows the ready building as a see-through shape in the color of an answer.</summary>
    public void BecomeGhost(Color answer)
    {
        Show(1000);
        if (!Ground.IsStone && Ground.Drop > LeastBank)
        {
            _base.Mesh = Patch.Of(Ground.Earth());
        }

        // Its paint does not ask where the room ends. It is not in the scene yet, so no light knows it.
        _body.Layers = _interior.Layers = 1;
        foreach (var part in GetChildren().OfType<MeshInstance3D>())
        {
            part.Visible = part == _body || part == _roof || part == _base;
            part.MaterialOverride = _paints.Ghost;
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            part.SetInstanceShaderParameter("answer", answer);
        }
    }

    // The engine starts the process of each node that comes to the scene. In a ghost, it would bring back the solid paint.
    public override void _Ready() => SetProcess(!IsGhost);

    public override void _Process(double delta)
    {
        var step = (float)delta / FadeSeconds;
        if (_isFirst && _ground > 0)
        {
            _staked = _hasStakes ? 1 : 0;
        }
        Find((float)delta);
        if (!_isSettled)
        {
            _change.Follow((float)delta * Speed);
            DrawStages();
            _isSettled = _change.IsDone;
        }
        DrawGround((float)delta);
        var far = GetViewport().GetCamera3D() is { } camera ? camera.GlobalPosition.DistanceTo(GlobalPosition) : 0;
        var inside = _inside.Follow(far, (float)delta);

        // The planks and the stones of the site lay where the beds come, so they go first.
        var furnished = _change is { Now: Whole, Before: StageChange.None } && !IsGone ? 1f : 0f;
        _furnished = _isFirst ? furnished : Mathf.MoveToward(_furnished, furnished, step * Math.Max(1, Speed));
        SetPart(_interior, Mathf.Min(_furnished, inside));
        _banners?.Show(_furnished * _found);
        var burning = IsLit && Stands(Whole) >= 1 ? 1f : 0f;
        _burning = _isFirst ? burning : Mathf.MoveToward(_burning, burning, (float)delta / FireSeconds);
        SetPart(_flame, Mathf.Min(_burning, Mathf.Min(_furnished, inside)));

        // The first stage has its own stakes. These ones wait until they stand.
        var isStaked = _hasStakes || (!IsGone && _change is { Before: 0, Risen: < 1 });
        _staked = Mathf.MoveToward(_staked, isStaked ? 1 : 0, step);
        SetPart(_stakes, Mathf.Min(_staked, _small.Follow(far, (float)delta)));

        // An open roof does not come back while the walls below it go away.
        var roof = IsOpen && IsReady ? 0f : IsGone || (_change.Now != Whole && Stands(Whole) > 0) ? _roofShown : 1f;
        if (_roofShown != roof)
        {
            SetRoof(_isFirst ? roof : Mathf.MoveToward(_roofShown, roof, step));
        }
        _isFirst &= delta <= 0;
        var glow = IsHovered ? 1f : 0f;
        if (_glow != glow)
        {
            _glow = Mathf.MoveToward(_glow, glow, step * 2.5f);
            foreach (var part in (MeshInstance3D[])[_body, _roof, _stage, _stageBefore, _stakes, _base])
            {
                part.SetInstanceShaderParameter("glow", _glow);
            }
        }
    }

    private void Find(float seconds)
    {
        var goal = _isForgotten ? 0f : 1f;
        if (_found != goal)
        {
            _found = Mathf.MoveToward(_found, goal, seconds / FoundSeconds);
            DrawStages();
        }
        if (_isForgotten && _found <= 0)
        {
            QueueFree();
        }
    }

    /// <summary>Where a good of the people who build here lies, on the site.</summary>
    public Transform3D SitePlace(Good good)
    {
        if (_heaps is null)
        {
            // The places count for all goods of the work, so a heap never moves when another one is empty.
            var goods = GoodKinds.All.Where(item => Building.Kind.Cost[item] > 0 || item == good).ToArray();
            var shelves = goods.Select(item => Model.Stock.Of(item, true)).ToArray();
            var places = Ground.Beside([.. goods.Select((item, i) => (shelves[i].Place.Origin, Stacks.Half(GoodLooks.Of(item, Building.Builders), shelves[i].Form)))]);
            _heaps = goods.Select((item, i) => (item, shelves[i].Place with { Origin = places[i] })).ToDictionary();
        }
        return _heaps.TryGetValue(good, out var place) ? place : Model.Stock.Of(good, true).Place;
    }

    // The feet of the people keep the ground around a house bare. It is one thing with the earth that rises to the floor.
    private static MeshInstance3D Yard(LandView land, Paints paints, Building building, SiteGround ground) => new()
    {
        Mesh = Patch.Below(land, building, 1.12f, 0.025f, more: ground.IsStone ? null : ground.Earth(), at: ground.Place),
        MaterialOverride = paints.Yard,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        TopLevel = true,
    };

    // How much of a stage stands now, from 0 to 1.
    private float Stands(int stage) => stage == _change.Now ? _change.Risen : stage == _change.Before ? _change.Left : 0;

    private void DrawStages()
    {
        DrawStage(_stage, _change.Now);
        DrawStage(_stageBefore, _change.Before);
        SetPart(_body, 1, Stands(Whole), _change.Before == Whole);
        SetRoof(_roofShown);
    }

    private void DrawStage(MeshInstance3D part, int stage)
    {
        var isThere = stage is 1 or 2 or 3;
        part.Mesh = isThere ? Model.Part($"Stage{stage}") : null;
        SetPart(part, isThere ? 1 : 0, Stands(stage), stage == _change.Before);
    }

    // The bare earth comes first and goes last.
    private void DrawGround(float seconds)
    {
        var goal = IsGone && !_isForgotten && _change.IsDone ? 0f : 1f;
        if (_ground == goal && goal > 0 && _yard.Visible && _yardShown == _found)
        {
            return;
        }
        _ground = Mathf.MoveToward(_ground, goal, seconds / GroundSeconds);
        _yardShown = _found;
        _yard.Visible = _ground * _found > 0;
        _yard.SetInstanceShaderParameter("shown", _ground * _found);
        SetPart(_base, _ground);
        if (IsGone && _ground <= 0)
        {
            QueueFree();
        }
    }

    // Each stage grows in its own height. The walls and the roof of the ready building are one thing.
    private float Top(MeshInstance3D part) => (part == _stage || part == _stageBefore) && part.Mesh is { } mesh ? (Model.Fit * mesh.GetAabb()).End.Y : Model.Height;

    private void SetRoof(float shown)
    {
        _roofShown = shown;
        SetPart(_roof, shown, Stands(Whole), _change.Before == Whole);
    }

    /// <param name="part">The part.</param>
    /// <param name="shown">How much of its points show, from 0 to 1.</param>
    /// <param name="stands">How much of it stands, from the ground up.</param>
    /// <param name="goes">Another part comes in its place.</param>
    private void SetPart(MeshInstance3D part, float shown, float stands = 1, bool goes = false)
    {
        shown *= _found;
        part.Visible = shown > 0 && stands > 0;
        var isSoft = shown < 1 || stands < 1 || goes;
        var isFire = part == _flame;
        var paint = isFire ? _paints.Fire : isSoft ? _paints.Fading : _paints.Solid;
        if (part.Visible && (isSoft || (isFire && _flameShown != shown) || part.MaterialOverride != paint))
        {
            part.MaterialOverride = paint;
            part.SetInstanceShaderParameter("shown", shown);
            if (isFire)
            {
                _flameShown = shown;
                return;
            }
            part.SetInstanceShaderParameter("built", stands < 1 ? Mathf.Lerp(-Soft, Top(part) + Soft, stands) : Everything);
            part.SetInstanceShaderParameter("inward", goes ? Inward : 0);
        }
    }
}
