using Godot;
using Terra.Game.Animals;
using Terra.Game.Buildings;
using Terra.Game.Curtains;
using Terra.Game.Water;
using Terra.Game.Goods;
using Terra.Game.Graves;
using Terra.Play.Build;
using Terra.Game.People;
using Terra.Game.Shell;
using Terra.Game.Transport;
using Terra.Play.Pets;
using Terra.Play.Pictures;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Terra.Sim.Lives;

namespace Terra.Game.Interface;

/// <summary>
/// Takes a small photo of each building, good and person, so the pictures of the buttons are always the same as the
/// things of the world. A button gets its picture at once: first a quiet gray sign, and later the photo in its place.
/// One photo after another keeps the game fluid, and most of them are ready before the player opens a menu.
/// </summary>
internal sealed partial class IconStudio : Node
{
    private readonly Dictionary<object, ImageTexture> _photos = [];
    private readonly Dictionary<object, PhotoJob> _waiting = [];
    private readonly PhotoOrder<object> _queue = new();
    private readonly Dictionary<SignShape, Image> _signs = [];
    private readonly Dictionary<object, Node3D> _made = [];
    private readonly StandardMaterial3D _paint = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 };
    private readonly StandardMaterial3D _soil = new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1, CullMode = BaseMaterial3D.CullModeEnum.Disabled, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
    private readonly ShaderMaterial _road = new();
    private readonly ShaderMaterial[] _canal = [];
    private readonly ThingRoom _things = new();
    private readonly PersonRoom? _people;
    private PhotoJob? _open;
    private int _satAt;
    private bool _hasPerson;

    public IconStudio()
    {
    }

    public IconStudio(Paints paints, PeopleModels models)
    {
        _road = paints.Make("res://Buildings/road.gdshader");
        _road.SetShaderParameter("is_photo", true);
        _canal = [paints.Make("res://Water/bank.gdshader"), paints.Make("res://Water/canal_water.gdshader")];
        foreach (var material in _canal)
        {
            material.SetShaderParameter("is_photo", true);
        }
        _people = new PersonRoom(models);
    }

    /// <summary>Some photos still wait, so a panel can show a gray sign.</summary>
    public bool IsBusy => _open is not null || _queue.Count > 0;

    /// <summary>The player still sees a gray sign in the place of a photo.</summary>
    public bool IsAsked => _open is not null || _queue.IsAsked;

    public override void _Ready()
    {
        AddChild(_things);
        AddChild(_people);
    }

    /// <summary>A building as the city makes it.</summary>
    public Texture2D Of(Design design) => Of(design.Type, design.People ?? CityLook.Civilization);

    /// <summary>A building of the world, with the look of the people who built it.</summary>
    public Texture2D Of(Building building) => Of(building.Type, building.Builders);

    /// <summary>The grave of the people who made it.</summary>
    public Texture2D Of(Grave grave) => Made(("grave", grave.Builders), SignShape.Ground, () => Parts(GraveModel.Of(grave.Builders).Mound, GraveModel.Of(grave.Builders).Stone), 0.35f, isAsked: true);

    /// <summary>A good as the city makes it.</summary>
    public Texture2D Of(Good good) => Of(good, CityLook.Civilization);

    /// <summary>A good of a people. Two peoples with the same look share the photo.</summary>
    public Texture2D Of(Good good, Civilization people) => Photo(good, people, isAsked: true);

    private ImageTexture Photo(Good good, Civilization people, bool isAsked)
    {
        var look = GoodLooks.Of(good, people);
        return Photo(look, SignShape.Good, _things, () => true, () => _things.Sit(HeapOf(look), look.Tilt), isAsked);
    }

    /// <summary>A basket for all food, because no single food is in each city.</summary>
    public Texture2D OfFood() => Photo("food", SignShape.Good, _things, () => true, () => _things.Sit(Parts(GoodLook.Built(GoodSigns.FoodBasket)), 0.35f));

    /// <summary>A crate for all that people build with and make things from.</summary>
    public Texture2D OfMaterials() => Photo("materials", SignShape.Good, _things, () => true, () => _things.Sit(Parts(GoodLook.Built(GoodSigns.Crate)), 0.35f));

    /// <summary>Tools of all kinds.</summary>
    public Texture2D OfTools() => Photo("tools", SignShape.Good, _things, () => true, () => _things.Sit(Parts(GoodLook.Built(GoodSigns.CrossedTools)), 0.2f));

    /// <summary>A cart or an animal with no load.</summary>
    public Texture2D Of(CarrierType type) => Photo(type, SignShape.Good, _things, () => true, () => _things.Sit(Cart(type), 0.45f));

    /// <summary>The same for the number of a carrier, also when it is gone.</summary>
    public Texture2D OfCart(Sim.Core.World world, int id) => Of(world.TryGet<Carrier>(new(id), out var carrier) ? carrier.Type : CarrierType.HandCart);

    /// <summary>A dog or a cat, from the side.</summary>
    public Texture2D Of(PetKind pet) => Photo(pet, SignShape.Good, _things, () => true, () => _things.Sit(Animal(pet), 0.12f));

    /// <summary>Somebody of a city, as the person looks now.</summary>
    public Texture2D OfPerson(Sim.Core.World world, int id)
    {
        var citizen = world.Get<Sim.Citizens.Citizen>(new(id));
        return Of(id, Looks.Of(world, id, citizen.Sex == Sim.Citizens.Sex.Male, Sim.Citizens.Body.Age(citizen, world.Now), Looks.IsWarm(world, id)));
    }

    /// <summary>A person from the chest up.</summary>
    public Texture2D Of(int id, Look look)
    {
        if (!_hasPerson)
        {
            // The card prepares its work for the first person, and that stops the picture. Now the game still loads.
            _hasPerson = true;
            _people!.Sit(id, look);
        }
        return Photo(look, SignShape.Person, _people!, () => true, () => _people!.Sit(id, look));
    }

    /// <summary>The player can open a menu with these buildings soon, so their photos come when nobody waits for another one.</summary>
    public void Prepare(IEnumerable<Design> designs)
    {
        foreach (var design in designs)
        {
            Photo(design.Type, design.People ?? CityLook.Civilization, isAsked: false);
        }
    }

    /// <summary>The same for the goods on the buttons of the menu.</summary>
    public void Prepare(IEnumerable<Good> goods)
    {
        foreach (var good in goods)
        {
            Photo(good, CityLook.Civilization, isAsked: false);
        }
    }

    private ImageTexture Of(BuildingType type, Civilization builders) => Photo(type, builders, isAsked: true);

    private ImageTexture Photo(BuildingType type, Civilization builders, bool isAsked) => BuildingKinds.RoleOf(type) switch
    {
        Role.Road => Made((type, builders), SignShape.Ground, Road, 0.75f, isAsked),
        Role.Canal => Made((type, builders), SignShape.Ground, () => CanalMesh.Photo(_canal), 0.75f, isAsked),
        _ when BuildingKinds.Of(type, builders).Deck is not null => Made((type, builders), SignShape.Building, () => Bridge(ModelNames.Of(type, builders)), 0.6f, isAsked),
        _ => Photo((type, builders), SignShape.Building, _things, () => BuildingModel.IsReady(type, builders), () => _things.Sit(House(BuildingModel.Of(type, builders)), 0.6f), isAsked),
    };

    // Code makes these forms, and that takes longer than a frame. So it happens at once, while the game still loads.
    private ImageTexture Made(object key, SignShape sign, Func<Node3D> make, float tilt, bool isAsked)
    {
        if (!_photos.ContainsKey(key))
        {
            _made[key] = make();
        }
        return Photo(key, sign, _things, () => true, () => _things.Sit(_made[key], tilt), isAsked);
    }

    private Image SignOf(SignShape shape) => _signs.TryGetValue(shape, out var known) ? known : _signs[shape] = PhotoSign.Of(shape);

    private ImageTexture Photo(object key, SignShape sign, PhotoRoom room, Func<bool> isReady, Action sit, bool isAsked = true)
    {
        if (!_photos.TryGetValue(key, out var photo))
        {
            // Each one needs a texture of its own, because the real picture takes its place later.
            _photos[key] = photo = ImageTexture.CreateFromImage(SignOf(sign));
            _waiting[key] = new(photo, room, isReady, sit);
        }
        if (_waiting.ContainsKey(key))
        {
            // The panels come one after another below the curtain. That is one moment, and the first one goes first.
            _queue.Ask(key, !isAsked ? PhotoOrder<object>.Never : Passage.IsBusy ? 0 : (long)Engine.GetProcessFrames());
        }
        return photo;
    }

    // A form that still waits for its photo is in no scene, so nothing else would remove it.
    public override void _ExitTree()
    {
        foreach (var thing in _made.Values.Where(thing => IsInstanceValid(thing) && !thing.IsInsideTree()))
        {
            thing.Free();
        }
        _made.Clear();
    }

    public override void _Process(double delta)
    {
        if (_open is { } open)
        {
            // A small window draws nothing, so only the drawn frames count.
            if (Engine.GetFramesDrawn() - _satAt < open.Room.Frames)
            {
                return;
            }
            open.Room.Develop(open.Photo);
            _open = null;
        }
        if (!_queue.TryPeek(out var key))
        {
            _things.Rest();
            _people?.Rest();
            return;
        }
        var next = _waiting[key];
        if (!next.IsReady())
        {
            return;
        }

        // Before the thing sits down: after an error it keeps its gray sign, and the next photo comes.
        _queue.Take(key);
        _waiting.Remove(key);
        next.Sit();
        (_open, _satAt) = (next, Engine.GetFramesDrawn());
    }

    private Node3D House(BuildingModel model)
    {
        var house = Parts(model.Part("Body"), model.Part("Roof"));
        house.AddChild(Soil(house.GetChildren().OfType<MeshInstance3D>().Select(part => part.GetAabb()).Aggregate((all, box) => all.Merge(box))));
        return house;
    }

    // The trodden earth below a building. A camp of a few thin posts has nothing else that a small button can show.
    private MeshInstance3D Soil(Aabb room)
    {
        const int sides = 32;
        var (middle, half) = (room.GetCenter() with { Y = Mathf.Max(0, room.Position.Y) + 0.02f }, room.Size / 2);
        var sculpt = new SurfaceTool();
        sculpt.Begin(Mesh.PrimitiveType.Triangles);
        void Add(int step, float far, Color color)
        {
            // Between a circle and a square, with a soft and uneven edge.
            var angle = Mathf.Tau * step / sides;
            var (x, z) = (Mathf.Cos(angle), Mathf.Sin(angle));
            var wide = far * (1 + (0.05f * Mathf.Sin((angle * 5) + 1))) / Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4) + Mathf.Pow(Mathf.Abs(z), 4), 0.25f);
            sculpt.SetNormal(Vector3.Up);
            sculpt.SetColor(color);
            sculpt.AddVertex(middle + new Vector3(x * wide * half.X, 0, z * wide * half.Z));
        }
        var (inside, outside) = (new Color("d8b983"), new Color("e2caa0"));
        for (var i = 0; i < sides; i++)
        {
            foreach (var (near, far, first, last) in ((float, float, Color, Color)[])[(0, 0.86f, inside, outside), (0.86f, 0.97f, outside, new Color(outside, 0))])
            {
                Add(i, near, first);
                Add(i, far, last);
                Add(i + 1, far, last);
                Add(i, near, first);
                Add(i + 1, far, last);
                Add(i + 1, near, first);
            }
        }
        return new() { Mesh = sculpt.Commit(), MaterialOverride = _soil };
    }

    private Node3D Parts(params Mesh?[] meshes)
    {
        var node = new Node3D();
        foreach (var mesh in meshes)
        {
            node.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = _paint });
        }
        return node;
    }

    private Node3D Animal(PetKind pet)
    {
        var node = new Node3D();
        node.AddChild(new MeshInstance3D { Mesh = AnimalModel.Of(pet.ToString()).Meshes[0], MaterialOverride = _paint });
        return node;
    }

    private Node3D Cart(CarrierType type)
    {
        var (node, form, kind) = (new Node3D(), CartForm.Of(type), CarrierKinds.Of(type));
        node.AddChild(new MeshInstance3D { Mesh = form.Body, MaterialOverride = _paint });
        foreach (var side in form.Wheel is null ? [] : (float[])[-1, 1])
        {
            node.AddChild(new MeshInstance3D { Mesh = form.Wheel, MaterialOverride = _paint, Position = new(side * form.Track, form.Radius, 0) });
        }
        for (var i = 0; i < kind.Animals; i++)
        {
            var aside = kind.Animals == 1 ? 0 : ((2 * i) - 1) * OxCartMesh.Pair;
            node.AddChild(new MeshInstance3D { Mesh = AnimalModel.Of(Team.NameOf(type)).Meshes[0], MaterialOverride = _paint, Position = new(aside, 0, kind.Yoke / 1000f) });
        }
        return node;
    }

    private Node3D Bridge(string model)
    {
        var node = new Node3D();
        node.AddChild(new MeshInstance3D { Mesh = DeckMeshes.Photo(DeckPieces.Of(model)), MaterialOverride = _paint });
        return node;
    }

    private Node3D HeapOf(GoodLook look)
    {
        var node = new Node3D();
        if (look.Photo is { } photo)
        {
            node.AddChild(new MeshInstance3D { Mesh = GoodLook.Built(photo), MaterialOverride = _paint });
            return node;
        }
        var isLogs = look.Heap == Heap.Logs;
        foreach (var place in Stacks.Of(look, isLogs ? 3 : look.Units, 5, isLogs ? new(2, 1, 2) : new(1, 1, 1)))
        {
            // One log would be a thin line, so the picture shows a short one.
            var squeeze = isLogs ? new Vector3(0.55f, 1, 1) : Vector3.One;
            node.AddChild(new MeshInstance3D { Mesh = look.Mesh, MaterialOverride = _paint, Transform = place.Place.Scaled(squeeze) });
        }
        return node;
    }

    private Node3D Road()
    {
        const int side = 24;
        var (points, normals, colors, faces) = (new List<Vector3>(), new List<Vector3>(), new List<Color>(), new List<int>());
        for (var row = 0; row <= side; row++)
        {
            for (var column = 0; column <= side; column++)
            {
                var (x, z) = (((float)column / side * 4) - 2, ((float)row / side * 4) - 2);
                points.Add(new(x, 0, z));
                normals.Add(Vector3.Up);
                colors.Add(new Color(1, 1, 1, Mathf.Clamp(1.15f - (Mathf.Abs(x + (Mathf.Sin(z) * 0.35f)) * 0.75f), 0, 1)));
                if (row < side && column < side)
                {
                    var at = (row * (side + 1)) + column;
                    faces.AddRange([at, at + 1, at + side + 1, at + 1, at + side + 2, at + side + 1]);
                }
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = faces.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var node = new Node3D();
        node.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = _road });
        return node;
    }
}

/// <summary>A photo that waits for its turn.</summary>
/// <param name="Photo">The picture of the buttons. It shows the gray sign until then.</param>
/// <param name="Room">Where the photo happens.</param>
/// <param name="IsReady">False while the model comes from the disk. The first call starts that.</param>
/// <param name="Sit">Puts the thing before the camera.</param>
internal sealed record PhotoJob(ImageTexture Photo, PhotoRoom Room, Func<bool> IsReady, Action Sit);
