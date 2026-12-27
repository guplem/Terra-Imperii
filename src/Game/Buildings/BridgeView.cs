using Godot;
using Terra.Game.Farms;
using Terra.Game.Land;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;

namespace Terra.Game.Buildings;

/// <summary>
/// One bridge on the screen, from the first log to the ready one. The people bring each thing in their hands to its place.
/// </summary>
internal sealed partial class BridgeView : Node3D
{
    private const float FadeSeconds = 0.6f;

    // The form of the posts in `footbridge.py`: from the middle, over the floor and below it, and how far the foot goes out.
    private const float Side = 1.09f;
    private const float Top = 1.1f;
    private const float Deep = 4.6f;
    private const float Foot = 0.42f;

    // The snow of a thing counts from its origin, and the floor of a bridge must have some.
    private const float Below = 4;

    private readonly LandView _land;
    private readonly Paints _paints;
    private readonly DeckWork _work;
    private readonly bool _isVeiled;
    private readonly DeckMeshes _meshes;
    private readonly MeshInstance3D _whole = new() { Visible = false };
    private readonly MeshInstance3D _yard;
    private readonly Vector2 _front;
    private readonly Vector2 _ahead;
    private float _progress = -1;
    private readonly SteadyShare _steady = new(0);
    private float _left = 1;
    private float _glow;
    private int _piles;
    private DeckCrew? _crew;
    private DeckItems? _items;
    private bool _isDown;

    // The last part of the ready bridge that is not there yet, when people stop to take it down.
    private float _missing;

    // The part of the work that is done in the rules, but nobody is there to show it.
    private float _owed;
    private float _tried;

    /// <param name="land">The ground.</param>
    /// <param name="paints">The materials.</param>
    /// <param name="building">The bridge.</param>
    /// <param name="isVeiled">It belongs to others, and it hides where nobody of the city has been.</param>
    public BridgeView(LandView land, Paints paints, Building building, bool isVeiled = false)
    {
        (_land, _paints, Building, _isVeiled) = (land, paints, building, isVeiled);
        _work = new(building);
        _meshes = new(_work, DeckPieces.Of(ModelNames.Of(building.Type, building.Builders)), Place, building.Column + building.Row);
        _ahead = building.Turn switch { 0 => Vector2.Up, 1 => Vector2.Right, 2 => Vector2.Down, _ => Vector2.Left };
        var middle = new Vector2(building.Middle.X, building.Middle.Z) / 1000;
        _front = middle - (_ahead * _work.Length / 2);
        Position = new(middle.X, _land.FloorOf(building, _front.X, _front.Y) - Below, middle.Y);

        // The feet of the people keep the ground bare, also a little before the first board.
        Cell[] earth = [.. building.Cells().Where(cell => !Crossings.IsOver(building, cell)), .. Crossings.Mouths(building)];
        _yard = new MeshInstance3D
        {
            Mesh = Patch.Over(land, earth, 3, 1.12f, 0.025f),
            MaterialOverride = paints.Yard,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            TopLevel = true,
        };
        _whole.MaterialOverride = paints.Solid;
        foreach (var part in (MeshInstance3D[])[_yard, _whole])
        {
            AddChild(part);
        }
    }

    public Building Building { get; }

    public bool IsHovered { get; set; }

    /// <summary>The speed of the game, or 0 in a pause.</summary>
    public int Speed { get; set; } = 1;

    public bool IsReady => _progress >= 1;

    public bool IsDown => _isDown;

    /// <summary>The rules know it no more, and what is left of it goes away.</summary>
    public bool IsGone { get; private set; }

    /// <summary>Shows the bridge at a part of its work, from 0 to 1.</summary>
    /// <param name="progress">How much of the bridge stands. The builders need more than whole numbers for an even walk.</param>
    /// <param name="isDown">People take it down.</param>
    public void Show(float progress, bool isDown = false)
    {
        var isFirst = _progress < 0;
        _progress = progress;
        if (isFirst)
        {
            _steady.Jump(_progress);
        }
        if (_isDown && !isDown && _progress >= 1 && Shown < 1)
        {
            // The rules use the whole bridge at once, so it comes back softly, and the people walk away.
            (_isDown, _missing) = (false, 1);
            _steady.Jump(1);
            _crew?.Abandon();
        }
        if (_progress < 1 && (_crew is null || _isDown != isDown))
        {
            Begin(isDown);
        }
        if (isFirst)
        {
            Draw();
        }
    }

    /// <summary>What is left of it goes away softly, and then this node too.</summary>
    public void Leave()
    {
        (IsGone, IsHovered) = (true, false);
        if (_isDown)
        {
            _progress = 0;
        }
        else if (!IsReady)
        {
            _crew?.Abandon();
        }
        _land.StirAt(this, []);
    }

