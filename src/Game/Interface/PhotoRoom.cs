using Godot;
using Terra.Game.People;

namespace Terra.Game.Interface;

/// <summary>A small room with a camera and a soft sun. One thing after another sits in it for a photo.</summary>
internal abstract partial class PhotoRoom : SubViewport
{
    public const int Pixels = 288;
    private bool _isGone;

    protected PhotoRoom()
    {
        Size = new(Pixels, Pixels);
        OwnWorld3D = true;
        TransparentBg = true;
        Msaa3D = Msaa.Msaa4X;
        RenderTargetUpdateMode = UpdateMode.Disabled;
        AddChild(new DirectionalLight3D { RotationDegrees = new(-42, -14, 0), LightColor = new Color(1, 0.93f, 0.8f), LightEnergy = 1.35f, ShadowEnabled = true });
    }

    /// <summary>The frames that the card draws from the moment when the thing sits down until its picture is there.</summary>
    public abstract int Frames { get; }

    /// <summary>Nobody waits for a photo.</summary>
    public virtual void Rest() => RenderTargetUpdateMode = UpdateMode.Disabled;

    /// <summary>
    /// Brings the picture back to the processor, which makes the smaller copies for a small button. The card sends it some
    /// frames later. To wait for it would stop the game.
    /// </summary>
    public void Develop(ImageTexture photo)
    {
        // With no screen, as in the install test, the card makes no picture.
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }
        if (RenderingServer.GetRenderingDevice() is not { } card)
        {
            // An old card uses the other way of Godot to draw, which can only wait.
            Finish(photo, GetTexture().GetImage());
            return;
        }
        var picture = RenderingServer.TextureGetRdTexture(GetTexture().GetRid());
        card.TextureGetDataAsync(picture, 0, Callable.From((byte[] bytes) =>
        {
            // The card can call this when the game closes and Godot is almost gone, so nothing here may touch Godot first.
            if (_isGone)
            {
                return;
            }

            // The card still draws the frame before with the old picture. So the new one takes its place a little later.
            Callable.From(() =>
            {
                if (!_isGone)
                {
                    Finish(photo, Image.CreateFromData(Pixels, Pixels, false, Image.Format.Rgba8, bytes));
                }
            }).CallDeferred();
        }));
    }

    public override void _ExitTree() => _isGone = true;

    protected static Godot.Environment Air() => new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color,
        BackgroundColor = new Color(0, 0, 0, 0),
        AmbientLightSource = Godot.Environment.AmbientSource.Color,
        AmbientLightColor = new Color(0.80f, 0.82f, 0.95f),
        AmbientLightEnergy = 0.62f,
    };

    /// <summary>What a button shows of the picture.</summary>
    protected virtual Image Cut(Image image) => image;

    private void Finish(ImageTexture photo, Image image)
    {
        image.Convert(Image.Format.Rgba8);
        image = Cut(image);
        image.GenerateMipmaps();
        photo.SetImage(image);
    }
}

/// <summary>The room for buildings and goods. The camera looks from the front and a little from the side, as for a catalog.</summary>
internal sealed partial class ThingRoom : PhotoRoom
{
    private readonly Camera3D _lens = new() { Projection = Camera3D.ProjectionType.Orthogonal, Near = 1, Far = 140, Environment = Air() };
    private Node3D? _thing;

    public ThingRoom() => AddChild(_lens);

    public override int Frames => 2;

    public void Sit(Node3D thing, float tilt)
    {
        Clear();
        AddChild(_thing = thing);
        var turn = new Basis(Vector3.Up, 0.6f) * new Basis(Vector3.Right, -tilt);
        var (middle, length) = Fit(Bounds(thing), turn);
        _lens.Size = length * 1.05f;
        _lens.Transform = new(turn, (turn * new Vector3(middle.X, middle.Y, 0)) + (turn.Z * 60));
        RenderTargetUpdateMode = UpdateMode.Once;
    }

    // The box of a thing is larger than what the camera sees of it, and each thing must fill its button.
    protected override Image Cut(Image image)
    {
        const int air = 2;
        const byte clear = 40;
        var (bytes, low, high) = (image.GetData(), new Vector2I(Pixels, Pixels), new Vector2I(-1, -1));
        for (var i = 0; i < Pixels * Pixels; i++)
        {
            if (bytes[(i * 4) + 3] > clear)
            {
                var at = new Vector2I(i % Pixels, i / Pixels);
                (low, high) = (low.Min(at), high.Max(at));
            }
        }
        if (high.X < 0)
        {
            return image;
        }
        var size = high - low + Vector2I.One;
        var side = Mathf.Max(size.X, size.Y) + (2 * air);
        var cut = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        cut.BlitRect(image, new(low, size), ((Vector2I.One * side) - size) / 2);
        return cut;
    }

    public override void Rest()
    {
        base.Rest();
        Clear();
    }

    private void Clear()
    {
        _thing?.Free();
        _thing = null;
    }

    private static (Vector2 Middle, float Length) Fit(Aabb box, Basis turn)
    {
        var (low, high) = (new Vector2(float.MaxValue, float.MaxValue), new Vector2(float.MinValue, float.MinValue));
        for (var i = 0; i < 8; i++)
        {
            var point = turn.Inverse() * box.GetEndpoint(i);
            low = low.Min(new Vector2(point.X, point.Y));
            high = high.Max(new Vector2(point.X, point.Y));
        }
        var size = high - low;
        return ((low + high) / 2, Mathf.Max(size.X, size.Y));
    }

    private static Aabb Bounds(Node3D thing)
    {
        Aabb? all = null;
        foreach (var part in thing.GetChildren().OfType<MeshInstance3D>())
        {
            var box = part.Transform * part.GetAabb();
            all = all?.Merge(box) ?? box;
        }
        return thing.Transform * (all ?? new Aabb());
    }
}

/// <summary>The room for people. Its crowd shares the models of the city, because to read them again takes long.</summary>
internal sealed partial class PersonRoom : PhotoRoom
{
    private readonly Crowd _sitter;
    private readonly Camera3D _lens = new() { Fov = 14, Near = 0.5f, Far = 20, Environment = Air() };

    public PersonRoom()
        : this(new PeopleModels())
    {
    }

    public PersonRoom(PeopleModels models)
    {
        AddChild(_sitter = new Crowd(models));
        AddChild(_lens);
        ProcessMode = ProcessModeEnum.Disabled;
    }

    // The crowd puts a new person in the picture one frame later.
    public override int Frames => 3;

    public void Sit(int id, Look look)
    {
        var eye = look.Height * 0.86f;
        _lens.LookAtFromPosition(new(1.1f, eye + 0.12f, 2.9f), new(0, eye, 0));
        _sitter.Show([new PersonView(id, Vector3.Zero, 0.1f, look, Move.Idle)]);
        ProcessMode = ProcessModeEnum.Inherit;
        RenderTargetUpdateMode = UpdateMode.Always;
    }

    public override void Rest()
    {
        base.Rest();
        ProcessMode = ProcessModeEnum.Disabled;
    }
}
