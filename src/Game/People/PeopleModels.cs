using Terra.Game.Curtains;
using Godot;
using Terra.Play.Civilizations;
using static Terra.Game.People.ModelReader;

namespace Terra.Game.People;

/// <summary>Reads the files of the people and the tools, and prepares them for the crowd.</summary>
internal sealed class PeopleModels
{
    public const int Levels = 4;

    /// <summary>The mesh that only makes the shadow.</summary>
    public const int Shadow = 4;

    private static Task<PeopleModels>? _known;
    private readonly Dictionary<Clothes, Bodies> _bodies = [];
    private readonly Dictionary<string, Clip> _clips;
    private readonly Dictionary<Figure, Wear[]> _pieces = [];
    private readonly Dictionary<Figure, Mesh[]> _armor = [];
    private readonly Dictionary<string, Mesh> _things = [];
    private readonly Dictionary<Manner, ClipSet> _ways;

    /// <summary>The models are the same in each city, so the program reads them once, on another thread.</summary>
    public static Task<PeopleModels> Load() => _known ??= Passage.HasCurtain ? Task.Run(() => new PeopleModels()) : Task.FromResult(new PeopleModels());

    public PeopleModels()
    {
        var scene = GD.Load<PackedScene>("res://People/Models/people.glb").Instantiate();
        var skeleton = Find<Skeleton3D>(scene);
        var (order, parents, rests) = ReadBones(skeleton);
        Rig = new Rig(parents, rests);
        var facts = Facts(scene);
        _bodies[Clothes.Roman] = new Bodies(scene, skeleton, order, facts["options"]);
        ReadOptions(facts["armor"], _pieces);
        foreach (var figure in _pieces.Keys)
        {
            _armor[figure] = [.. Enumerable.Range(0, Levels).Select(level => Find<MeshInstance3D>(scene, $"{figure}Armor{level}")).Select(node => ForShader(node.Mesh, BindsOf(node.Skin, skeleton, order)))];
        }
        _clips = ClipReader.Read(Find<AnimationPlayer>(scene), skeleton, order, facts["clips"].AsString());
        scene.Free();
        _ways = Manners.All.ToDictionary(manner => manner, manner => new ClipSet(_clips.Values, manner));
        var tools = GD.Load<PackedScene>("res://People/Models/tools.glb").Instantiate();
        foreach (var node in tools.FindChildren("*", nameof(MeshInstance3D), true, false).Cast<MeshInstance3D>())
        {
            _things[node.Name] = node.Mesh;
        }
        tools.Free();
    }

    public Rig Rig { get; }

    /// <summary>An animation that everybody shares.</summary>
    public Clip Clip(string name) => _clips[name];

    public ClipSet Clips(Manner manner) => _ways[manner];

    public IEnumerable<Figure> Armored => _armor.Keys;

    public Mesh Armor(Figure figure, int level) => _armor[figure][level];

    /// <summary>The bodies of a people. The first person of it reads the file, so a city pays only for the Romans and its own peoples.</summary>
    public Bodies Of(Clothes clothes) => _bodies.TryGetValue(clothes, out var known) ? known : _bodies[clothes] = Bodies.Read(Looks.FileOf(clothes));

    public Mesh Thing(string name) => _things[name];

    /// <summary>The options of a look, as the bits that the shader reads.</summary>
    public int Bits(Look look)
    {
        var options = Of(look.Clothes).Options(look.Figure);
        return BitsOf(WearRules.Shown(look.Wear, options, ArmorBits(look) != 0), options);
    }

    /// <summary>The same for the armor, or 0 when a person has none.</summary>
    public int ArmorBits(Look look) => _pieces.TryGetValue(look.Figure, out var pieces) ? BitsOf(look.Wear, pieces) : 0;
}