    public void BecomeGhost(Color answer)
    {
        Show(1);
        foreach (var part in GetChildren().OfType<MeshInstance3D>())
        {
            part.Visible = part == _whole;
            part.MaterialOverride = _paints.Ghost;
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            part.SetInstanceShaderParameter("answer", answer);
        }
        _land.StirAt(this, []);
    }

    // The engine starts the process of each node that comes to the scene, and a ghost needs none.
    public override void _Ready() => SetProcess(_whole.MaterialOverride != _paints.Ghost);

    /// <summary>The place in metres from the middle line and from the front end.</summary>
    public Vector2 Local(Vector2 at) => new((at - _front).Dot(_ahead.Orthogonal()), (at - _front).Dot(_ahead));

    public Vector2 World(float lateral, float along) => _front + (_ahead.Orthogonal() * lateral) + (_ahead * along);

    /// <summary>The height for the feet of a builder: on the floor that already lies, or on the ground.</summary>
    public float StandAt(Vector2 at) => Local(at).Y is var along && along >= 0 && along <= (IsReady || _crew is null ? _work.Length : _crew.FloorTo) + 0.4f
        ? _land.FloorOf(Building, at.X, at.Y)
        : _land.HeightAt(at.X, at.Y);

    /// <summary>A person comes to work here.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="at">The place of the body now.</param>
    /// <param name="size">The height of the body, as a part of the usual one.</param>
    public void Join(int person, Vector2 at, float size)
    {
        if (!IsReady && _crew is not null)
        {
            var here = Local(at);
            _crew.Join(person, new(here.X, here.Y), size);
        }
    }

    /// <summary>The person has another task, and goes back to the bank after the own piece.</summary>
    public void Quit(int person) => _crew?.Leave(person);

    /// <summary>The player takes the body of this person.</summary>
    public void Drop(int person) => _crew?.Drop(person);

    /// <summary>What the body of a builder does now, or null for a person who is not on the bridge.</summary>
    public (Vector2 At, Vector2? Face, DeckHands Hands, float? Beat)? BodyOf(int person)
    {
        if (_crew?.People.Contains(person) != true)
        {
            return null;
        }
        var body = _crew.At(person);
        return (World(body.Feet.X, body.Feet.Y), body.Face is { } face ? (_ahead.Orthogonal() * face.X) + (_ahead * face.Y) : null, body.Hands, body.Beat);
    }

    /// <summary>The stack of the wood that the carriers bring, beside the way to the bridge. More blocks go away from the water.</summary>
    public Transform3D Store
    {
        get
        {
            var at = World(-3.2f, 0.4f);
            return new(new Basis(Vector3.Up, Mathf.Atan2(_ahead.Y, -_ahead.X)), new(at.X, _land.HeightAt(at.X, at.Y), at.Y));
        }
    }

    /// <summary>The four corners of the ground that it covers.</summary>
    /// <param name="wide">From the middle line to the sides.</param>
    /// <param name="more">The ground before both ends.</param>
    public Vector2[] Outline(float wide, float more = 0) =>
        [World(-wide, -more), World(wide, -more), World(wide, _work.Length + more), World(-wide, _work.Length + more)];

    /// <summary>The four corners of the ground below the stack.</summary>
    public Vector2[] StoreGround => [World(-4.4f, -4.6f), World(-2, -4.6f), World(-2, 2.1f), World(-4.4f, 2.1f)];

    public override void _Process(double delta)
    {
        _missing = Mathf.MoveToward(_missing, 0, (float)delta / FadeSeconds);
        if (IsGone && _crew is not { People.Count: > 0 } && (!_isDown || Shown <= 0))
        {
            _left = Mathf.MoveToward(_left, 0, (float)delta / FadeSeconds);
            Draw();
            if (_left <= 0)
            {
                QueueFree();
            }
        }
        else if (_crew is not null)
        {
            var before = Done;
            _steady.Follow(_progress, (float)delta * Speed);
            Work(_crew, before < 1 ? Mathf.Clamp((Done - before) / (1 - before), 0, 1) : 0, (float)delta * Speed);
            if (IsReady && Shown >= 1 && _missing <= 0 && _crew.People.Count == 0)
            {
                _items?.QueueFree();
                (_crew, _items) = (null, null);
            }
        }
        var glow = IsHovered ? 1f : 0f;
        if (_glow != glow)
        {
            _glow = Mathf.MoveToward(_glow, glow, (float)delta * 7);
            foreach (var part in Parts)
            {
                part.SetInstanceShaderParameter("glow", _glow);
            }
        }
    }

    private float Shown => _steady.Value;

    private float Done => _isDown ? 1 - Shown : Shown;

    private IEnumerable<MeshInstance3D> Parts => (_items?.GetChildren().OfType<MeshInstance3D>() ?? []).Append(_whole);

    private void Begin(bool isDown)
    {
        _items?.QueueFree();
        (_isDown, _owed, _tried, _piles) = (isDown, 0, 0, -1);
        _crew = new(_work, isDown, Bed);
        if (Done > 0)
        {
            _crew.Skip(Done);
        }
        _items = new(_work, _crew, _meshes, at => Place(at.X, at.Z, at.Y)) { Paint = (part, shown) => Paint(part, Mathf.Min(shown, _left)) };
        AddChild(_items);
    }

    // The rules only say how much is done. The crew needs some seconds for it, so it gets that part of the seconds that it
    // still needs. In this way, the last board lies at the moment at which the bridge is ready.
    private void Work(DeckCrew crew, float share, float seconds)
    {
        _owed = 1 - ((1 - _owed) * (1 - share));
        if ((IsReady || IsGone) && _owed <= 0)
        {
            foreach (var person in crew.People)
            {
                crew.Leave(person);
            }
        }
        if (crew.HasWorkers)
        {
            crew.Follow(_owed, seconds);
            (_owed, _tried) = (0, 0);
        }
        else
        {
            crew.Pass(0, seconds);

            // The player builds alone and has no way on the unfinished floor, so each thing comes when its work is done.
            // The look ahead is slow, so it only happens after some more work. The last builders first put their pieces down,
            // because their bodies would jump.
            if (crew.People.Count == 0 && (_owed > _tried + 0.02f || (_owed >= 1 && _tried < 1)))
            {
                _owed = crew.Skip(_owed) ? 0 : _owed;
                _tried = _owed;
            }
        }
        Draw(seconds);
    }

    // The height of the ground below a place of the floor.
    private float Bed(float along)
    {
        var (left, right) = (World(-Side - Foot, along), World(Side + Foot, along));
        return ((_land.HeightAt(left.X, left.Y) + _land.HeightAt(right.X, right.Y)) / 2) - _land.FloorOf(Building, left.X, left.Y);
    }

    private void Draw(float seconds = 0)
    {
        // A ready bridge is one mesh.
        var isWhole = Shown >= 1;
        if (isWhole)
        {
            _whole.Mesh ??= _meshes.Whole();
        }
        Paint(_whole, isWhole ? Mathf.Min(_left, 1 - _missing) : 0);
        _yard.SetInstanceShaderParameter("shown", Mathf.Min(_left, Shown * 40));
        if (_items is not null)
        {
            _items.Visible = !isWhole || _missing > 0;
            if (!isWhole && _left >= 1)
            {
                _items.Follow(seconds);
            }
            if (_left < 1)
            {
                foreach (var part in Parts.Where(part => part != _whole && part.Visible))
                {
                    Paint(part, _left);
                }
            }
        }
        var piles = StandingPiles().Count();
        if (piles != _piles && !IsGone)
        {
            _piles = piles;
            Stir();
        }
    }

    // The piles that stand in the bed of the river, also while people still hit them.
    private IEnumerable<(int Side, float Along)> StandingPiles()
    {
        foreach (var piece in _work.Pieces.Where(piece => piece.Part == DeckPart.Piles))
        {
            for (var side = 0; side < 2; side++)
            {
                var pose = Shown >= 1 || _crew is null ? null : _crew.PoseOf(new(DeckPart.Piles, piece.Span, side));
                if (Shown >= 1 || (pose is { } now && Mathf.Abs(now.Front.Z - now.Tail.Z) < 0.5f))
                {
                    yield return ((side * 2) - 1, piece.To);
                }
            }
        }
    }

    private void Paint(MeshInstance3D part, float shown)
    {
        part.Visible = shown > 0;
        part.MaterialOverride = _isVeiled ? _paints.Theirs : shown < 1 ? _paints.Fading : _paints.Solid;
        part.SetInstanceShaderParameter("shown", Mathf.Clamp(shown, 0, 1));
        part.SetInstanceShaderParameter("built", 1000f);
        part.SetInstanceShaderParameter("glow", _glow);
    }

    // The river makes foam at the piles that stand in it.
    private void Stir()
    {
        List<Vector2> places = [];
        foreach (var (side, along) in StandingPiles())
        {
            var post = World(side * Side, along);
            var (water, top) = (_land.WaterAt(post.X, post.Y), _land.FloorOf(Building, post.X, post.Y) + Top);
            var at = World(side * (Side + (Foot * (top - water) / (Top + Deep))), along);
            if (_land.DepthAt(at.X, at.Y) > 0)
            {
                places.Add(at);
            }
        }
        _land.StirAt(this, places);
    }

    // From the bridge to this node.
    private Vector3 Place(float lateral, float along, float high)
    {
        var at = World(lateral, along);

        // Before the first board, a thing lies on the ground.
        var floor = along < 0 ? _land.HeightAt(at.X, at.Y) : _land.FloorOf(Building, at.X, at.Y);
        return new Vector3(at.X, floor + high, at.Y) - Position;
    }
}
